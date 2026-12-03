using System.Linq;
using Terraria.ModLoader;
using CalamityMod;
using Terraria;

namespace PalicoCompanion.Systems;

[ExtendsFromMod("CalamityMod")]
[JITWhenModsEnabled("CalamityMod")]
public sealed class CalamityDialogueKnowledge : ModSystem {
    // Public Calamity downed-query names, not character adventure records.
    static readonly string[] bosses={"desert scourge","crabulon","hive mind","perforators","slime god","cryogen","aquatic scourge","brimstone elemental","calamitas clone","leviathan","astrum aureus","plaguebringer goliath","ravager","astrum deus","providence","polterghast","old duke","devourer of gods","yharon","exo mechs","supreme calamitas"};
    public override void Load(){
        CompanionGameKnowledge.ExtraProgress=()=>new{source="Calamity public GetBossDowned",worldBosses=bosses.Select(name=>new{name,defeated=ModCalls.GetBossDowned(name)}).ToArray()};
        CompanionWikiGuide.CalamityStage=Stage;
        CompanionProgressKnowledge.ExtraConflicts=()=>bosses.Skip(5).Where(ModCalls.GetBossDowned).Select(name=>name+" has a defeated record although the world has not entered Hardmode").ToArray();
    }
    internal static string Stage(){
        bool D(string name)=>ModCalls.GetBossDowned(name);
        if(NPC.downedMoonlord)return D("exo mechs")&&D("supreme calamitas")?"Endgame":D("yharon")?"Pre-Exo Mechs/Supreme Witch, Calamitas":D("devourer of gods")?"Pre-Yharon":D("polterghast")?"Pre-Devourer of Gods":D("providence")?"Pre-Polterghast":"Pre-Providence";
        if(Main.hardMode){
            int mechs=(NPC.downedMechBoss1?1:0)+(NPC.downedMechBoss2?1:0)+(NPC.downedMechBoss3?1:0);
            return NPC.downedAncientCultist?"Pre-Moon Lord":D("ravager")?"Pre-Lunar Events":NPC.downedGolemBoss?"Post-Golem":NPC.downedPlantBoss?"Pre-Golem":mechs==3?"Pre-Plantera":mechs==2?"Post-Mechanical Boss 2":mechs==1?"Post-Mechanical Boss 1":"Pre-Mechanical Bosses";
        }
        return NPC.downedBoss3?"Pre-Wall of Flesh":D("hive mind")||D("perforators")?"Pre-Skeletron":NPC.downedBoss2?"Pre-The Hive Mind/The Perforators":NPC.downedBoss1||D("desert scourge")?"Pre-Eater of Worlds/Brain of Cthulhu":"Pre-Boss";
    }
    public override void Unload(){CompanionGameKnowledge.ExtraProgress=null;CompanionWikiGuide.CalamityStage=null;CompanionProgressKnowledge.ExtraConflicts=null;}
}
