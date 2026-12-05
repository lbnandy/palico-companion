using System;
using System.Linq;
using System.Collections.Generic;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

internal static class CompanionDialogueManual {
    // Shared panel categories and catalog, independent of how a question is phrased.
    internal static object Equipment(CompanionPlayer s,bool detail){
        object Entry(int kind)=>new{name=TrainingCatalog.Entries[kind].Name,
            effect=DialogueClient.PlainText(TrainingGuideCopy.Detail(kind,s.Training.Tier),detail?340:160)};
        return new{
            subject="companion",
            attributeMode=CompanionEquipment.Independent(s)?"independent":"inherited",
            weapons=new{main=s.Gear[0].IsAir?null:s.Gear[0].Name,minion=CompanionWeapons.Summon(s.Gear).IsAir?null:CompanionWeapons.Summon(s.Gear).Name,sentry=CompanionWeapons.Sentry(s.Gear).IsAir?null:CompanionWeapons.Sentry(s.Gear).Name},
            combatEquipment=s.Gear.Where(i=>!i.IsAir).Select(i=>i.Name).ToArray(),
            work=new{label=CompanionText.Get("Catalog.WorkGear"),slots=1,equipped=s.Training.Slots[3].IsAir?null:s.Training.Slots[3].Name,
                choices=detail?Enumerable.Range(0,TrainingCatalog.Entries.Length).Where(TrainingCatalog.WorkGear).Select(Entry).ToArray():null},
            support=new{label=CompanionText.Get("Catalog.SupportGear"),slots=s.Training.Count(s.Player),
                equipped=s.Training.Slots.Take(s.Training.Count(s.Player)).Where(i=>!i.IsAir).Select(i=>i.Name).ToArray(),
                choices=detail?Enumerable.Range(0,TrainingCatalog.Entries.Length).Where(TrainingCatalog.Support).Select(Entry).ToArray():null},
            scope="Work and support are dedicated Palico panel slots accepting only their listed equipment, distinct from weapons, armor and accessories. These are catalog choices, not owned items or proof of availability. Detailed effects and recipes can be queried. Ordinary picks/axes are not work-slot equipment."
        };
    }
    static bool MentionsMount(string q)=>CompanionGameKnowledge.Has(q,"呆狗","palamute","pup r.");
    static bool MentionsVanity(string q)=>CompanionGameKnowledge.Has(q,"猎仁","lance gunn");
    internal static bool Requested(string q){
        bool Has(params string[] words)=>CompanionGameKnowledge.Has(q,words);
        if(MentionsMount(q)||MentionsVanity(q)||Has("继承模式","独立配装","地形按钮","镐子按钮","剑按钮","钓鱼按钮","协同模式","呆猫面板","inheritance mode","independent equipment","assist mode","palico panel"))return true;
        bool self=Has("呆猫","猫猫","你","伙伴","palico","your","you","companion");
        return self&&(Has("功能","能做什么","会做什么","怎么用","怎么设置","按钮","模式","指令","称呼","喂食","摸摸","训练","驻守","收起","不工作","不钓鱼","不砍树","不攻击","abilities","can you do","settings","button","mode","feed","petting","training","station","stow","how to use")||
            Has("怎么","如何","能不能","会不会","帮我","how","can you")&&Has("钓鱼","砍树","挖矿","种植","建造","照明","火把","收纳","拾取","fishing","fish","mine","chop","plant","build","light","torch","storage","pickup"));
    }
    internal static KnowledgeAnswer Query(CompanionPlayer s,string q){
        bool Has(params string[] words)=>CompanionGameKnowledge.Has(q,words);
        var pages=new List<int>();
        void Page(int id,bool when){if(when&&!pages.Contains(id))pages.Add(id);}
        Page(TrainingGuideCopy.SaddlePage,MentionsMount(q));
        Page(TrainingGuideCopy.VanityPage,MentionsVanity(q));
        Page(7,Has("装备","继承","独立","训练","能力","equipment","inherit","training","ability","abilities"));
        Page(2,Has("战斗","攻击","剑","召唤","combat","attack","sword","summon"));
        Page(5,Has("钓鱼","鱼竿","fishing","fish"));
        Page(3,Has("地形","镐","挖","矿","砍树","种植","建造","工作","协同","mining","dig","tree","plant","build","work","assist"));
        Page(4,Has("照明","火把","探险","light","torch","explor"));
        Page(6,Has("背包","收纳","补给","拾取","弹药","药品","药水","bag","storage","restock","pickup","ammo","ammunition","potion","potions","supplies"));
        Page(8,Has("联机","多人","存档","multiplayer","save"));
        bool overview=pages.Count==0&&Has("功能","能做什么","会做什么","abilities","can you do");
        if(pages.Count==0)pages.Add(1);
        string Ui(string key)=>CompanionText.Resolve(Language.GetTextValue("Mods.PalicoCompanion.UI."+key));
        var modeHints=new List<string>();
        if(Has("按钮","模式","协同","自动","钓鱼","砍树","工作","button","mode","assist","automatic","fish","chop","work")){
            foreach(var mode in Enum.GetValues<CompanionWorkMode>()){
                modeHints.Add(CompanionWorkModes.Hint("Work",mode));modeHints.Add(CompanionWorkModes.Hint("Fishing",mode));
            }
            foreach(var mode in Enum.GetValues<CompanionCombatMode>()){
                string key=CompanionCombatModes.Key(mode);modeHints.Add(Ui(key)+": "+Ui(key+"Hint"));
            }
        }
        var settings=new List<object>();
        foreach(string name in Has("称呼","名字","name","address")?new[]{"PlayerAddress"}:
            Has("照明","火把","torch","light")?new[]{"Lighting"}:
            Has("台词","聊天栏","头顶","speech","chat display")?new[]{"Chatter","SpeechDisplay"}:Array.Empty<string>()){
            string key="Mods.PalicoCompanion.Configs.CompanionConfig."+name;
            settings.Add(new{label=Language.GetTextValue(key+".Label"),help=Language.GetTextValue(key+".Tooltip")});
        }
        return new(true,DialogueClient.Data(new{
            source="current Palico in-game guide, native button tooltips and setting descriptions",
            guide=pages.Take(2).Select(i=>new{page=i,text=DialogueClient.PlainText(TrainingGuideCopy.Page(i),2400)}),
            overview=overview?Enumerable.Range(2,7).Select(i=>DialogueClient.PlainText(TrainingGuideCopy.Page(i),320)).ToArray():Array.Empty<string>(),
            controls=modeHints.Select(t=>DialogueClient.PlainText(t,300)),settings,
            current=new{work=s.WorkMode.ToString(),fishing=s.FishingMode.ToString(),combat=s.CombatMode.ToString(),
                attributeMode=CompanionEquipment.Independent(s)?"independent":"inherited",stowed=s.Stowed,paused=s.Paused},
            limits="Selected manual excerpts only. Do not invent unlisted controls or mechanics. The current chatActions options describe which controls are available in conversation. If the requested rule is absent, say it is not confirmed."
        }),Manual:true);
    }
}
