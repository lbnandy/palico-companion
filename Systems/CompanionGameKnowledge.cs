using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

internal sealed record KnowledgeAnswer(bool Guide,string Data,bool Recommend=false,bool Manual=false);

// Read-only projections of the running game's registries. Index once locally;
// query before starting a worker. No extra LLM round trip, web service or replica
// of crafting/drop execution. Unknown/custom mechanics stay explicitly unknown.
public sealed class CompanionGameKnowledge : ModSystem {
    sealed record Entity(bool Npc,int Id,string Alias);
    sealed record Source(bool Npc,int Id,DropRateInfo Rate);
    static readonly List<Entity> names=new();
    static readonly Dictionary<int,List<Recipe>> recipes=new(),uses=new();
    static readonly Dictionary<int,List<Source>> sources=new();
    static readonly Dictionary<int,List<(AbstractNPCShop Shop,AbstractNPCShop.Entry Entry)>> shops=new();
    static string culture;static bool indexed;
    internal static Func<object> ExtraProgress;
    const int Budget=6200;
    public override void OnWorldLoad()=>Clear();
    public override void Unload(){Clear();ExtraProgress=null;}
    static void Clear(){indexed=false;culture=null;names.Clear();recipes.Clear();uses.Clear();sources.Clear();shops.Clear();}
    internal static string Clean(string text,int max=180)=>DialogueClient.PlainText(text,max);
    static string Norm(string value)=>Regex.Replace((value??"").ToLowerInvariant(),@"[^\p{L}\p{N}]","");
    internal static bool Has(string query,params string[] words)=>words.Any(w=>w.All(c=>c<128)
        ?Regex.IsMatch(query,@"(?<![A-Za-z0-9])"+Regex.Escape(w.Trim())+@"(?![A-Za-z0-9])",RegexOptions.IgnoreCase)
        :query.Contains(w,StringComparison.OrdinalIgnoreCase));
    static void Add<T>(Dictionary<int,List<T>> dict,int id,T value,int limit=128){if(!dict.TryGetValue(id,out var list))dict[id]=list=new();if(list.Count<limit)list.Add(value);}
    static void Index(){
        if(!indexed){
            indexed=true;
            foreach(var recipe in Main.recipe.Take(Recipe.numRecipes).Where(r=>r!=null&&!r.Disabled)){
                Add(recipes,recipe.createItem.type,recipe);
                foreach(int id in recipe.requiredItem.Select(i=>i.type).Distinct())Add(uses,id,recipe);
                foreach(int group in recipe.acceptedGroups)if(RecipeGroup.recipeGroups.TryGetValue(group,out var g))
                    foreach(int id in g.ValidItems)Add(uses,id,recipe);
            }
            // Recipe Browser uses ReportDroprates to index NPC sources. Keep
            // conditions and container loot as well; never roll real loot.
            void Drops(bool npc,int id,IEnumerable<IItemDropRule> rules){
                var rates=new List<DropRateInfo>();
                foreach(var rule in rules){try{rule.ReportDroprates(rates,new DropRateInfoChainFeed(1f));}catch(Exception){/* An optional rule may not support reporting. */}}
                foreach(var rate in rates)if(rate.itemId>0&&rate.dropRate>0)Add(sources,rate.itemId,new Source(npc,id,rate),48);
            }
            for(int id=-65;id<NPCLoader.NPCCount;id++)Drops(true,id,Main.ItemDropsDB.GetRulesForNPCID(id,false));
            for(int id=1;id<ItemLoader.ItemCount;id++)Drops(false,id,Main.ItemDropsDB.GetRulesForItemID(id));
            // Report global rules once, instead of duplicating every NPC.
            Drops(true,int.MinValue,Main.ItemDropsDB.GetRulesForNPCID(0,true).Except(Main.ItemDropsDB.GetRulesForNPCID(0,false)));
            foreach(var shop in NPCShopDatabase.AllShops)foreach(var entry in shop.ActiveEntries)Add(shops,entry.Item.type,(shop,entry));
        }
        if(culture==Language.ActiveCulture.Name)return;
        culture=Language.ActiveCulture.Name;names.Clear();
        for(int i=1;i<ItemLoader.ItemCount;i++){
            string canonical=i<ItemID.Count?ItemID.Search.GetName(i):ContentSamples.ItemsByType[i].ModItem?.Name;
            names.Add(new(false,i,Norm(Lang.GetItemNameValue(i))));if(canonical!=null)names.Add(new(false,i,Norm(canonical)));
            string english=CompanionWikiGuide.ItemEnglish(i);if(english.Length>0)names.Add(new(false,i,Norm(english)));
            if(ContentSamples.ItemsByType[i].ModItem is {} item)names.Add(new(false,i,Norm(item.FullName)));
        }
        for(int i=1;i<NPCLoader.NPCCount;i++){
            string canonical=i<NPCID.Count?NPCID.Search.GetName(i):ContentSamples.NpcsByNetId.GetValueOrDefault(i)?.ModNPC?.Name;
            names.Add(new(true,i,Norm(Lang.GetNPCNameValue(i))));if(canonical!=null)names.Add(new(true,i,Norm(canonical)));
            string english=CompanionWikiGuide.English(i<NPCID.Count?"NPCName."+canonical:ContentSamples.NpcsByNetId.GetValueOrDefault(i)?.ModNPC?.DisplayName.Key??"","");
            if(english.Length>0)names.Add(new(true,i,Norm(english)));
            if(ContentSamples.NpcsByNetId.GetValueOrDefault(i)?.ModNPC is {} npc)names.Add(new(true,i,Norm(npc.FullName)));
        }
    }
    static List<Entity> Match(string input){
        string query=Norm(input);var found=new List<Entity>();var spans=new List<(int Start,int End)>();
        foreach(var e in names.Where(e=>e.Alias.Length>=2).OrderByDescending(e=>e.Alias.Length)){
            int at=query.IndexOf(e.Alias,StringComparison.Ordinal);if(at<0)continue;
            // Prefer the specific name (Life Crystal) over a contained shorter
            // item (Crystal). Equal names from different mods remain ambiguous.
            if(spans.Any(s=>at>=s.Start&&at+e.Alias.Length<=s.End&&s.End-s.Start>e.Alias.Length))continue;
            if(!found.Any(f=>f.Npc==e.Npc&&f.Id==e.Id)){found.Add(e);spans.Add((at,at+e.Alias.Length));}
            if(found.Count>=6)break;
        }
        foreach(Match m in Regex.Matches(input,@"\[i(?:/[^:]*)?:(\d+)\]"))if(int.TryParse(m.Groups[1].Value,out int id)&&id>0&&id<ItemLoader.ItemCount)
            found.Insert(0,new(false,id,"item link"));
        return found.DistinctBy(e=>(e.Npc,e.Id)).Take(4).ToList();
    }
    internal static KnowledgeAnswer Query(CompanionPlayer state,string query){
        if(CompanionDialogueManual.Requested(query))return CompanionDialogueManual.Query(state,query);
        Index();var p=state.Player;var memory=p.GetModPlayer<CompanionDialoguePerception>();var entities=Resolve(state,query);
        bool ask=Has(query,"多少","还差","还缺","how many","how much","怎么","如何","哪里","哪儿","什么","吗","？","?","告诉","介绍","解释","推荐","建议","缺","比较","配方","合成","制作","掉落","爆率","概率","攻略","召唤","进度","该干","该做","打谁","向导","how","where","what","should","help","recipe","craft","drop","chance","better","compare","progress","next","guide","summon","obtain");
        bool topic=Has(query,"配方","合成","制作","材料","掉落","爆率","概率","装备","武器","饰品","属性","伤害","防御","攻略","召唤","进度","我该做","现在该","接下来","打谁","向导","钓鱼","挖矿","采矿","住房","入住","药水","boss","npc","recipe","craft","material","drop","chance","equip","weapon","damage","defense","progress","next","guide","fishing","housing","summon","obtain","怎么做");
        // Some content names are ordinary words (vanilla even has an item named
        // "Secret"). Personal recall must not become an item query by accident.
        if(Has(query,"称呼","叫我","口令","我的名字","我的偏好","我喜欢","my name","call me","password","nickname","my preference","my favorite")&&
            !Has(query,"配方","合成","掉落","爆率","制作","比较","升级","攻略","进度","recipe","craft","drop","compare","upgrade","progress"))return new(false,"");
        bool pointing=Pointing(query),followup=Followup(query);
        bool recommendation=CompanionWikiGuide.Recommending(query);
        bool inventory=CompanionInventoryKnowledge.Requested(query);
        bool progression=Has(query,"进度","接下来","下一","该做","该干","打谁","progress","next");
        bool guide=inventory||recommendation||(ask&&(topic||entities.Count>0||pointing||followup&&(memory.FocusItem>0||memory.FocusNpc>0)))||entities.Any(e=>e.Alias==Norm(query))||query.Contains("[i:");
        if(!guide)return new(false,"");
        if(entities.Count>0){
            memory.FocusEntities=entities.Select(e=>(e.Npc,e.Id)).ToArray();
            memory.FocusItem=entities[0].Npc?0:entities[0].Id;memory.FocusNpc=entities[0].Npc?entities[0].Id:0;
        }
        var blocks=new List<object>();int used=0;bool truncated=false;
        bool Push(string kind,object value){string data=DialogueClient.Data(value);if(used+data.Length>Budget){truncated=true;return false;}blocks.Add(new{kind,value});used+=data.Length;return true;}
        bool compare=Has(query,"装备","武器","饰品","比较","更好","适合","伤害","equip","weapon","better","compare","damage");
        bool wantRecipe=Has(query,"还差","还缺","still need","配方","合成","制作","材料","缺","怎么做","recipe","craft","material","make","missing");
        bool wantSource=Has(query,"哪里","哪儿","获得","获取","掉落","爆率","概率","来源","购买","买","where","obtain","get","drop","chance","buy","source");
        bool wantUses=Has(query,"什么用","作用","能做","用来","用途","做什么","what does","used for","uses","use it");
        bool overview=!inventory&&!wantRecipe&&!wantSource&&!wantUses&&!compare;
        foreach(var e in entities){
            if(e.Npc){Push("npc",NpcInfo(e.Id));Push("bossGuide",CompanionProgressKnowledge.ForNpc(e.Id,query));continue;}
            int id=e.Id;Push("item",ItemInfo(id,p));
            var candidates=recipes.GetValueOrDefault(id,new()).Where(r=>!r.Disabled).OrderBy(r=>r.requiredItem.Sum(i=>Math.Max(0,i.stack-Count(p,i.type)))).Take(3).ToArray();
            if(wantRecipe||wantSource||overview){
                int shown=0;foreach(var recipe in candidates.Take(wantRecipe?3:1))if(Push("recipe",RecipeInfo(recipe,p)))shown++;
                Push("recipeCoverage",new{item=ItemName(id),shown,registered=recipes.GetValueOrDefault(id,new()).Count(r=>!r.Disabled),inventoryScope="have/missing: owner backpack; companionHave: companion bag and supply slots, requires transfer; banks/chests excluded"});
            }
            if(wantSource||overview){
                if(sources.TryGetValue(id,out var drops))foreach(var source in drops.OrderByDescending(x=>x.Rate.dropRate).Take(4))Push("dropSource",DropInfo(source));
                if(shops.TryGetValue(id,out var sellers))foreach(var seller in sellers.Take(3))Push("shop",new{item=ItemName(id),npc=Lang.GetNPCNameValue(seller.Shop.NpcType),conditions=seller.Entry.Conditions.Select(ConditionInfo).ToArray(),scope="registered shop entry; dynamic shop callbacks and travelling stock not evaluated"});
            }
            if((wantUses||overview)&&uses.TryGetValue(id,out var craftUses))Push("materialUses",craftUses.Where(r=>!r.Disabled).Distinct().Take(6).Select(r=>ItemName(r.createItem.type)).ToArray());
            if(compare&&p.HeldItem.type!=id&&!p.HeldItem.IsAir)Push("currentlyHeld",ItemInfo(p.HeldItem.type,p));
        }
        if(compare)Push("ownerEquipment",p.armor.Take(10).Where(i=>!i.IsAir).Select(i=>ItemInfo(i.type,p)).Take(7).ToArray());
        if(compare&&entities.Count==0&&!p.HeldItem.IsAir)Push("currentlyHeld",ItemInfo(p.HeldItem.type,p));
        if(!inventory&&(entities.Count==0||Has(query,"进度","接下来","下一","该做","该干","打谁","progress","next","guide","boss")))Push("progress",CompanionProgressKnowledge.Current(p));
        if(!inventory&&!progression&&(entities.Count==0||Has(query,"攻略","钓鱼","入住","住房","guide","fishing","housing","how")))Push("vanillaGuide",CompanionProgressKnowledge.NativeAdvice(p,query));
        if(entities.Count==0&&ask&&!recommendation&&!inventory&&!progression)Push("resolution",new{matched=false,held=p.HeldItem.IsAir?null:p.HeldItem.Name,note="No named item/NPC resolved. Ask for an exact in-game name or linked item if needed. Do not substitute a similarly named item."});
        return new(true,DialogueClient.Data(new{source="running tModLoader registries and native Guide text",inventory=inventory?CompanionInventoryKnowledge.Read(state):null,partial=truncated,ambiguousName=entities.GroupBy(e=>e.Alias).Any(g=>g.Select(e=>(e.Npc,e.Id)).Distinct().Count()>1),
            limits="Selected facts, not an exhaustive wiki. No recipe/drop result does not prove unobtainable. Registered rates are conditional; unknown conditions remain unknown. Never invent exact mod mechanics. Current world progress is not shared adventure memory.",blocks}),recommendation);
    }
    static string ItemName(int id)=>Clean(Lang.GetItemNameValue(id),80);
    static bool Pointing(string query)=>Has(query,"这个","这把","这件","手里","手上","拿着","this item","holding","held item");
    static bool Followup(string query)=>Has(query,"它","那个","那把","那件","这两个","这几件","哪个更","另一个","还差","还缺","that item","it","its","that boss","both","which one","the other","still need");
    internal static object Referent(CompanionPlayer state,string query)=>Pointing(query)||Followup(query)?
        Resolve(state,query).Select(e=>new{kind=e.Npc?"NPC":"item",id=e.Id,name=e.Npc?Lang.GetNPCNameValue(e.Id):Lang.GetItemNameValue(e.Id)}).ToArray():null;
    static List<Entity> Resolve(CompanionPlayer state,string query){
        Index();var entities=Match(query);var p=state.Player;var memory=p.GetModPlayer<CompanionDialoguePerception>();
        if(entities.Count==0&&Pointing(query)&&!p.HeldItem.IsAir)entities.Add(new(false,p.HeldItem.type,"held item"));
        if(entities.Count==0&&Followup(query)){
            entities.AddRange(memory.FocusEntities.Select(e=>new Entity(e.Npc,e.Id,"previous topic")));
            if(entities.Count>0)return entities;
            if(memory.FocusItem>0)entities.Add(new(false,memory.FocusItem,"previous topic"));
            else if(memory.FocusNpc>0)entities.Add(new(true,memory.FocusNpc,"previous topic"));
        }
        return entities;
    }
    internal static IEnumerable<WikiPage> WikiPagesFor(CompanionPlayer state,string query)=>Pages(Resolve(state,query),Has(query,"永恒模式","eternity mode"));
    internal static IEnumerable<WikiPage> WikiPages(string query){Index();return Pages(Match(query));}
    static IEnumerable<WikiPage> Pages(IEnumerable<Entity> entities,bool eternity=false){
        foreach(var e in entities.Take(2)){
            string mod=e.Npc?ContentSamples.NpcsByNetId.GetValueOrDefault(e.Id)?.ModNPC?.Mod.Name:ContentSamples.ItemsByType[e.Id].ModItem?.Mod.Name;
            if(WikiSites.ForMod(mod) is not {} site)continue;
            string title=e.Npc?CompanionWikiGuide.English(mod==null?"NPCName."+NPCID.Search.GetName(e.Id):ContentSamples.NpcsByNetId[e.Id].ModNPC.DisplayName.Key,""):CompanionWikiGuide.ItemEnglish(e.Id);
            if(title.Length>0){
                // Explicit mode questions use Fargo's separate vanilla boss pages.
                // Merely installing Fargo must not change ordinary boss answers.
                if(eternity&&e.Npc&&site==WikiSite.Terraria&&ContentSamples.NpcsByNetId[e.Id].boss){site=WikiSite.Fargo;title+=" (Eternity Mode)";}
                if(e.Npc&&site==WikiSite.Fargo&&ContentSamples.NpcsByNetId[e.Id].boss&&
                    ContentSamples.NpcsByNetId.Values.Any(n=>n.townNPC&&WikiSites.ForMod(n.ModNPC?.Mod.Name)==site&&
                        CompanionWikiGuide.English(n.ModNPC.DisplayName.Key,"")==title))title+=" (boss)";
                yield return new(site,title);
            }
        }
    }
    internal static object EquipmentFacts(int id,Player p,IEnumerable<Item> equipment){
        Index();return new{item=ItemData(id,p,true),equipped=equipment.Any(i=>!i.IsAir&&i.type==id),
            recipe=recipes.GetValueOrDefault(id,new()).Where(r=>!r.Disabled).OrderBy(r=>r.requiredItem.Sum(i=>Math.Max(0,i.stack-Count(p,i.type))+
                (!Main.drunkWorld&&!Main.zenithWorld&&Count(p,i.type)<i.stack&&i.type==(WorldGen.crimson?ItemID.DemoniteBar:ItemID.CrimtaneBar)?1000:0))).Take(1).Select(r=>RecipeData(r,p,true)).ToArray(),
            drops=sources.GetValueOrDefault(id,new()).OrderByDescending(d=>d.Rate.dropRate).Take(2).Select(DropInfo).ToArray(),
            shops=shops.GetValueOrDefault(id,new()).Take(1).Select(s=>new{npc=Lang.GetNPCNameValue(s.Shop.NpcType),conditions=s.Entry.Conditions.Select(ConditionInfo).ToArray()}).ToArray()};
    }
    internal static bool Superseded(int id,IEnumerable<Item> equipment){
        Index();var worn=equipment.Where(i=>!i.IsAir).Select(i=>i.type).ToHashSet();if(worn.Contains(id))return false;
        var seen=new HashSet<int>{id};var frontier=new[]{id};
        for(int depth=0;depth<3;depth++){
            var next=frontier.SelectMany(i=>uses.GetValueOrDefault(i,new())).Where(r=>!r.Disabled)
                .Select(r=>r.createItem.type).Where(i=>seen.Add(i)).ToArray();
            if(next.Any(worn.Contains))return true;frontier=next;
        }
        return false;
    }
    internal static int EquipmentPriority(int id,Player p){
        Index();if(Count(p,id)>0)return 30;
        if(CompanionInventoryKnowledge.Count(p,id)>0)return 25;
        if(recipes.GetValueOrDefault(id,new()).Any(r=>!r.Disabled&&r.requiredItem.All(i=>Count(p,i.type)>=i.stack)&&r.Conditions.All(c=>{try{return c.IsMet();}catch{return false;}})))return 20;
        // Prefer ordinary routes for this world's evil. This is a ranking hint,
        // not a claim that importing items/creating another biome is impossible.
        if(!Main.drunkWorld&&!Main.zenithWorld&&sources.TryGetValue(id,out var drops)&&drops.Count>0&&
            !recipes.ContainsKey(id)&&!shops.ContainsKey(id)&&drops.All(d=>!d.Npc&&(WorldGen.crimson?
                d.Id is ItemID.CorruptFishingCrate or ItemID.CorruptFishingCrateHard:
                d.Id is ItemID.CrimsonFishingCrate or ItemID.CrimsonFishingCrateHard)))return -100;
        return 0;
    }
    static int Count(Player p,int id)=>p.inventory.Take(58).Where(i=>i.type==id&&!i.IsAir).Sum(i=>i.stack);
    internal static object ItemInfo(int id,Player p)=>ItemData(id,p,false);
    static object ItemData(int id,Player p,bool equipment){
        var i=ContentSamples.ItemsByType[id];var tooltip=Lang.GetTooltip(id);var lines=new List<string>();
        for(int j=0;j<Math.Min(tooltip.Lines,5);j++)lines.Add(Clean(tooltip.GetLine(j),100));
        if(equipment)return new{id,name=ItemName(id),mod=i.ModItem?.Mod.Name??"Terraria",description=lines,inBackpack=Count(p,id),inCompanionBag=CompanionInventoryKnowledge.Count(p,id),
            baseStats=new{damage=i.damage,damageClass=i.DamageType.DisplayName.Value,defense=i.defense,useTime=i.useTime,mana=i.mana,bonusCrit=i.crit,accessory=i.accessory},
            slot=i.headSlot>=0?"head":i.bodySlot>=0?"body":i.legSlot>=0?"legs":i.accessory?"accessory":"weapon"};
        return new{id,name=ItemName(id),mod=i.ModItem?.Mod.Name??"Terraria",description=lines,baseStats=new{damage=i.damage,damageClass=i.DamageType.DisplayName.Value,defense=i.defense,useTime=i.useTime,mana=i.mana,bonusCrit=i.crit,knockback=i.knockBack,pick=i.pick,axePower=i.axe*5,hammer=i.hammer,accessory=i.accessory,healLife=i.healLife,healMana=i.healMana,bait=i.bait,fishingPower=i.fishingPole},inBackpack=Count(p,id),inCompanionBag=CompanionInventoryKnowledge.Count(p,id),statsScope="base item stats; prefixes, projectiles and special effects can change actual performance"};
    }
    internal static object RecipeInfo(Recipe recipe,Player p)=>RecipeData(recipe,p,false);
    static object RecipeData(Recipe recipe,Player p,bool compact){
        var ingredients=recipe.requiredItem.Select(item=>{
            var groups=recipe.acceptedGroups.Where(id=>RecipeGroup.recipeGroups.TryGetValue(id,out var g)&&g.ContainsItem(item.type)).Select(id=>RecipeGroup.recipeGroups[id]).ToArray();
            bool Accept(int type)=>type==item.type||recipe.AcceptedByItemGroups(type,item.type);
            int have=p.inventory.Take(58).Where(i=>!i.IsAir&&Accept(i.type)).Sum(i=>i.stack);
            int companionHave=CompanionSupplySlots.Carried(p.GetModPlayer<CompanionPlayer>()).Where(i=>!i.IsAir&&Accept(i.type)).Sum(i=>i.stack);
            return new{companionHave,missingAfterTransfer=Math.Max(0,item.stack-have-companionHave),item=groups.Length>0?string.Join(" / ",groups.Select(g=>Clean(g.GetText(),80))):ItemName(item.type),required=item.stack,have,missing=Math.Max(0,item.stack-have),alternatives=groups.Select(g=>new{group=Clean(g.GetText(),80),examples=g.ValidItems.OrderBy(i=>i).Take(5).Select(ItemName).ToArray()}).ToArray(),
                ownedAlternatives=p.inventory.Take(58).Where(i=>!i.IsAir&&Accept(i.type)).GroupBy(i=>i.type).Select(g=>new{item=ItemName(g.Key),count=g.Sum(i=>i.stack)}).ToArray()};
        }).ToArray();
        return new{result=ItemName(recipe.createItem.type),amount=recipe.createItem.stack,ingredients,backpackMaterialsSufficient=ingredients.All(i=>i.missing==0),
            stations=recipe.requiredTile.Select(t=>Clean(Lang.GetMapObjectName(Terraria.Map.MapHelper.TileToLookup(t,Recipe.GetRequiredTileStyle(t))),80)).ToArray(),conditions=recipe.Conditions.Select(ConditionInfo).ToArray(),
            note=compact?null:"Have/missing already count all interchangeable alternatives together; do not add ownedAlternatives again. Use their actual names for owned items. Have/missing describe the owner backpack. CompanionHave is separate and requires transfer; missingAfterTransfer includes it. Counts are not a craftability guarantee; shared alternative stacks and custom availability/consumption hooks may affect crafting."};
    }
    static object ConditionInfo(Condition c){bool? met;try{met=c.IsMet();}catch(Exception){met=null;}return new{description=Clean(c.Description.Value,120),currentlyMet=met};}
    static object DropInfo(Source s)=>new{source=s.Id==int.MinValue?"global NPC drop rule":s.Npc?Lang.GetNPCNameValue(s.Id):ItemName(s.Id),sourceKind=s.Npc?"npc":"container",item=ItemName(s.Rate.itemId),min=s.Rate.stackMin,max=s.Rate.stackMax,reportedConditionalChance=s.Rate.dropRate,reportedConditionalPercent=((double)s.Rate.dropRate*100).ToString("G7",System.Globalization.CultureInfo.InvariantCulture)+"%",
        conditions=s.Rate.conditions?.Select(c=>{try{return Clean(c.GetConditionDescription()??("Unspecified condition: "+c.GetType().Name),120);}catch(Exception){return "Unknown condition";}}).ToArray()??Array.Empty<string>()};
    static object NpcInfo(int id){
        var npc=ContentSamples.NpcsByNetId.GetValueOrDefault(id);var drops=new List<DropRateInfo>();
        foreach(var rule in Main.ItemDropsDB.GetRulesForNPCID(id,false)){try{rule.ReportDroprates(drops,new DropRateInfoChainFeed(1));}catch(Exception){}}
        return new{name=Lang.GetNPCNameValue(id),mod=npc?.ModNPC?.Mod.Name??"Terraria",baseHealth=npc?.lifeMax,baseDamage=npc?.damage,baseDefense=npc?.defense,
            scope="content defaults; difficulty and live encounter can change stats",drops=drops.OrderByDescending(d=>d.dropRate).Take(5).Select(d=>DropInfo(new(true,id,d))).ToArray()};
    }
}
