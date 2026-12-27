using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class LunarVeilCompanionBridge:ModSystem {
    readonly Dictionary<int,Func<Projectile,CompanionNativeUse,bool>> releases=new();
    readonly Dictionary<int,float> ranges=new();
    ModPlayer orbPlayer;
    int orbBuff;
    Mod lunar;

    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("Stellamod",out lunar))return;
        CompanionCrossMod.SafeThrow+=Throw;
        // Lunar Veil stores right-click forms on the wielder. Its Show buffs
        // live alongside the weapon family that reads them in Shoot.
        var forms=lunar.GetContent<ModBuff>()
            .Where(b=>b.Name.EndsWith("Show",StringComparison.Ordinal)&&b.GetType().Namespace?.StartsWith("Stellamod.Items.Weapons.",StringComparison.Ordinal)==true)
            .ToLookup(b=>b.GetType().Namespace,b=>b.Type);
        foreach(var item in lunar.GetContent<ModItem>()){
            var family=item.GetType().Namespace;
            if(forms.Contains(family))CompanionPotionBuffs.WeaponForms[item.Type]=forms[family].ToHashSet();
        }
        var orb=lunar.Code.GetType("Stellamod.Projectiles.Summons.Orbs.OrbProjectile");
        var range=orb?.GetProperty("MaxThrowDistance");
        if(range?.PropertyType==typeof(float)&&lunar.TryFind("OrbPlayer",out orbPlayer)&&lunar.TryFind<ModBuff>("OrbMaster",out var buff))
            orbBuff=buff.Type;
        bool hasOrbs=false;
        foreach(var shot in lunar.GetContent<ModProjectile>()){
            var type=shot.GetType();
            if(orbBuff>0&&orb.IsInstanceOfType(shot)&&range.GetValue(shot) is float reach&&reach>0){
                ranges[shot.Type]=reach;
                CompanionCrossMod.HeldMinions.Add(shot.Type);
                hasOrbs=true;
            }
            // Ram shields and nails attach a hitbox to the wielder. Their
            // launch velocity sets the facing, not the distance travelled.
            if(type.Namespace is "Stellamod.Projectiles.Shields" or "Stellamod.Projectiles.Nails" or "Stellamod.Projectiles"&&
                type.GetField("bounced")?.FieldType==typeof(bool)&&type.GetMethod("AttachToPlayer",Type.EmptyTypes)!=null&&
                type.GetField("holdOffset")?.GetValue(shot) is float offset&&offset>0)
                ranges[shot.Type]=offset+Terraria.ID.ContentSamples.ProjectilesByType[shot.Type].width*.5f;
            if(ReleaseRule(type) is {} rule)releases[shot.Type]=rule;
        }
        if(releases.Count>0)CompanionCrossMod.ChargeComplete.Add(Charged);
        if(ranges.Count>0)CompanionCrossMod.WeaponReach+=Range;
        if(!hasOrbs)return;
        CompanionCrossMod.UpdateEquipment+=Orbs;
        CompanionCrossMod.UpdateInheritedStatus+=Orbs;
    }
    bool Throw(Item item)=>item.ModItem?.Mod==lunar&&item.consumable&&item.DamageType==DamageClass.Throwing&&
        item.damage>0&&item.shoot>0&&item.ammo==0&&item.createTile<0&&item.createWall<0;

    float? Range(Item item,Player actor)=>ranges.TryGetValue(item.shoot,out var reach)?reach:null;

    // Orbs must be in the selected hotbar slot. UpdateInventory registers
    // both halves of paired weapons; OrbPlayer maintains them and Shoot
    // only advances their combo. Replicas only need the lifetime buff.
    void Orbs(CompanionNativeUse use){
        var actor=use.Actor;
        var item=actor.HeldItem;
        if(!use.Available||item.ModItem?.Mod!=lunar||!CompanionCrossMod.HeldMinions.Contains(item.shoot)){
            if(actor.HasBuff(orbBuff))actor.ClearBuff(orbBuff);
            return;
        }
        if(!actor.HasBuff(orbBuff))actor.AddBuff(orbBuff,2,quiet:true);
        if(CompanionNetwork.Client)return;
        item.ModItem.UpdateInventory(actor);
        actor.GetModPlayer(orbPlayer).PostUpdate();
    }

    bool? Charged(Item item,Projectile shot,CompanionNativeUse use)=>
        item.channel&&shot.type==item.shoot&&releases.TryGetValue(shot.type,out var ready)?ready(shot,use):null;

    // Bind the legacy holdouts' own counters once. A writable ChargeTime is
    // elapsed time (e.g. on whips), not a threshold for releasing the button.
    static Func<Projectile,CompanionNativeUse,bool> ReleaseRule(Type type){
        const BindingFlags instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        const BindingFlags constants=BindingFlags.Static|BindingFlags.NonPublic;
        var timer=type.GetProperty("Timer",instance);
        if(timer?.PropertyType==typeof(float).MakeByRefType()){
            if(type.GetField("Charge_Time",constants) is {IsLiteral:true} cap&&cap.GetRawConstantValue() is float limit)
                return (shot,_)=>shot.ai[0]>=limit;
            if(type.GetProperty("ChargeTime",instance) is {CanWrite:false,GetMethod:not null} duration&&
                duration.PropertyType==typeof(float)&&type.GetMethod("AI_Charge",instance)!=null){
                var chargeTime=Reader(type,duration);
                return (shot,use)=>{
                    // The duration reads the owner's current melee speed.
                    using(new CompanionNativeUse.Scope(use,trackHealing:false))
                        return shot.ai[0]>=chargeTime(shot.ModProjectile);
                };
            }
        }
        if(type.GetField("Max_Charge_Time",constants) is {IsLiteral:true} max&&max.GetRawConstantValue() is float full&&
            type.GetField("ChargeTimer",instance) is {} counter&&counter.FieldType==typeof(float)){
            var elapsed=Reader(type,counter);
            return (shot,_)=>elapsed(shot.ModProjectile)>=full;
        }
        return null;
    }
    static Func<ModProjectile,float> Reader(Type type,MemberInfo member){
        var shot=Expression.Parameter(typeof(ModProjectile));
        return Expression.Lambda<Func<ModProjectile,float>>(
            Expression.MakeMemberAccess(Expression.Convert(shot,type),member),shot).Compile();
    }
    public override void Unload(){
        CompanionCrossMod.SafeThrow-=Throw;
        CompanionCrossMod.ChargeComplete.Remove(Charged);
        CompanionCrossMod.WeaponReach-=Range;
        CompanionCrossMod.UpdateEquipment-=Orbs;
        CompanionCrossMod.UpdateInheritedStatus-=Orbs;
    }
}
