using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ID;
using System.Reflection;
using MonoMod.RuntimeDetour;

namespace PalicoCompanion.Systems;

public sealed partial class CompanionNativeUse {
    internal bool ReceivingHit {get;private set;}
    // Ask the attack's native/modded hit permission using our existing isolated
    // actor. Never run the human owner's Hurt, accessory or on-hit effects.
    internal bool CanReceiveHit(CompanionPlayer state,Projectile cat,NPC npc,Projectile shot,ref int cooldown){
        Cat=cat;State=state;
        if(CompanionNetwork.Client||state.Vitals.Downed||state.Vitals.Immunity>0||!EnsureActorSlot())return false;
        using var scope=new Scope(this,trackHealing:false);
        var position=Actor.position;int width=Actor.width,height=Actor.height;
        bool receiving=ReceivingHit,dead=Actor.dead,immune=Actor.immune;int immuneTime=Actor.immuneTime;
        try {
            Actor.position=cat.position;Actor.width=cat.width;Actor.height=cat.height;
            Actor.dead=false;Actor.immune=false;Actor.immuneTime=0;
            int before=Actor.statLife=state.Vitals.Health;ReceivingHit=true;
            bool allowed=npc!=null?NPCLoader.CanHitPlayer(npc,Actor,ref cooldown):ProjectileLoader.CanHitPlayer(shot,Actor);
            if(allowed)
                allowed=npc!=null?PlayerLoader.CanBeHitByNPC(Actor,npc,ref cooldown):PlayerLoader.CanBeHitByProjectile(Actor,shot);
            // Some hazards apply life loss inside CanHitPlayer and return false
            // to bypass ordinary hit damage. Preserve that loss without adding
            // defense reduction or ordinary hit immunity a second time.
            CommitHitHealth(before,CompanionIncomingDamage.BossNear(state.Player),0);
            return allowed&&!state.Vitals.Downed;
        } finally {
            ReceivingHit=receiving;Actor.dead=dead;Actor.immune=immune;Actor.immuneTime=immuneTime;
            Actor.position=position;Actor.width=width;Actor.height=height;
        }
    }
}

public sealed class CompanionHitLifecycle : ModSystem {
    Hook hurtHook;
    delegate double HurtOriginal(Player player,PlayerDeathReason source,int damage,int direction,out Player.HurtInfo info,bool pvp,bool quiet,int cooldown,bool dodgeable,float penetration,float scalingPenetration,float knockback);
    public override void Load(){
        On_Player.KillMe+=Kill;
        var method=typeof(Player).GetMethod(nameof(Player.Hurt),new[]{typeof(PlayerDeathReason),typeof(int),typeof(int),typeof(Player.HurtInfo).MakeByRefType(),typeof(bool),typeof(bool),typeof(int),typeof(bool),typeof(float),typeof(float),typeof(float)});
        hurtHook=new Hook(method,Hurt);
    }
    public override void Unload(){On_Player.KillMe-=Kill;hurtHook?.Dispose();hurtHook=null;}
    static double Hurt(HurtOriginal orig,Player player,PlayerDeathReason source,int damage,int direction,out Player.HurtInfo info,bool pvp,bool quiet,int cooldown,bool dodgeable,float penetration,float scalingPenetration,float knockback){
        var use=CompanionNativeUse.Current;
        // Native explosive classification and existing ownership cover rockets,
        // grenades and modded explosives without changing human self-damage or
        // a weapon's deliberate life cost. Enemy/trap damage still runs normally.
        if(use!=null&&use.Actor==player&&source.TryGetCausingEntity(out var cause)&&cause is Projectile shot&&!shot.hostile&&
            CompanionOwnedShot.Of(shot)==use&&(shot.aiStyle==16||ProjectileID.Sets.Explosive[shot.type])){
            info=default;return 0;
        }
        using var protection=CompanionPaladinShield.Protect(player);
        return orig(player,source,damage,direction,out info,pvp,quiet,cooldown,dodgeable,penetration,scalingPenetration,knockback);
    }
    static void Kill(On_Player.orig_KillMe orig,Player player,PlayerDeathReason reason,double damage,int direction,bool pvp){
        var use=CompanionNativeUse.Current;
        if(use==null||!ReferenceEquals(player,use.Actor)){orig(player,reason,damage,direction,pvp);return;}
        if(!use.ReceivingHit&&(CompanionNetwork.Client||!use.Present))return;
        player.statLife=0;
        if(CompanionEquipment.Independent(use.State)){
            bool sound=false,gore=false;
            // Let native equipment veto death and consume its own cooldown.
            if(!PlayerLoader.PreKill(player,damage,direction,pvp,ref sound,ref gore,ref reason))
                player.statLife=Math.Max(1,player.statLife);
        }
        // Hit handlers commit their own damage. A delayed death (e.g. Homeward's
        // failed death spell) arrives later, outside the hit that triggered it.
        if(use.ReceivingHit||player.statLife>0)return;
        var state=use.State;
        state.Vitals.Immunity=0;
        use.CommitHitHealth(state.Vitals.Health,CompanionIncomingDamage.BossNear(state.Player),0);
    }
}
