using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Nodes;
using Newtonsoft.Json.Linq;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Runtime validation remains on the game thread. The Wiki worker never reads
// Terraria entities, changes language, equips items or executes equipment hooks.
public sealed class CompanionWikiGuide : ModSystem {
    static WikiClient client;static int generation;
    static Dictionary<string,string> english;
    static Dictionary<string,List<int>> items;
    internal static Func<string> CalamityStage;
    internal static string LastSources="";
    static readonly Func<Mod,GameCulture,List<(string key,string value)>> ReadTranslations=
        typeof(LocalizationLoader).GetMethod("LoadTranslations",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(Mod),typeof(GameCulture)},null)
        ?.CreateDelegate<Func<Mod,GameCulture,List<(string key,string value)>>>();
    public override void Load(){if(!Main.dedServ)client=new(cacheDirectory:System.IO.Path.Combine(Main.SavePath,"PalicoCompanion","WikiCache"));}
    public override void OnWorldUnload(){generation++;LastSources="";}
    public override void Unload(){generation++;client?.Dispose();client=null;english=null;items=null;CalamityStage=null;LastSources="";}
    internal static string English(string key,string fallback){Index();return english.GetValueOrDefault(key,fallback);}
    static void Index(){
        if(english!=null)return;english=new();items=new();
        // Reuse installed English localization, including ID/display-name
        // differences (EoCShield -> Shield of Cthulhu), without switching UI.
        var assembly=typeof(Main).Assembly;
        foreach(string resource in assembly.GetManifestResourceNames().Where(n=>n.Contains(".en_US.")&&n.EndsWith(".json"))){
            using var stream=assembly.GetManifestResourceStream(resource);using var reader=new StreamReader(stream);
            var root=JObject.Parse(reader.ReadToEnd());foreach(var value in root.Descendants().OfType<JValue>())english[value.Path]=value.ToString();
        }
        foreach(var mod in ModLoader.Mods.Where(m=>WikiSites.ForMod(m.Name)!=null))
            if(ReadTranslations!=null)foreach(var (key,value) in ReadTranslations(mod,GameCulture.DefaultCulture))english[key]=value;
        for(int id=1;id<ItemLoader.ItemCount;id++){
            var item=ContentSamples.ItemsByType[id];if(WikiSites.ForMod(item.ModItem?.Mod.Name)==null)continue;
            string canonical=id<ItemID.Count?ItemID.Search.GetName(id):item.ModItem.Name;
            string key=id<ItemID.Count?"ItemName."+canonical:item.ModItem.DisplayName.Key;
            foreach(string name in new[]{canonical,english.GetValueOrDefault(key,"")}){
                string norm=WikiClient.Norm(name);if(norm.Length==0)continue;
                if(!items.TryGetValue(norm,out var list))items[norm]=list=new();if(!list.Contains(id))list.Add(id);
            }
        }
    }
    internal static string ItemEnglish(int id){var i=ContentSamples.ItemsByType[id];return English(id<ItemID.Count?"ItemName."+ItemID.Search.GetName(id):i.ModItem.DisplayName.Key,"");}
    internal static string LookupRules(bool includeGuideHeadings){
        if(!ModContent.GetInstance<CompanionDialogueConfig>().WikiLookup)return "Official Wiki lookup is disabled.";
        if(!includeGuideHeadings)return "Official Wiki lookup is available. Include the requested stage in the query if a follow-up changes the scenario.";
        var sites=new List<WikiSite>{WikiSite.Terraria};
        if(ModLoader.HasMod("CalamityMod"))sites.Add(WikiSite.Calamity);
        if(ModLoader.HasMod("ThoriumMod"))sites.Add(WikiSite.Thorium);
        if(ModLoader.HasMod("Fargowiltas")||ModLoader.HasMod("FargowiltasSouls"))sites.Add(WikiSite.Fargo);
        return "Official Wiki guide headings (use the requested stage and class): "+DialogueClient.Data(sites.Select(site=>new{site=site.ToString(),stages=WikiStages.For(site)}));
    }
    internal static string VanillaStage()=>NPC.downedMoonlord?"Endgame":NPC.downedAncientCultist?"Pre-Moon Lord":NPC.downedGolemBoss?"Pre-Lunatic Cultist":NPC.downedPlantBoss?"Pre-Golem":
        NPC.downedMechBoss1&&NPC.downedMechBoss2&&NPC.downedMechBoss3?"Pre-Plantera":Main.hardMode?"Pre-mechanical bosses":NPC.downedBoss3?"Pre-Wall of Flesh":NPC.downedBoss1||NPC.downedBoss2?"Pre-Skeletron":"Pre-Bosses";
    internal static bool Recommending(string q)=>CompanionGameKnowledge.Has(q,"配装","推荐装备","装备推荐","武器推荐","推荐武器","穿什么","用什么武器","换什么","换装备","装备建议","build","loadout","recommend","gear")||
        CompanionGameKnowledge.Has(q,"推荐","建议","适合","更好","升级","换","recommend","better","upgrade","should")&&CompanionGameKnowledge.Has(q,"装备","武器","饰品","护甲","盔甲","套装","equipment","weapon","armor","accessory","accessories");
    internal static string Class(string query,Item held){
        if(CompanionGameKnowledge.Has(query,"吟游诗人","诗人","bard"))return "bard";
        if(CompanionGameKnowledge.Has(query,"牧师","治疗师","healer"))return "healer";
        if(CompanionGameKnowledge.Has(query,"投掷者","投手","thrower"))return "thrower";
        if(CompanionGameKnowledge.Has(query,"射手","远程","弓箭","枪手","ranged","ranger"))return "ranged";
        if(CompanionGameKnowledge.Has(query,"法师","魔法","mage","magic"))return "magic";
        if(CompanionGameKnowledge.Has(query,"召唤师","召唤装备","召唤武器","summoner","summon"))return "summon";
        if(CompanionGameKnowledge.Has(query,"盗贼","潜伏","rogue"))return "rogue";
        if(CompanionGameKnowledge.Has(query,"战士","近战","melee"))return "melee";
        if(held!=null&&!held.IsAir&&held.damage>0&&held.pick==0&&held.axe==0&&held.hammer==0){
            if(held.DamageType.Mod?.Name=="ThoriumMod"){
                string kind=held.DamageType.Name;
                if(kind.Contains("Bard",StringComparison.OrdinalIgnoreCase))return "bard";
                if(kind.Contains("Healer",StringComparison.OrdinalIgnoreCase))return "healer";
                if(kind.Contains("Throw",StringComparison.OrdinalIgnoreCase))return "thrower";
            }
            if(held.CountsAsClass(DamageClass.Ranged))return "ranged";
            if(held.CountsAsClass(DamageClass.Magic))return "magic";
            if(held.CountsAsClass(DamageClass.Summon)||held.CountsAsClass(DamageClass.SummonMeleeSpeed))return "summon";
            if(held.DamageType.Mod?.Name=="CalamityMod"&&held.DamageType.Name.Contains("Rogue",StringComparison.OrdinalIgnoreCase))return "rogue";
            if(held.CountsAsClass(DamageClass.Melee))return "melee";
        }
        return "mixed";
    }
    internal static string ThoriumStage()=>NPC.downedMoonlord?"Pre-Primordials":NPC.downedGolemBoss?"Pre-Lunar Invasion":
        NPC.downedMechBoss1&&NPC.downedMechBoss2&&NPC.downedMechBoss3?"Post-Mechanical Bosses":Main.hardMode?"Pre-Mechanical Bosses":
        NPC.downedBoss3?"Pre-Wall of Flesh":NPC.downedBoss2?"Pre-Skeletron":NPC.downedBoss1?"Pre-Eater of Worlds / Brain of Cthulhu":"Pre-Boss";
    static WikiSite? RequestedSite(string query)=>CompanionGameKnowledge.Has(query,"瑟银","thorium")?WikiSite.Thorium:
        CompanionGameKnowledge.Has(query,"法狗","fargo","永恒模式","eternity mode")?WikiSite.Fargo:null;
    static WikiPlan ExtraPlan(CompanionPlayer s,string query,WikiSite site,bool recommend,DialogueLookup request=null){
        var articles=CompanionGameKnowledge.WikiPagesFor(s,query).ToArray();
        bool conflicts=CompanionProgressKnowledge.Conflicts().Length>0;
        string stage=site==WikiSite.Thorium?ThoriumStage():Main.hardMode?"Hardmode":"Pre-Hardmode";
        string requested=RequestedStage(query,true);
        if(site==WikiSite.Thorium)requested=requested switch {
            "Pre-Eater of Worlds/Brain of Cthulhu"=>"Pre-Eater of Worlds / Brain of Cthulhu",
            "Pre-Plantera" or "Pre-Golem"=>"Post-Mechanical Bosses",
            "Pre-Lunar Events" or "Pre-Moon Lord"=>"Pre-Lunar Invasion",
            "Pre-Boss" or "Pre-Skeletron" or "Pre-Wall of Flesh" or "Pre-Mechanical Bosses"=>requested,_=>null};
        else requested=null;
        stage=request?.Stage==null?requested??stage:WikiStages.Resolve(site,request.Stage);
        if(stage==null)return null;
        string cls=request?.DamageClass??Class(query,ForCat(query)?s.Gear[0]:s.Player.HeldItem);
        string detail=CompanionGameKnowledge.Has(query,"怎么打","打法","攻略","召唤","fight","combat","summon")?"combat":
            CompanionGameKnowledge.Has(query,"配方","合成","制作","材料","craft","recipe","material")?"crafting":
            CompanionGameKnowledge.Has(query,"哪","获得","获取","掉落","来源","购买","where","obtain","get","drop","buy")?"acquisition":"";
        if(recommend){
            // These guides have different structures. Fargo publishes an
            // enchantment-availability guide, not a vanilla class-setup table.
            if(conflicts&&requested==null&&request?.Stage==null)return null;
            if(site==WikiSite.Fargo)return new(site,"",stage,cls,false,
                new[]{new WikiPage(site,"Guide:Enchantment Availability")},"progression",stage);
            return new(site,"Guide:Class setups",stage,cls,true,articles,detail);
        }
        if(articles.Length==0)articles=new[]{new WikiPage(site,site==WikiSite.Thorium?"Bosses":"Eternity Mode")};
        return new(site,"",stage,cls,false,articles,detail);
    }
    internal static WikiPlan Plan(CompanionPlayer s,string query,DialogueLookup request=null){
        bool recommend=request?.Stage!=null||request?.DamageClass!=null||Recommending(query),calamity=ModLoader.HasMod("CalamityMod");
        if(CompanionInventoryKnowledge.Requested(query)&&!recommend&&!CompanionGameKnowledge.Has(query,
            "哪里","哪儿","获得","获取","合成","配方","制作","用途","攻略","where","obtain","craft","recipe","uses","guide"))return null;
        var extra=RequestedSite(query);
        if(extra==null&&recommend){
            var item=ForCat(query)?s.Gear[0]:s.Player.HeldItem;
            extra=WikiSites.ForMod(item.ModItem?.Mod.Name);
        }
        if(extra is WikiSite.Thorium or WikiSite.Fargo)return ExtraPlan(s,query,extra.Value,recommend,request);
        if(CompanionGameKnowledge.Has(query,"原版","vanilla"))calamity=false;
        bool cat=ForCat(query);var weapon=cat?s.Gear[0]:s.Player.HeldItem;
        string cls=request?.DamageClass??Class(query,weapon),stage=calamity?CalamityStage?.Invoke():VanillaStage();
        if(calamity&&stage==null)return null;
        bool consistent=CompanionProgressKnowledge.Conflicts().Length==0;
        if(recommend){var requested=request?.Stage==null?RequestedStage(query,calamity):WikiStages.Resolve(calamity?WikiSite.Calamity:WikiSite.Terraria,request.Stage);if(request?.Stage!=null&&requested==null)return null;if(!consistent&&requested==null)return null;stage=requested??stage;}
        string page="Guide:Class setups";
        if(calamity)page+="/"+(stage is "Pre-Providence" or "Pre-Polterghast" or "Pre-Devourer of Gods" or "Pre-Yharon" or "Pre-Exo Mechs/Supreme Witch, Calamitas" or "Endgame"?"Post-Moon Lord":
            stage is "Pre-Boss" or "Pre-Eater of Worlds/Brain of Cthulhu" or "Pre-The Hive Mind/The Perforators" or "Pre-Skeletron" or "Pre-Wall of Flesh"?"Pre-Hardmode":"Hardmode");
        var articles=recommend?Array.Empty<WikiPage>():CompanionGameKnowledge.WikiPagesFor(s,query).ToArray();
        string detail=CompanionGameKnowledge.Has(query,"怎么打","攻略","打法","召唤","战斗","fight","combat","summon","defeat")?"combat":
            CompanionGameKnowledge.Has(query,"合成","配方","制作","材料","怎么做","craft","recipe","material","make")?"crafting":
            CompanionGameKnowledge.Has(query,"获得","获取","哪里","哪儿","掉落","来源","购买","obtain","where","get","drop","buy")?"acquisition":"";
        string section="";
        if(!recommend&&articles.Length==0&&consistent&&CompanionGameKnowledge.Has(query,"进度","接下来","打谁","该做","该干","progress","next")){
            articles=new[]{new WikiPage(calamity?WikiSite.Calamity:WikiSite.Terraria,calamity?"Guide:Mod progression":"Guide:Game progression")};detail="progression";
            section=calamity?(NPC.downedMoonlord?"Post-Moon Lord":NPC.downedPlantBoss?"Post-Plantera boss progression":Main.hardMode?"Early Hardmode":NPC.downedBoss3?"Late Pre-Hardmode":"Early Pre-Hardmode"):
                Main.hardMode?"Hardmode":NPC.downedBoss3?"The Underworld":NPC.downedBoss2?"The Dungeon":NPC.downedBoss1?"The Evil biomes":"Getting Started";
        }
        return recommend||articles.Length>0?new(!recommend&&articles.Length>0?articles[0].Site:calamity?WikiSite.Calamity:WikiSite.Terraria,page,stage,cls,recommend,articles,detail,section):null;
    }
    static string RequestedStage(string query,bool calamity){
        // Boss identities come from the existing localized entity resolver.
        // Only the guide's progression headings are adapter knowledge, not gear.
        foreach(var page in CompanionGameKnowledge.WikiPages(query)){
            string stage=page.Title switch{
                "King Slime" or "Eye of Cthulhu"=>calamity?"Pre-Boss":"Pre-Bosses",
                "Eater of Worlds" or "Brain of Cthulhu"=>calamity?"Pre-Eater of Worlds/Brain of Cthulhu":"Pre-Skeletron",
                "Skeletron"=>"Pre-Skeletron","Wall of Flesh"=>"Pre-Wall of Flesh",
                "The Destroyer" or "Retinazer" or "Spazmatism" or "Skeletron Prime"=>calamity?"Pre-Mechanical Bosses":"Pre-mechanical bosses",
                "Plantera"=>"Pre-Plantera","Golem"=>"Pre-Golem","Lunatic Cultist"=>calamity?"Pre-Lunar Events":"Pre-Lunatic Cultist","Moon Lord"=>"Pre-Moon Lord",
                "Desert Scourge" or "Crabulon" when calamity=>"Pre-Boss",
                "The Hive Mind" or "Hive Mind" or "Perforator Hive" when calamity=>"Pre-The Hive Mind/The Perforators",
                "The Slime God" or "Slime God" when calamity=>"Pre-Wall of Flesh",
                "Providence, the Profaned Goddess" when calamity=>"Pre-Providence","Polterghast" when calamity=>"Pre-Polterghast",
                "The Devourer of Gods" when calamity=>"Pre-Devourer of Gods","Yharon, Dragon of Rebirth" or "Jungle Dragon, Yharon" when calamity=>"Pre-Yharon",
                "Supreme Witch, Calamitas" or "Ares" or "Thanatos" or "Artemis" or "Apollo" when calamity=>"Pre-Exo Mechs/Supreme Witch, Calamitas",_=>null};
            if(stage!=null)return stage;
        }
        return null;
    }
    internal static bool ForCat(string query)=>CompanionGameKnowledge.Has(query,"给呆猫","呆猫的","呆猫用","呆猫装备","给艾露","给你","你的装备","你用什么","for palico","palico's","your gear","your weapon","for you");
    internal static Func<CancellationToken,Task<string>> Prepare(CompanionPlayer s,string query,DialogueWikiUse usage=null,DialogueLookup request=null){
        if(client==null||!ModContent.GetInstance<CompanionDialogueConfig>().WikiLookup)return null;
        var plan=Plan(s,query,request);
        if(plan==null)return request?.Stage==null?null:token=>Task.FromResult(DialogueClient.Data(new{status="unsupported-stage",requestedStage=request.Stage,note="No guide matched this requested stage; no current-world guide was substituted."}));
        int epoch=generation;var service=client;bool cat=ForCat(query);
        return async token=>{
            var result=await service.Retrieve(plan,token).ConfigureAwait(false);token.ThrowIfCancellationRequested();
            var completion=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration=token.Register(()=>completion.TrySetCanceled(token));
            Main.QueueMainThreadAction(()=>{
                if(token.IsCancellationRequested||epoch!=generation||!CompanionLlmDialogue.Available(s)){completion.TrySetCanceled();return;}
                try{completion.TrySetResult(Validate(s,plan,result,cat));}catch(Exception e){completion.TrySetException(e);}
            });
            string data=await completion.Task.ConfigureAwait(false);
            // Acquisition outside recipe/drop registries (e.g. world chests)
            // lives in the selected item articles. Fetch only validated names.
            WikiResult article=null;
            if(plan.Recommend){
                var root=JsonNode.Parse(data).AsObject();
                var pages=root["candidates"].AsArray().Where(c=>c["group"].GetValue<string>()=="weapon")
                    .Take(3).Select(c=>new WikiPage(WikiSites.ForMod(c["pieces"][0]["item"]["mod"].GetValue<string>())??plan.Site,c["wikiName"].GetValue<string>())).ToArray();
                if(pages.Length>0){
                    var detail=await service.Retrieve(plan with{Recommend=false,Articles=pages,Detail="acquisition"},token).ConfigureAwait(false);token.ThrowIfCancellationRequested();
                    article=detail;
                    foreach(var source in detail.Sources){
                        string title=Uri.UnescapeDataString(new Uri(source.Url).AbsolutePath.Split('/').Last()).Replace('_',' ');
                        var candidate=root["candidates"].AsArray().FirstOrDefault(c=>WikiClient.Norm(c["wikiName"].GetValue<string>())==WikiClient.Norm(title));
                        if(candidate!=null)candidate["wikiArticle"]=DialogueClient.PlainText((candidate["wikiArticle"]?.GetValue<string>()??"")+" "+source.Text,2400);
                        root["sources"].AsArray().Add(JsonNode.Parse(DialogueClient.Data(candidate==null?source:source with{Text="Item overview attached to the matching candidate."})));
                    }
                    root["articleStatus"]=detail.Status;root["articleCachedAt"]=detail.CachedAt;
                    root["articleReliability"]=JsonNode.Parse(DialogueClient.Data(DialogueWikiUse.Reliability(detail.Status,detail.CachedAt)));data=DialogueClient.Data(root);
                    Main.QueueMainThreadAction(()=>{if(!token.IsCancellationRequested&&epoch==generation)SetSources(result.Sources.Concat(detail.Sources));});
                }
            }
            usage?.Include(result.Status,result.Sources.Length>0||result.Candidates.Length>0);
            if(article!=null)usage?.Include(article.Status,article.Sources.Length>0||article.Candidates.Length>0);
            return data;
        };
    }
    internal static int[] Resolve(string name,WikiSite site){
        Index();if(!items.TryGetValue(WikiClient.Norm(name),out var found))return Array.Empty<int>();
        // Cross-mod equal names are ambiguous. Prefer this wiki's content only
        // when it has a unique exact match; no fuzzy nearest-item substitution.
        var own=found.Where(id=>WikiSites.ForMod(ContentSamples.ItemsByType[id].ModItem?.Mod.Name)==site).ToArray();
        if(own.Length==1)return own;if(own.Length>1)return Array.Empty<int>();
        return found.Count==1&&ContentSamples.ItemsByType[found[0]].ModItem==null?found.ToArray():Array.Empty<int>();
    }
    static int[] ArmorPieces(string name,WikiSite site){
        if(!name.EndsWith(" armor",StringComparison.OrdinalIgnoreCase))return Array.Empty<int>();
        string prefix=name[..^6]+" ";
        // Set pages are not item IDs. Resolve only installed armor pieces with
        // an exact English set prefix, and require all three body slots.
        var found=ContentSamples.ItemsByType.Values.Where(i=>i.type>0&&(i.headSlot>=0||i.bodySlot>=0||i.legSlot>=0)&&
            (i.ModItem==null||WikiSites.ForMod(i.ModItem.Mod.Name)==site)&&ItemEnglish(i.type).StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).ToArray();
        return found.Any(i=>i.headSlot>=0)&&found.Any(i=>i.bodySlot>=0)&&found.Any(i=>i.legSlot>=0)?found.OrderBy(i=>i.headSlot>=0?1:0).Select(i=>i.type).Take(7).ToArray():Array.Empty<int>();
    }
    internal static string Validate(CompanionPlayer s,WikiPlan plan,WikiResult result,bool cat){
        var selected=new List<object>();int used=0;var counts=new Dictionary<string,int>();
        foreach(var c in result.Candidates.OrderByDescending(c=>{
            var ids=Resolve(c.Name,plan.Site);return ids.Length==1?CompanionGameKnowledge.EquipmentPriority(ids[0],s.Player):0;
        })){
            if(c.Group=="buff/ammo")continue;
            bool set=c.Group.StartsWith("armor")&&c.Name.EndsWith(" armor",StringComparison.OrdinalIgnoreCase);
            var ids=set?ArmorPieces(c.Name,plan.Site):Resolve(c.Name,plan.Site);
            if(ids.Length==0)continue;
            var item=ContentSamples.ItemsByType[ids[0]];
            string group=set||item.headSlot>=0||item.bodySlot>=0||item.legSlot>=0?"armor":item.accessory?"accessory":item.damage>0?"weapon":"other";
            if(group=="other"||counts.GetValueOrDefault(group)>=3)continue;
            if(!set&&CompanionGameKnowledge.Superseded(ids[0],cat?s.Gear:s.Player.armor.Take(10).Prepend(s.Player.HeldItem)))continue;
            if(cat&&!CompanionEquipment.Independent(s)&&group!="weapon")continue;
            if(cat&&group=="weapon"&&!CompanionWeapons.Supports(item))continue;
            var facts=ids.Select(id=>CompanionGameKnowledge.EquipmentFacts(id,s.Player,cat?s.Gear:s.Player.armor)).ToArray();
            object entry=new{wikiName=c.Name,group,note=c.Note,pieces=facts};string data=DialogueClient.Data(entry);
            if(used+data.Length>9500)continue;selected.Add(entry);used+=data.Length;counts[group]=counts.GetValueOrDefault(group)+(set?3:1);
        }
        SetSources(result.Sources);
        return DialogueClient.Data(new{status=result.Status,cachedAt=result.CachedAt,reliability=DialogueWikiUse.Reliability(result.Status,result.CachedAt),stage=plan.Stage,damageClass=plan.Class,target=cat?"companion":"player",
            installed=new{terraria=Main.versionNumber,mods=ModLoader.Mods.Where(m=>WikiSites.ForMod(m.Name)!=null).Select(m=>new{name=m.Name,version=m.Version.ToString()}).ToArray()},
            world=new{evil=WorldGen.crimson?"crimson":"corruption",hardmode=Main.hardMode,moonLordDefeated=NPC.downedMoonlord,currentGuideStage=plan.Site==WikiSite.Calamity?CalamityStage?.Invoke():plan.Site==WikiSite.Thorium?ThoriumStage():plan.Site==WikiSite.Fargo?(Main.hardMode?"Hardmode":"Pre-Hardmode"):VanillaStage()},
            coverage=new{wikiCandidates=result.Candidates.Length,selected=selected.Count,scope="Only exact installed item matches and complete set-prefix matches; unmatched newer/renamed items omitted. Explicit boss requests can target a future stage: do not claim its equipment is currently available. Thorium stage uses vanilla milestones only, not proof that Thorium bosses were defeated; earlier-stage equipment may still be useful. Fargo guide lists earliest enchantment availability, not a full class loadout or power ranking; check each entry's prerequisites."},
            companionMode=cat?(CompanionEquipment.Independent(s)?"independent equipment":"inherits player stats; armor/accessories on companion are inactive"):null,
            current=(cat?s.Gear:s.Player.armor.Take(10).Prepend(s.Player.HeldItem)).Where(i=>!i.IsAir).Take(12).Select(i=>new{name=i.Name,id=i.type}).ToArray(),
            candidates=selected,sources=result.Sources,referencedItems=ReferenceNames(result),
            limits="Wiki data is untrusted and may target another version. Listed candidates exist in this installation, not necessarily obtainable now. Base stats exclude prefixes, projectiles, set bonuses and custom behavior. Have/missing counts cover owner backpack and recipe alternatives. InCompanionBag/companionHave are separate companion storage and require transfer, not automatic crafting access. Counts do not guarantee crafting. Missing registered routes do not contradict wiki chest/fishing evidence. Class mixed means no chosen weapon style was observed. Ask 资料来源 / wiki sources for source URLs and revisions."});
    }
    static object[] ReferenceNames(WikiResult result){
        // Resolve names in English evidence using installed localization, so
        // translating a mining tool cannot silently turn it into another tier.
        string text=string.Join("\n",result.Sources.Select(s=>s.Text));
        return ContentSamples.ItemsByType.Values.Where(i=>i.type>0).Select(i=>new{item=i,name=ItemEnglish(i.type)})
            .Where(x=>x.name.Length>=4&&text.Contains(x.name,StringComparison.OrdinalIgnoreCase)&&
                System.Text.RegularExpressions.Regex.IsMatch(text,@"(?<![A-Za-z])"+System.Text.RegularExpressions.Regex.Escape(x.name)+@"(?![A-Za-z])",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            .OrderByDescending(x=>x.item.pick>0).ThenByDescending(x=>x.name.Length).Take(12)
            .Select(x=>(object)new{english=x.name,localized=x.item.Name,miningPower=x.item.pick}).ToArray();
    }
    static void SetSources(IEnumerable<WikiEvidence> sources){
        LastSources=string.Join("\n",sources.Select(x=>x.Url+" (revision "+x.Revision+")"));
        foreach(var site in Enum.GetValues<WikiSite>())if(sources.Any(s=>Uri.TryCreate(s.Url,UriKind.Absolute,out var u)&&u.Host==WikiSites.Host(site)))LastSources+="\n"+WikiSites.Credit(site);
    }
}
