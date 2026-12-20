using System;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class OxygenCompanionBridge : ModSystem {
    public override void Load()=>CompanionCrossMod.HookProjectilePreAI("Oxygen","Oxygen.GlobalHooks.GlobalProjectileHooks",PreAI);

    // Oxygen's hiding exemption doesn't cover offscreen AI throttling.
    // The cat needs every tick to renew its lifetime and advance item use.
    static bool PreAI(Func<GlobalProjectile,Projectile,bool> orig,GlobalProjectile self,Projectile projectile)=>
        projectile.ModProjectile is CompanionCat||orig(self,projectile);
}
