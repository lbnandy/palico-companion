using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Observe the actual Damage pass after vanilla/GlobalProjectile CanDamage and
// Damage_GetHitbox. This keeps telegraphs, special hitboxes and Colliding hooks
// engine-owned, including dedicated-server simulation. Never run a human's
// Hurt or equipment hooks against the owner's Player to injure their companion.
public sealed class CompanionIncomingDamage : ModSystem {
    // Slots do not keep retired companions or their equipment actors alive.
    static readonly List<int> catSlots=new();
    // Observe hazards only after the native damage gate. In particular, arena
    // borders have custom collision and telegraphs need not deal damage yet.
    static readonly Dictionary<int,(Projectile Shot,ModProjectile Instance,int Identity,Rectangle Box,ulong Tick)> hazards=new();
    internal static bool HazardAt(Projectile cat,Vector2 center){
        var body=new Rectangle((int)(center.X-cat.width/2f),(int)(center.Y-cat.height/2f),cat.width,cat.height);
        foreach(var entry in hazards.Values){
            var shot=entry.Shot;
            if(shot.active&&shot.hostile&&shot.damage>0&&shot.identity==entry.Identity&&ReferenceEquals(shot.ModProjectile,entry.Instance)&&
                Main.GameUpdateCount-entry.Tick<=1&&shot.Colliding(entry.Box,body))return true;
        }
        return false;
    }
    internal static bool ContactAt(Projectile cat,Vector2 center)=>ContactWithin(cat,center,0);
    internal static bool ContactWithin(Projectile cat,Vector2 center,int padding){
        var body=new Rectangle((int)(center.X-cat.width/2f)-padding,(int)(center.Y-cat.height/2f)-padding,cat.width+padding*2,cat.height+padding*2);
        foreach(var enemy in Main.ActiveNPCs)if(ContactHitbox(enemy,body,out _,out _))return true;
        return false;
    }
    static bool ContactHitbox(NPC enemy,Rectangle body,out int cooldown,out float multiplier){
        cooldown=-1;multiplier=1;
        if(enemy.friendly||enemy.damage<=0||enemy.dontTakeDamage)return false;
        // Same non-contact phases as Player.Update_NPCCollision.
        if(enemy.type==NPCID.HallowBoss&&enemy.ai[0] is 0f or 10f)return false;
        var box=enemy.Hitbox;
        NPC.GetMeleeCollisionData(body,enemy.whoAmI,ref cooldown,ref multiplier,ref box);
        return float.IsFinite(multiplier)&&multiplier>0&&body.Intersects(box);
    }
    internal static void Register(CompanionCat cat){
        if(CompanionNetwork.Client)return;
        for(int i=catSlots.Count-1;i>=0;i--){
            var p=Main.projectile[catSlots[i]];
            if(!p.active||p.ModProjectile is not CompanionCat existing||existing.RosterIndex==cat.RosterIndex)
                catSlots.RemoveAt(i);
        }
        catSlots.Add(cat.Projectile.whoAmI);
    }
    internal static void Remove(CompanionCat cat){
        int slot=cat.Projectile.whoAmI;
        if(ReferenceEquals(Main.projectile[slot].ModProjectile,cat))catSlots.Remove(slot);
    }
    public override void OnWorldLoad(){catSlots.Clear();hazards.Clear();}
    public override void OnWorldUnload(){catSlots.Clear();hazards.Clear();}
    public override void Load()=>IL_Projectile.Damage+=Patch;
    public override void Unload()=>IL_Projectile.Damage-=Patch;
    static void Patch(ILContext il){
        var c=new ILCursor(il);
        if(!c.TryGotoNext(MoveType.After,i=>i.MatchCall<Projectile>("Damage_GetHitbox")))
            throw new InvalidOperationException("PalicoCompanion: native projectile damage hitbox boundary not found");
        c.Emit(Mono.Cecil.Cil.OpCodes.Ldarg_0);
        c.EmitDelegate<Func<Rectangle,Projectile,Rectangle>>((box,shot)=>{Hit(shot,box);return box;});
    }
    internal static bool BossNear(Player owner){
        foreach(var n in Main.ActiveNPCs)if((n.boss||n.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail)&&n.type!=NPCID.MartianSaucerCore&&
            Math.Abs(n.Center.X-owner.Center.X)+Math.Abs(n.Center.Y-owner.Center.Y)<4000)return true;
        return false;
    }
    internal static void Contact(CompanionCat cat,CompanionPlayer state){
        if(CompanionNetwork.Client||state.Vitals.Downed||state.Vitals.Immunity>0)return;
        var body=cat.Projectile;bool boss=BossNear(state.Player);
        foreach(var enemy in Main.ActiveNPCs){
            if(!ContactHitbox(enemy,body.Hitbox,out int cooldown,out float multiplier)||
                !cat.Weapons.CanReceiveHit(state,body,enemy,null,ref cooldown))continue;
            int damage=Main.DamageVar(enemy.damage*multiplier);
            bool hit=cat.Weapons.EquipmentHit(damage,boss,enemy,null,cooldown);
            if(hit){CompanionCombatBehavior.Engage(state,enemy);break;}
            if(state.Vitals.Immunity>0)break;
        }
    }
    static void Hit(Projectile shot,Rectangle box){
        if(CompanionNetwork.Client||!shot.hostile||shot.damage<=0)return;
        if(shot.velocity.LengthSquared()<.25f||box.Width>128||box.Height>128)
            hazards[shot.whoAmI]=(shot,shot.ModProjectile,shot.identity,box,Main.GameUpdateCount);
        else hazards.Remove(shot.whoAmI);
        // Scan actual companions, not all projectiles for every hostile shot.
        for(int i=catSlots.Count-1;i>=0;i--){
            var p=Main.projectile[catSlots[i]];
            if(!p.active||p.ModProjectile is not CompanionCat cat){catSlots.RemoveAt(i);continue;}
            var owner=Main.player[cat.OwnerIndex];var state=cat.State;using var focus=state.Focus();
            if(!owner.active||owner.dead||!state.Enabled||state.Stowed||state.Paused||state.Vitals.Downed||state.Vitals.Immunity>0||CompanionNetwork.Server&&(!state.NetReady||state.NetLeaving))continue;
            if(!shot.Colliding(box,p.Hitbox))continue;
            int cooldown=-1;
            if(!cat.Weapons.CanReceiveHit(state,p,null,shot,ref cooldown))continue;
            // Stable vanilla's hostile projectile path doubles the stored
            // projectile damage, after randomization. The cat has no luck gear.
            int damage=(int)Math.Min(int.MaxValue,(long)Main.DamageVar(shot.damage)*2);
            bool hit=cat.Weapons.EquipmentHit(damage,BossNear(owner),null,shot,cooldown);
            if(hit)
                CompanionCombatBehavior.Engage(state,CompanionAttackSource.Of(shot));
        }
    }
}
