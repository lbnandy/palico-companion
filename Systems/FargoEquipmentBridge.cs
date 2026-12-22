using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using FargowiltasSouls.Content.UI.Elements;
using FargowiltasSouls.Core.AccessoryEffectSystem;
using FargowiltasSouls.Core.ModPlayers;
using FargowiltasSouls.Core.Toggler;
using FargowiltasSouls.Core.Globals;
using FargowiltasSouls.Core.Systems;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;

namespace PalicoCompanion.Systems;

[ExtendsFromMod("FargowiltasSouls")]
[JITWhenModsEnabled("FargowiltasSouls")]
public sealed class FargoEquipmentBridge : ModSystem {
    Hook dashes,auras,slashSetup,slashOwner;
    readonly Dictionary<IParticle,Player> slashActors=new(ReferenceEqualityComparer.Instance);
    ILHook cooldownBar,accessoryAchievement,swordHitbox;
    Action<FargoSoulsPlayer> tickHurtTimer;
    delegate void Aura(NPC npc,float radius,bool reverse,int dust,Color color,int[] buffs);
    public override void Load(){
        // Guard the entry point so Fargo keeps its own arguments and rendering
        // across both cooldown bar layouts.
        const BindingFlags bar=BindingFlags.Public|BindingFlags.Static|BindingFlags.DeclaredOnly;
        cooldownBar=PlayerOnly(typeof(CooldownBarManager).GetMethod(nameof(CooldownBarManager.Activate),bar));
        // Returnal counts enchantments for a local achievement. Its condition
        // doesn't exist on dedicated servers and only human gear should count.
        if(ModContent.TryFind<GlobalItem>("FargowiltasSouls/FarceGlobalItem",out var achievement))
            accessoryAchievement=PlayerOnly(achievement.GetType().GetMethod(nameof(GlobalItem.UpdateAccessory),
                BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly));
        tickHurtTimer=BindHurtTimer();
        auras=new Hook(((Aura)EModeGlobalNPC.Aura).Method,ApplyAura);
        dashes=new Hook(((Action<Player>)DashManager.ManageDashes).Method,ManageDashes);
        if(Main.dedServ){
            if(ModContent.TryFind<GlobalItem>("FargowiltasSouls/SwordRework",out var sword)){
                var hitbox=sword.GetType().GetMethod(nameof(GlobalItem.UseItemHitbox),BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly);
                if(hitbox!=null)swordHitbox=new ILHook(hitbox,ServerSwordWidth);
            }
        }else BindSwordSlashes();
        CompanionCrossMod.InitializeActor+=InitializeActor;
        CompanionCrossMod.BeforeReset+=BeforeReset;
        CompanionCrossMod.UpdateEquipment+=UpdateEquipment;
        CompanionCrossMod.UpdateInheritedStatus+=UpdateInheritedStatus;
    }
    static void ServerSwordWidth(ILContext il){
        // Dedicated servers have no item textures. Keep Fargo's scale, swing arc and hit timing.
        var c=new ILCursor(il);
        if(!c.TryGotoNext(i=>i.MatchLdsfld(typeof(TextureAssets),nameof(TextureAssets.Item)),
            i=>i.MatchLdarg(1),i=>i.MatchLdfld<Item>(nameof(Item.type)),i=>i.OpCode==OpCodes.Ldelem_Ref,
            i=>i.MatchCall(typeof(Utils),nameof(Utils.Width))))return;
        var original=c.Next;
        var scaled=il.Instrs[c.Index+5];
        c.Emit(OpCodes.Ldarg_2);
        c.EmitDelegate<Func<Player,bool>>(player=>CompanionNativeUse.Current?.Actor==player);
        c.Emit(OpCodes.Brfalse,original);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Func<Item,int>>(item=>CompanionGrip.ItemFrame(item.type).Width);
        c.Emit(OpCodes.Br,scaled);
    }
    void BindSwordSlashes(){
        var slash=typeof(FargoSoulsPlayer).Assembly.GetType("FargowiltasSouls.Common.Graphics.Particles.ParticleTypes.BroadswordSlashParticle");
        var setup=slash?.GetMethod("SetTypeInfo",new[]{typeof(Player),typeof(Color),typeof(bool)});
        var owner=slash?.GetProperty("Owner")?.GetMethod;
        if(setup?.ReturnType!=typeof(void)||owner?.ReturnType!=typeof(Player)||!typeof(IParticle).IsAssignableFrom(slash))return;
        slashSetup=new Hook(setup,SetSlashActor);
        slashOwner=new Hook(owner,GetSlashActor);
    }
    // Fargo stores a player index, but the companion only occupies that slot during ItemCheck.
    // Keep the actual wielder for this particle's lifetime, including its delayed draw.
    void SetSlashActor(Action<IParticle,Player,Color,bool> orig,IParticle slash,Player player,Color color,bool glow){
        orig(slash,player,color,glow);
        if(ReferenceEquals(CompanionNativeUse.Current?.Actor,player))slashActors[slash]=player;
        else slashActors.Remove(slash); // A pooled slash can be reused by a human.
    }
    Player GetSlashActor(Func<IParticle,Player> orig,IParticle slash)=>
        slashActors.TryGetValue(slash,out var actor)?actor:orig(slash);
    public override void PostUpdateEverything(){
        foreach(var slash in slashActors.Keys)
            if(slash.ShouldBeRemovedFromRenderer)slashActors.Remove(slash);
    }
    public override void OnWorldUnload()=>slashActors.Clear();
    static ILHook PlayerOnly(MethodInfo method)=>new(method,il=>{
        var cursor=new ILCursor(il);
        var start=cursor.Next;
        cursor.EmitDelegate<Func<bool>>(()=>CompanionNativeUse.Current!=null);
        cursor.Emit(OpCodes.Brfalse,start);
        cursor.Emit(OpCodes.Ret);
    });
    public override void Unload(){
        swordHitbox?.Dispose();swordHitbox=null;
        slashOwner?.Dispose();slashOwner=null;
        slashSetup?.Dispose();slashSetup=null;
        slashActors.Clear();
        accessoryAchievement?.Dispose();accessoryAchievement=null;
        auras?.Dispose();auras=null;
        cooldownBar?.Dispose();cooldownBar=null;
        dashes?.Dispose();dashes=null;
        tickHurtTimer=null;
        CompanionCrossMod.InitializeActor-=InitializeActor;
        CompanionCrossMod.BeforeReset-=BeforeReset;
        CompanionCrossMod.UpdateEquipment-=UpdateEquipment;
        CompanionCrossMod.UpdateInheritedStatus-=UpdateInheritedStatus;
    }
    static void ApplyAura(Aura orig,NPC npc,float radius,bool reverse,int dust,Color color,int[] buffs){
        orig(npc,radius,reverse,dust,color,buffs);
        if(CompanionNativeUse.Current!=null||Main.gameMenu)return;
        // Reuse Fargo's live radius, reverse-area rules, duration and immunity
        // checks. Do not replay NPC AI or copy the human owner's debuffs.
        foreach(var projectile in Main.ActiveProjectiles){
            if(projectile.ModProjectile is not CompanionCat cat||!cat.Weapons.Present)continue;
            using(new CompanionNativeUse.Scope(cat.Weapons,false,equipmentOwner:true))
                orig(npc,radius,reverse,-1,color,buffs);
        }
    }
    static void ManageDashes(Action<Player> orig,Player player){
        // Companion movement belongs to its AI, not the local player's dash
        // keybinds. Leave the rest of Fargo's equipment callback running.
        if(CompanionNativeUse.Current?.Actor==player)return;
        orig(player);
    }
    static Action<FargoSoulsPlayer> BindHurtTimer(){
        // Only 1.x counts down HurtTimer in PreUpdate. Both versions already
        // advance TimeSinceHurt in PostUpdateMiscEffects.
        var field=typeof(FargoSoulsPlayer).GetField("HurtTimer");
        if(field?.FieldType!=typeof(int))return null;
        var player=Expression.Parameter(typeof(FargoSoulsPlayer));
        var timer=Expression.Field(player,field);
        return Expression.Lambda<Action<FargoSoulsPlayer>>(Expression.IfThen(
            Expression.GreaterThan(timer,Expression.Constant(0)),Expression.PreDecrementAssign(timer)),player).Compile();
    }
    static void InitializeActor(Player actor){
        // Fargo 2.0 changed the type of Toggler. Resolve it once per actor,
        // without loading the human player's shared toggle table or skill UI.
        var player=actor.GetModPlayer<FargoSoulsPlayer>();
        var backend=typeof(FargoSoulsPlayer).GetField(nameof(FargoSoulsPlayer.Toggler)).GetValue(player);
        var type=backend.GetType();
        var toggles=new Dictionary<AccessoryEffect,Toggle>(ToggleLoader.LoadedToggles.Count);
        foreach(var pair in ToggleLoader.LoadedToggles)
            toggles.Add(pair.Key,new Toggle(pair.Key,pair.Value.Mod));
        type.GetField("Toggles").SetValue(backend,toggles);
        type.GetField("Initialized").SetValue(backend,true);
        player.HasEquippedSkill=true;
    }
    void BeforeReset(CompanionNativeUse use){
        if(!CompanionEquipment.Independent(use.State))return;
        var player=use.Actor.GetModPlayer<FargoSoulsPlayer>();
        using var scope=new CompanionNativeUse.Scope(use,false);
        // Fargo PreUpdate also handles NPC dialogue, teleportation and mounts.
        // Keep only its passive hit clock/standing condition; effect callbacks
        // themselves run through Fargo's registered dispatcher.
        tickHurtTimer?.Invoke(player);
        player.IsStandingStill=Math.Abs(use.Actor.velocity.X)<.05f&&Math.Abs(use.Actor.velocity.Y)<.05f;
        use.Actor.GetModPlayer<AccessoryEffectPlayer>().PreUpdate();
    }
    static void UpdateInheritedStatus(CompanionNativeUse use){
        // Native curse/resource processing also applies without independent gear.
        use.Actor.GetModPlayer<FargoSoulsPlayer>().PostUpdateMiscEffects();
    }
    static void UpdateEquipment(CompanionNativeUse use){
        var player=use.Actor.GetModPlayer<FargoSoulsPlayer>();
        var effects=use.Actor.GetModPlayer<AccessoryEffectPlayer>();
        // Existing equipment evaluation owns the scope and calls this once.
        // Reuse registered passives, cooldowns and conditional healing rather
        // than reproducing individual enchantments or endgame attacks.
        player.PostUpdateMiscEffects();
        effects.PostUpdateMiscEffects();
        player.PostUpdate();
        effects.PostUpdate();
    }
}
