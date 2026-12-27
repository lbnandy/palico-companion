using System;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class CompanionLocalPresentationBridge : ModSystem {
    public override void Load(){
        Hook("CatalystMod","CatalystMod.CatalystPlayer",CatalystBuffs);
        Hook("LansUnlimitedPets","LansUnlimitedPets.PetPlayer",PlayerUI);
        Hook("Stellamod","Stellamod.UI.Scripture.ScripturePlayer",PlayerUI,nameof(ModPlayer.PostUpdateEquips));
        if(ModLoader.TryGetMod("LowHealthEffects",out var effects)){
            var type=effects.Code.GetType("LowHealthEffects.PlayerHealthWatcher");
            var method=type?.GetMethod(nameof(ModPlayer.OnHurt),new[]{typeof(Player.HurtInfo)});
            if(method?.DeclaringType==type&&method?.ReturnType==typeof(void)&&
                type!=null&&typeof(ModPlayer).IsAssignableFrom(type))
                MonoModHooks.Add(method,(Action<Action<ModPlayer,Player.HurtInfo>,ModPlayer,Player.HurtInfo>)LocalHurt);
        }
    }

    static void Hook(string modName,string typeName,Action<Action<ModPlayer>,ModPlayer> hook,string methodName=nameof(ModPlayer.PreUpdateBuffs)){
        if(!ModLoader.TryGetMod(modName,out var mod))return;
        var type=mod.Code.GetType(typeName);
        var method=type?.GetMethod(methodName,Type.EmptyTypes);
        if(method?.DeclaringType!=type||method?.ReturnType!=typeof(void)||
            !typeof(ModPlayer).IsAssignableFrom(type))return;
        MonoModHooks.Add(method,hook);
    }

    static void CatalystBuffs(Action<ModPlayer> orig,ModPlayer self){
        var use=CompanionNativeUse.Current;
        if(use?.Actor!=self.Player){orig(self);return;}
        // Keep biome state updates, but do not let the native-use identity
        // select this actor as the viewport owner (including on a server).
        int player=Main.myPlayer;
        try{Main.myPlayer=use.State.Player.whoAmI;orig(self);}
        finally{Main.myPlayer=player;}
    }

    static void PlayerUI(Action<ModPlayer> orig,ModPlayer self){
        // A companion must not rebuild the owner's pet inventory or close
        // Lunar Veil's scripture panel, which is absent on dedicated servers.
        if(CompanionNativeUse.Current?.Actor==self.Player)return;
        orig(self);
    }

    static void LocalHurt(Action<ModPlayer,Player.HurtInfo> orig,ModPlayer self,Player.HurtInfo info){
        // Native damage temporarily uses the companion as LocalPlayer. Screen
        // and audio feedback still belong to the human, not that native actor.
        if(CompanionNativeUse.Current?.Actor==self.Player)return;
        orig(self,info);
    }
}
