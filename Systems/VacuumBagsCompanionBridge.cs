using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class VacuumBagsCompanionBridge : ModSystem {
    public override void Load(){
        if(!ModLoader.TryGetMod("VacuumBags",out var bags))return;
        var flask=bags.Code.GetType("VacuumBags.Items.PotionFlask");
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        var add=flask?.GetMethod("OnAddBuff",flags,null,new[]{typeof(On_Player.orig_AddBuff),typeof(Player),typeof(int),typeof(int),typeof(bool),typeof(bool)},null);
        var remove=flask?.GetMethod("OnDelBuff",flags,null,new[]{typeof(On_Player.orig_DelBuff),typeof(Player),typeof(int)},null);
        if(add!=null)MonoModHooks.Add(add,(Action<On_Player.hook_AddBuff,On_Player.orig_AddBuff,Player,int,int,bool,bool>)AddBuff);
        if(remove!=null)MonoModHooks.Add(remove,(Action<On_Player.hook_DelBuff,On_Player.orig_DelBuff,Player,int>)DelBuff);
    }

    // The flask tracks the local human's bag and buff slots. Dedicated servers
    // have no local human, even when an actor and Main.myPlayer both use 255.
    static bool SkipLocalFlask(Player player)=>player.whoAmI==Main.myPlayer&&
        (Main.dedServ||CompanionAchievementScope.IsCompanion(player));

    static void AddBuff(On_Player.hook_AddBuff flask,On_Player.orig_AddBuff next,Player player,int type,int duration,bool quiet,bool foodHack){
        if(SkipLocalFlask(player))next(player,type,duration,quiet,foodHack);
        else flask(next,player,type,duration,quiet,foodHack);
    }

    static void DelBuff(On_Player.hook_DelBuff flask,On_Player.orig_DelBuff next,Player player,int index){
        if(SkipLocalFlask(player))next(player,index);
        else flask(next,player,index);
    }
}
