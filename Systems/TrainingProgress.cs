using System;
using System.Linq;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace PalicoCompanion.Systems;

// A view over registered recipes, not a second set of unlock/crafting rules.
internal static class TrainingProgress {
    static readonly Dictionary<int,Recipe[]> recipesById=new();
    internal static void Clear()=>recipesById.Clear();
    internal static Recipe[] Recipes(int id){
        if(!recipesById.TryGetValue(id,out var recipes)){
            int type=TrainingCatalog.Type(id);
            recipesById[id]=recipes=Main.recipe.Where(r=>r!=null&&r.createItem.type==type).ToArray();
        }
        return recipes;
    }
    internal static int Owned(Player p,Recipe recipe,Item ingredient){
        var group=recipe.acceptedGroups.Select(g=>RecipeGroup.recipeGroups[g]).FirstOrDefault(g=>g.ValidItems.Contains(ingredient.type));
        return p.inventory.Take(58).Where(i=>!i.IsAir&&(group==null?i.type==ingredient.type:group.ValidItems.Contains(i.type))).Sum(i=>i.stack);
    }
    internal static bool Materials(Player p,Recipe recipe)=>recipe.requiredItem.Where(i=>!i.IsAir).All(i=>Owned(p,recipe,i)>=i.stack);
    internal static bool Available(Recipe recipe)=>Enumerable.Range(0,Main.numAvailableRecipes).Any(i=>ReferenceEquals(Main.recipe[Main.availableRecipe[i]],recipe));
    internal static bool Complete(CompanionPlayer s,int id)=>id switch {
        TrainingCatalog.Voucher=>s.Lead.Partner!=null,
        TrainingCatalog.Backpack or TrainingCatalog.ReinforcedBackpack=>s.Bag.Length>=TrainingCatalog.BackpackSize(id),
        13=>s.Training.Expanded,
        _=>TrainingTiers.UpgradeTier(id)>0&&s.Training.Tier>=TrainingTiers.UpgradeTier(id)
    };
    internal static bool Has(CompanionPlayer s,int id){
        int type=TrainingCatalog.Type(id);
        return s.Player.inventory.Concat(s.Bag).Concat(s.Training.Slots)
            .Concat(s.Loadouts.Sets.SelectMany(set=>set)).Concat(s.DeliveryRemainder).Any(item=>item?.type==type);
    }
    internal static string Status(CompanionPlayer s,int id,Recipe selected=null){
        if(Complete(s,id))return CompanionText.Get("TrainingProgress.Used");
        if(TrainingTiers.UpgradeTier(id)>s.Training.Tier+1)return CompanionText.Get("TrainingProgress.NeedsTier",TrainingCatalog.TierName(TrainingTiers.UpgradeTier(id)-1));
        if(TrainingCatalog.BackpackSize(id)>s.Bag.Length+12)return CompanionText.Get("TrainingProgress.NeedsBackpack");
        if((TrainingTiers.Upgrade(id)||id==TrainingCatalog.Voucher)&&Has(s,id))return CompanionText.Get("TrainingProgress.ReadyToUse");
        var recipes=selected==null?Recipes(id):new[]{selected};
        if(recipes.Any(Available))return CompanionText.Get("TrainingProgress.Craftable");
        if(recipes.Any(r=>Materials(s.Player,r)))return CompanionText.Get("TrainingProgress.NeedsStation");
        return CompanionText.Get("TrainingProgress.MissingMaterials");
    }
    internal static string Next(CompanionPlayer s)=>s.Training.Tier>=TrainingTiers.Last?CompanionText.Get("TrainingProgress.MaxTier"):CompanionText.Get("TrainingProgress.NextTier",TrainingCatalog.Entries[TrainingTiers.At(s.Training.Tier+1).Upgrade].Name);
    internal static IEnumerable<int> Suggestions(CompanionPlayer s){
        if(!s.Player.GetModPlayer<TrainingGuide>().KnowsBench&&!Has(s,19)&&!s.Player.adjTile[ModContent.TileType<CatWorkbenchTile>()])yield return 19;
        var candidates=Enumerable.Range(0,TrainingCatalog.Entries.Length).Where(id=>id!=19).Where(TrainingCatalog.Current).Where(id=>!Complete(s,id)&&(!Has(s,id)||TrainingTiers.Upgrade(id))&&TrainingTiers.UpgradeTier(id)<=s.Training.Tier+1);
        double Prepared(int id)=>Recipes(id).Select(r=>r.requiredItem.Where(i=>!i.IsAir).Average(i=>Math.Min(1,Owned(s.Player,r,i)/(double)i.stack))).DefaultIfEmpty(0).Max();
        int[] order=[1,9,10,0,7,20,3,2,6,4,5,8,TrainingCatalog.Backpack,TrainingCatalog.ReinforcedBackpack,TrainingCatalog.Voucher,13,21,14,15,22];
        foreach(int id in candidates.OrderByDescending(id=>TrainingTiers.Upgrade(id)&&Has(s,id))
            .ThenByDescending(id=>Recipes(id).Any(Available)).ThenByDescending(id=>Recipes(id).Any(r=>Materials(s.Player,r)))
            .ThenByDescending(id=>TrainingTiers.Upgrade(id)&&Recipes(id).Any(r=>Available(r)||Materials(s.Player,r)))
            .ThenByDescending(Prepared).ThenBy(id=>Array.IndexOf(order,id)))yield return id;
    }
}

public sealed class TrainingProgressCache:ModSystem {public override void PostAddRecipes()=>TrainingProgress.Clear();public override void Unload()=>TrainingProgress.Clear();}
