using System;
using System.Collections.Generic;
using Terraria;
namespace PalicoCompanion.Systems;

// Vanilla owner-wide queries must see only this actor's projectiles. The real
// player's minions, flails and bobbers retain their owners outside this scope.
internal readonly struct CompanionProjectileScope : IDisposable {
    readonly List<(Projectile projectile,int owner)> hidden;
    CompanionProjectileScope(List<(Projectile projectile,int owner)> hidden)=>this.hidden=hidden;

    internal static CompanionProjectileScope Enter<T>(int owner,T context,Func<Projectile,T,bool> belongs){
        if(!CompanionNetwork.Server&&!CompanionNetwork.Client)return default;
        List<(Projectile projectile,int owner)> hidden=null;
        // The server sentinel also belongs to NPC attacks and other unowned
        // effects. Only isolate identified companion actors from one another;
        // rewriting an unrelated boss projectile can break its death hooks.
        foreach(var p in Main.projectile)if(p.active&&p.owner==owner&&!belongs(p,context)&&
            (CompanionProjectileData.TryGet<CompanionOwnedShot>(p,out var shot)&&(shot.Context!=null||shot.CatIdentity>=0)||CompanionFishingBobber.Of(p)!=null)){
            (hidden??=new()).Add((p,p.owner));p.owner=owner==255?254:255;
        }
        return new(hidden);
    }
    public void Dispose(){
        if(hidden!=null)foreach(var p in hidden)p.projectile.owner=p.owner;
    }
}
