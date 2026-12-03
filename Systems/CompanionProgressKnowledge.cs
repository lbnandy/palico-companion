using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

public sealed class CompanionProgressKnowledge : ModSystem {
    sealed record Boss(int Npc,Func<bool> Downed,int Summon=0);
    static readonly Boss[] vanilla={
        new(NPCID.KingSlime,()=>NPC.downedSlimeKing,ItemID.SlimeCrown),new(NPCID.EyeofCthulhu,()=>NPC.downedBoss1,ItemID.SuspiciousLookingEye),
        new(NPCID.EaterofWorldsHead,()=>NPC.downedBoss2,ItemID.WormFood),new(NPCID.BrainofCthulhu,()=>NPC.downedBoss2,ItemID.BloodySpine),
        new(NPCID.QueenBee,()=>NPC.downedQueenBee,ItemID.Abeemination),new(NPCID.SkeletronHead,()=>NPC.downedBoss3),new(NPCID.Deerclops,()=>NPC.downedDeerclops,ItemID.DeerThing),
        new(NPCID.WallofFlesh,()=>Main.hardMode,ItemID.GuideVoodooDoll),new(NPCID.QueenSlimeBoss,()=>NPC.downedQueenSlime,ItemID.QueenSlimeCrystal),
        new(NPCID.Retinazer,()=>NPC.downedMechBoss2,ItemID.MechanicalEye),new(NPCID.TheDestroyer,()=>NPC.downedMechBoss1,ItemID.MechanicalWorm),new(NPCID.SkeletronPrime,()=>NPC.downedMechBoss3,ItemID.MechanicalSkull),
        new(NPCID.Plantera,()=>NPC.downedPlantBoss),new(NPCID.Golem,()=>NPC.downedGolemBoss,ItemID.LihzahrdPowerCell),new(NPCID.DukeFishron,()=>NPC.downedFishron,ItemID.TruffleWorm),
        new(NPCID.HallowBoss,()=>NPC.downedEmpressOfLight,ItemID.EmpressButterfly),new(NPCID.CultistBoss,()=>NPC.downedAncientCultist),new(NPCID.MoonLordCore,()=>NPC.downedMoonlord,ItemID.CelestialSigil)
    };
    static Dictionary<string,Dictionary<string,object>> checklist;
    static bool queried;
    internal static Func<string[]> ExtraConflicts;
    internal static string[] Conflicts()=>!Main.hardMode?vanilla.Skip(8).Where(b=>b.Downed()).Select(b=>Lang.GetNPCNameValue(b.Npc)+" has a defeated record although the world has not entered Hardmode").Concat(ExtraConflicts?.Invoke()??Array.Empty<string>()).ToArray():Array.Empty<string>();
    public override void Unload(){checklist=null;queried=false;ExtraConflicts=null;}
    static IEnumerable<Dictionary<string,object>> Checklist(){
        if(!queried){queried=true;
            if(ModLoader.TryGetMod("BossChecklist",out var mod))try{
                checklist=mod.Call("GetBossInfoDictionary",ModContent.GetInstance<PalicoCompanion>(),"1.6") as Dictionary<string,Dictionary<string,object>>;
            }catch(Exception){/* Optional integration must not prevent dialogue. */}
        }
        return checklist?.Values??Enumerable.Empty<Dictionary<string,object>>();
    }
    static bool Downed(Dictionary<string,object> entry){try{return entry.GetValueOrDefault("downed") is Func<bool> get&&get();}catch(Exception){return false;}}
    static object Entry(Dictionary<string,object> e){
        string name=(e.GetValueOrDefault("displayName") as LocalizedText)?.Value??e.GetValueOrDefault("key")?.ToString();string spawn=null;
        try{spawn=(e.GetValueOrDefault("spawnInfo") as Func<LocalizedText>)?.Invoke()?.Value;}catch(Exception){}
        return new{name,source=e.GetValueOrDefault("modSource"),worldDefeated=Downed(e),spawn=CompanionGameKnowledge.Clean(spawn,350),summonItems=(e.GetValueOrDefault("spawnItems") as List<int>)?.Take(3).Select(Lang.GetItemNameValue).ToArray()};
    }
    internal static object Current(Player p){
        var conflicts=Conflicts();var suggested=Checklist().Where(e=>conflicts.Length==0).Where(e=>e.GetValueOrDefault("isBoss") is true&&!Downed(e)).OrderBy(e=>Convert.ToSingle(e.GetValueOrDefault("progression")??999f)).Take(3).Select(Entry).ToArray();
        return new{progressConflicts=conflicts,scope="current WORLD flags, not personal shared memories; undefeated does not mean unlocked or mandatory",evil=WorldGen.crimson?"crimson":"corruption",
            bosses=conflicts.Length>0?null:vanilla.Where(b=>b.Npc!=(WorldGen.crimson?NPCID.EaterofWorldsHead:NPCID.BrainofCthulhu)).Select(b=>new{name=Lang.GetNPCNameValue(b.Npc),defeated=b.Downed()}).ToArray(),
            activeEvent=Main.bloodMoon?"blood moon":Main.eclipse?"solar eclipse":Main.invasionType>0?"invasion":NPC.LunarApocalypseIsUp?"lunar pillars":"none",
            registeredBossChecklistSuggestions=suggested,extra=conflicts.Length>0?null:CompanionGameKnowledge.ExtraProgress?.Invoke(),
            owner=new{lifeCrystals=p.ConsumedLifeCrystals,lifeFruit=p.ConsumedLifeFruit,manaCrystals=p.ConsumedManaCrystals,defense=(int)p.statDefense,hasWings=p.wingsLogic>0},
            nativeGuide=conflicts.Length==0?StageAdvice(p):Array.Empty<string>()};
    }
    internal static object ForNpc(int type,string query){
        var registered=Checklist().FirstOrDefault(e=>e.GetValueOrDefault("npcIDs") is List<int> ids&&ids.Contains(type));
        if(registered!=null)return Entry(registered);
        var boss=vanilla.FirstOrDefault(b=>b.Npc==type||(type==NPCID.Spazmatism&&b.Npc==NPCID.Retinazer));
        if(boss==null)return new{source="no registered boss guide",note="Exact summon conditions and attack patterns not supplied; do not invent mod-specific mechanics."};
        return new{source="vanilla boss identity and current world flags",name=Lang.GetNPCNameValue(type),worldDefeated=boss.Downed(),
            summonItem=boss.Summon>0?CompanionGameKnowledge.ItemInfo(boss.Summon,Main.LocalPlayer):null,
            recipe=boss.Summon>0?Main.recipe.Take(Recipe.numRecipes).Where(r=>r!=null&&!r.Disabled&&r.createItem.type==boss.Summon).Take(1).Select(r=>CompanionGameKnowledge.RecipeInfo(r,Main.LocalPlayer)).ToArray():null,
            note="Summon item association alone does not assert all use conditions. General combat advice must be distinguished from exact mechanics."};
    }
    static string[] StageAdvice(Player p){
        var lines=new List<string>();void D(int i)=>lines.Add(Lang.dialog(i));void H(int i)=>lines.Add(Language.GetTextValue("GuideHelpTextSpecific.Help_"+i));
        // Read the same localized hints and prerequisites used by Main.HelpText,
        // without invoking its UI mutations, advancing its cursor or using RNG.
        if(!NPC.downedBoss1){if(p.ConsumedLifeCrystals<5)D(211);if((int)p.statDefense<=10)D(212);if(p.ConsumedLifeCrystals>=5&&(int)p.statDefense>10)D(WorldGen.crimson?404:213);}
        else if(!NPC.downedBoss2){if(p.ConsumedLifeCrystals<10)D(214);else if(WorldGen.crimson){H(1140);H(1141);}else{D(215);D(216);}}
        else if(!NPC.downedBoss3)D(217);
        else if(!Main.hardMode){if(p.ConsumedLifeCrystals<15)D(218);else{D(219);D(220);}}
        else if(!NPC.downedMechBoss1||!NPC.downedMechBoss2||!NPC.downedMechBoss3){D(WorldGen.crimson?401:222);D(223);if(p.wingsLogic==0)H(1146);}
        else if(!NPC.downedPlantBoss)H(1150);
        else if(!NPC.downedGolemBoss)H(p.inventory.Any(i=>i.type==ItemID.TempleKey)?1151:1152);
        else if(!NPC.downedMoonlord){if(NPC.LunarApocalypseIsUp)H(1158);else if(NPC.AnyNPCs(NPCID.CultistDevote))H(1157);}
        return lines.Where(x=>!string.IsNullOrWhiteSpace(x)).Take(3).Select(x=>CompanionGameKnowledge.Clean(x,250)).ToArray();
    }
    internal static object NativeAdvice(Player p,string query){
        var candidates=new List<string>();
        for(int i=1;i<=1200;i++)foreach(string prefix in new[]{"GuideHelpText.Help_","GuideHelpTextSpecific.Help_"}){
            string key=prefix+i;if(Language.Exists(key))candidates.Add(Language.GetTextValue(key));
        }
        return new{source="native localized Guide hints; topical reference, not an assertion all prerequisites are met",hints=candidates
            .Select(s=>(s,score:DialogueMemory.Relevance(query,s))).Where(x=>x.score>0).OrderByDescending(x=>x.score).Take(3).Select(x=>CompanionGameKnowledge.Clean(x.s,260)).ToArray()};
    }
}
