using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public abstract class HunterVanity : ModItem
{
    public override string Texture => "PalicoCompanion/Assets/Hunter/" + Name.Substring("Hunter".Length);

    public override void SetDefaults()
    {
        Item.vanity = true;
        Item.width = 24;
        Item.height = 24;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(gold: 1);
    }
}

[AutoloadEquip(EquipType.Head)]
public sealed class HunterMask : HunterVanity
{
    public override void SetStaticDefaults() => ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
}

[AutoloadEquip(EquipType.Body)]
public sealed class HunterGarb : HunterVanity
{
    public override void SetStaticDefaults()
    {
        ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
        ArmorIDs.Body.Sets.HidesArms[Item.bodySlot] = true;
    }
}

[AutoloadEquip(EquipType.Legs)]
public sealed class HunterBoots : HunterVanity
{
    public override void SetStaticDefaults() => ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
}

public sealed class CompanionVanityShop : GlobalNPC
{
    public override void ModifyShop(NPCShop shop)
    {
        if (shop.NpcType == NPCID.BestiaryGirl) shop.Add<PalamuteSaddle>(Condition.DownedEowOrBoc);
        if (shop.NpcType == NPCID.Clothier)
            shop.Add<HunterMask>().Add<HunterGarb>().Add<HunterBoots>();
    }
}
