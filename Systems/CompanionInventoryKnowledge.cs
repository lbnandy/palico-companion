using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Project the live synchronized inventory; never cache counts or inspect storage.
internal static class CompanionInventoryKnowledge {
    internal static object Held(CompanionPlayer state){
        var p=state.Player;var held=p.HeldItem;
        return new{
            item=held.IsAir?null:CompanionGameKnowledge.ItemInfo(held.type,p),
            ammunition=held.useAmmo>0?Items(p.inventory.Take(58).Where(i=>!i.IsAir&&i.ammo==held.useAmmo&&ItemLoader.CanChooseAmmo(held,i,p)).ToArray()):null,
            scope="Current selected item in the owner's hand and compatible ammunition in their backpack. This/this item refers here unless the player specifies another object. Does not include banks, bags or mod-provided virtual ammo."
        };
    }
    internal static bool Requested(string query)=>CompanionGameKnowledge.Has(query,
        "背包","包里","包中","带了什么","带着什么","有什么材料","弹药","药品","补给","inventory","backpack","carrying","ammo","ammunition","potions","supplies");
    internal static int Count(Player owner,int type)=>CompanionSupplySlots.Carried(owner.GetModPlayer<CompanionPlayer>()).Where(i=>!i.IsAir&&i.type==type).Sum(i=>i.stack);
    internal static object Read(CompanionPlayer state)=>new{
        owner=Items(state.Player.inventory.Take(58).ToArray()),companion=Items(state.Bag),
        companionSupplies=new{ammo=Items(state.SupplySlots.Take(CompanionSupplySlots.AmmoCount).ToArray()),healing=Items(new[]{state.SupplySlots[CompanionSupplySlots.Healing]}),mana=Items(new[]{state.SupplySlots[CompanionSupplySlots.Mana]})},
        scope="Live owner backpack, this owner's companion bag, and the companion's dedicated supply slots, separately. Supply slots are additional to bag capacity: four ammo slots, one healing slot, one mana slot. Empty items means empty. Equipment, banks, chests and other players excluded. Companion materials must be taken out before player crafting; no item transfer has happened."
    };
    static object Items(Item[] items)=>new{
        slots=items.Length,occupied=items.Count(i=>!i.IsAir),
        items=items.Where(i=>!i.IsAir).GroupBy(i=>(i.type,i.prefix)).Select(g=>new{
            id=g.Key.type,name=CompanionGameKnowledge.Clean(g.First().AffixName(),80),count=g.Sum(i=>i.stack)
        }).ToArray()
    };
}
