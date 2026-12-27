using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class LagRemoverCompanionBridge : ModSystem {
    public override void Load(){
        if(!ModLoader.TryGetMod("LagRemover",out var mod))return;
        var check=mod.GetType().GetMethod("CheckProjValidToRemove",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public,
            null,new[]{typeof(Projectile)},null);
        if(check?.ReturnType==typeof(bool))MonoModHooks.Modify(check,OwnerDistance);
    }

    // PostUpdateWorld runs after the temporary player slot has been restored.
    // Keep Lag Remover's separate projectile and sentry limits intact.
    static void OwnerDistance(ILContext il){
        var cursor=new ILCursor(il);
        while(cursor.TryGotoNext(MoveType.After,
            i=>i.MatchLdsfld<Main>(nameof(Main.player)),i=>i.MatchLdarg(0),
            i=>i.MatchLdfld<Projectile>(nameof(Projectile.owner)),i=>i.OpCode==OpCodes.Ldelem_Ref,
            i=>i.MatchCallvirt<Entity>("get_Center")||i.MatchCall<Entity>("get_Center"))){
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<Vector2,Projectile,Vector2>>(OwnerCenter);
        }
    }

    static Vector2 OwnerCenter(Vector2 center,Projectile projectile){
        var cat=CompanionOwnedShot.Of(projectile)?.Cat;
        if(cat==null&&projectile.bobber)cat=CompanionFishingBobber.Of(projectile)?.Cat;
        return cat is {active:true}?cat.Center:center;
    }
}
