using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Localization;
using Terraria.ObjectData;

namespace PalicoCompanion.Systems;

internal record TrainingDefinition(string Key,int Icon,params int[] Materials) {
    internal int Rarity { get; init; } = ItemRarityID.Blue;
    internal bool RegisteredSeparately { get; init; }
    internal string Name=>RegisteredSeparately ? Language.GetTextValue($"Mods.PalicoCompanion.Items.{Key}.DisplayName")
        : Language.GetTextValue("Mods.PalicoCompanion.TrainingNames."+Key);
}
internal static class TrainingCatalog {
    internal const int Barrel=20, TimerCount=21, Backpack=23, ReinforcedBackpack=24, Voucher=25;
    internal static int BackpackSize(int kind)=>kind switch {Backpack=>36,ReinforcedBackpack=>48,_=>0};
    internal static bool Support(int kind)=>kind is >=0 and <8 or Barrel;
    internal static bool WorkGear(int kind)=>kind is >=8 and <=10;
    internal static bool Equipment(int kind)=>Support(kind)||WorkGear(kind);
    internal static readonly TrainingDefinition[] Entries = [
        new("HoneyCage",ItemID.HoneyComb,ItemID.BottledHoney,3,ItemID.JungleSpores,6,ItemID.Silk,4) { Rarity=ItemRarityID.Green },
        new("GuardShield",ItemID.PaladinsShield,-1,8,ItemID.Wood,20,ItemID.Chain,2),
        new("CleansingPot",ItemID.BottledWater,ItemID.ClayBlock,15,ItemID.Daybloom,3,ItemID.BottledWater,3,ItemID.PurificationPowder,10),
        new("CheerBell",ItemID.Bell,-2,4,ItemID.FallenStar,3,ItemID.Silk,4),
        new("BattleDrum",ItemID.DrumSet,ItemID.DemoniteBar,4,ItemID.ShadowScale,3,ItemID.Wood,20) { Rarity=ItemRarityID.Green },
        new("PiercingBoomerang",ItemID.BoneGlove,ItemID.Bone,20,-2,6) { Rarity=ItemRarityID.Orange },
        new("UpdraftBag",ItemID.CloudinaBottle,ItemID.Feather,5,ItemID.Cloud,20,ItemID.Silk,5) { Rarity=ItemRarityID.Green },
        new("BombPot",ItemID.Grenade,ItemID.Grenade,10,-1,6,ItemID.Gel,20),
        new("PlunderKnife",ItemID.ThrowingKnife,ItemID.Bone,20,-3,4,ItemID.Silk,4) { Rarity=ItemRarityID.Orange },
        new("MiningKit",ItemID.MiningHelmet,-1,8,ItemID.Rope,50,ItemID.Torch,20),
        new("GardenKit",ItemID.StaffofRegrowth,ItemID.Wood,20,ItemID.Silk,6,ItemID.Daybloom,3),
        null, // Retired catalog position; not registered as content.
        null, // Retired catalog position; not registered as content.
        new("ExpandedBelt",ItemID.Toolbelt,ItemID.Silk,8,-1,5,ItemID.ShadowScale,6) { Rarity=ItemRarityID.Green },
        new("ImprovedTools",ItemID.Toolbox,ItemID.HallowedBar,6,ItemID.SoulofLight,3,ItemID.SoulofNight,3) { Rarity=ItemRarityID.Pink },
        new("MasterTools",ItemID.TinkerersWorkshop,ItemID.ChlorophyteBar,4,ItemID.Ectoplasm,3,ItemID.Cog,10) { Rarity=ItemRarityID.Yellow },
        null, // Retired catalog position; not registered as content.
        null, // Retired catalog position; not registered as content.
        null, // Retired catalog position; not registered as content.
        new("CatWorkbench",ItemID.WorkBench,ItemID.Wood,20,-1,3) { Rarity=ItemRarityID.White },
        new("GigaBarrelBomb",ItemID.Barrel,ItemID.Dynamite,3,ItemID.Wood,30,-1,8) { Rarity=ItemRarityID.Green },
        new("ReinforcedTools",ItemID.CobaltBar,-4,6,ItemID.SoulofLight,2,ItemID.SoulofNight,2) { Rarity=ItemRarityID.LightRed },
        new("CelestialTools",ItemID.LunarBar,ItemID.LunarBar,4,ItemID.FragmentSolar,2,ItemID.FragmentVortex,2,ItemID.FragmentNebula,2,ItemID.FragmentStardust,2) { Rarity=ItemRarityID.Red },
        new("ExpandedBackpack",ItemID.Toolbelt,ItemID.Silk,8,-1,5,ItemID.Wood,20),
        new("ReinforcedBackpack",ItemID.Toolbox,ItemID.Silk,12,-4,6,ItemID.SoulofLight,2,ItemID.SoulofNight,2) { Rarity=ItemRarityID.LightRed },
        new(nameof(PalicoRecruitmentVoucher),ItemID.LicenseCat) { RegisteredSeparately=true }
    ];
    internal static bool Current(int id)=>id>=0&&id<Entries.Length&&Entries[id]!=null;
    internal static int Type(int id)=>ModContent.GetInstance<PalicoCompanion>().Find<ModItem>(Entries[id].Key).Type;
    internal static string TierName(int tier)=>CompanionText.Get("Catalog."+TrainingTiers.At(tier).Key);
    internal static int Id(Item item)=>item?.ModItem is TrainingItem t?t.Kind:-1;
    internal static string Group(int n)=>n switch {-1=>"IronBar",-2=>"PalicoCompanion:Silver",-3=>"PalicoCompanion:Gold",-4=>"PalicoCompanion:Cobalt",_=>""};
    internal static bool Matches(int key,Item i)=>key switch {-1=>i.type is ItemID.IronBar or ItemID.LeadBar,-2=>i.type is ItemID.SilverBar or ItemID.TungstenBar,-3=>i.type is ItemID.GoldBar or ItemID.PlatinumBar,-4=>i.type is ItemID.CobaltBar or ItemID.PalladiumBar,_=>i.type==key};
}

public sealed class TrainingContent:ModSystem {
    public override void Load(){
        for(int i=0;i<TrainingCatalog.Entries.Length;i++)
            if(TrainingCatalog.Entries[i] is { RegisteredSeparately:false })Mod.AddContent(new TrainingItem(i));
    }
    public override void AddRecipeGroups(){RecipeGroup.RegisterGroup("PalicoCompanion:Cobalt",new RecipeGroup(()=>CompanionText.Get("Catalog.CobaltBars"),ItemID.CobaltBar,ItemID.PalladiumBar));RecipeGroup.RegisterGroup("PalicoCompanion:Silver",new RecipeGroup(()=>CompanionText.Get("Catalog.SilverBars"),ItemID.SilverBar,ItemID.TungstenBar));RecipeGroup.RegisterGroup("PalicoCompanion:Gold",new RecipeGroup(()=>CompanionText.Get("Catalog.GoldBars"),ItemID.GoldBar,ItemID.PlatinumBar));}
}

[Autoload(false)]
public sealed class TrainingItem:ModItem {
    protected override bool CloneNewInstances=>true;
    public readonly int Kind;
    // Legacy save fields: only used to refund an already purchased component.
    public bool Installed,Alternate;
    public TrainingItem(int kind){Kind=kind;}
    public override string Name=>TrainingCatalog.Entries[Kind].Key;
    public override string Texture=>Kind < 11 || Kind is >=13 and <=15 or 19 or 21 or 22 || TrainingCatalog.BackpackSize(Kind)>0 ? "PalicoCompanion/Assets/Training/"+Name : "Terraria/Images/Item_"+TrainingCatalog.Entries[Kind].Icon;
    public override LocalizedText DisplayName=>Language.GetOrRegister("Mods.PalicoCompanion.TrainingNames."+Name);
    public override bool PreDrawInInventory(SpriteBatch spriteBatch,Vector2 position,Rectangle frame,Color drawColor,Color itemColor,Vector2 origin,float scale){
        if(Kind!=TrainingCatalog.Barrel||CompanionBarrelVisual.Icon is not {} icon)return true;
        spriteBatch.Draw(icon,position,null,drawColor,0,icon.Size()/2,scale*Math.Max(frame.Width,frame.Height)/Math.Max(icon.Width,icon.Height),SpriteEffects.None,0);return false;
    }
    public override bool PreDrawInWorld(SpriteBatch spriteBatch,Color lightColor,Color alphaColor,ref float rotation,ref float scale,int whoAmI){
        if(Kind!=TrainingCatalog.Barrel||CompanionBarrelVisual.Icon is not {} icon)return true;
        spriteBatch.Draw(icon,Item.Bottom-Main.screenPosition,null,Item.GetAlpha(lightColor),rotation,new Vector2(icon.Width/2f,icon.Height),scale,SpriteEffects.None,0);return false;
    }
    public override void SetStaticDefaults(){
        // Keep the workbench lava-safe as it was before its name color became white.
        if(Kind==19)ItemID.Sets.IsLavaImmuneRegardlessOfRarity[Type]=true;
    }
    public override void SetDefaults(){Item.width=24;Item.height=24;Item.maxStack=TrainingCatalog.Equipment(Kind)?1:9999;Item.rare=TrainingCatalog.Entries[Kind].Rarity;Item.value=Item.buyPrice(silver:10);if(TrainingTiers.Upgrade(Kind)){Item.useStyle=ItemUseStyleID.HoldUp;Item.useTime=Item.useAnimation=30;Item.UseSound=SoundID.Item4;Item.consumable=true;}if(Kind==19){Item.DefaultToPlaceableTile(ModContent.TileType<CatWorkbenchTile>());Item.maxStack=9999;}}
    public override void ModifyTooltips(List<TooltipLine> lines){
        int tier=Main.gameMenu?0:Main.LocalPlayer.Palico().Training.Tier;
        if(TrainingCatalog.Equipment(Kind))lines.Add(new(Mod,"Kind",CompanionText.Get(TrainingCatalog.Support(Kind)?"Catalog.SupportGear":"Catalog.WorkGear")+(Main.gameMenu?"":" · "+TrainingCatalog.TierName(tier))));
        foreach(var line in TooltipLines(TrainingGuideCopy.Tooltip(Kind,tier,Main.gameMenu)))lines.Add(new(Mod,"Effect",line));
        if(TrainingCatalog.Equipment(Kind)&&!Main.gameMenu){var state=Main.LocalPlayer.Palico();for(int i=0;i<4;i++)if(IdAt(state,i)==Kind){lines.Add(new(Mod,"SkillStatus",TrainingStatus.Describe(state,i)));break;}}
        if(Installed)lines.Add(new(Mod,"Legacy",CompanionText.Get("Catalog.Legacy")));
    }
    internal static IEnumerable<string> TooltipLines(string text){
        foreach(string sentence in text.Split(new[]{'。','\n'},StringSplitOptions.RemoveEmptyEntries)){
            foreach(var row in CompanionCopy.Wrap(sentence,Math.Clamp(Main.screenWidth-100,300,640)))if(!string.IsNullOrWhiteSpace(row))yield return row;
        }
    }
    static int IdAt(CompanionPlayer s,int slot)=>TrainingCatalog.Id(s.Training.Slots[slot]);
    public override bool CanUseItem(Player player)=>!TrainingTiers.Upgrade(Kind) || player.Palico().Training.CanUpgrade(Kind,player.Palico())&&!CompanionNetwork.Pending&&(!CompanionNetwork.Client||player.Palico().NetReady);
    public override bool ConsumeItem(Player player)=>!TrainingTiers.Upgrade(Kind);
    public override bool? UseItem(Player player){
        if(!TrainingTiers.Upgrade(Kind))return null;
        if(player.whoAmI!=Main.myPlayer)return false;
        var s=player.Palico();if(!CanUseItem(player))return false;
        if(CompanionNetwork.Client)CompanionNetwork.UseTrainingItem(s,Item);
        else if(s.Training.Apply(Item,s))UpgradeFeedback(s,Kind);
        return true;
    }
    internal static void UpgradeFeedback(CompanionPlayer s,int kind){
        string text=TrainingCatalog.BackpackSize(kind)>0?CompanionText.Get("Catalog.BackpackExpanded",s.Bag.Length):kind==13?CompanionText.Get("Catalog.SupportSlotAdded"):CompanionText.Get("Catalog.ToolsUpgraded",TrainingCatalog.TierName(s.Training.Tier));
        CombatText.NewText(s.Player.Hitbox,Color.LightGreen,text,true);
        s.Report(text);
    }
    public override void SaveData(TagCompound tag){tag["installed"]=Installed;tag["alternate"]=Alternate;}
    public override void LoadData(TagCompound tag){Installed=tag.GetBool("installed");Alternate=Installed&&tag.GetBool("alternate");}
    public override void NetSend(BinaryWriter w){w.Write(Installed);w.Write(Alternate);}
    public override void NetReceive(BinaryReader r){Installed=r.ReadBoolean();bool alternate=r.ReadBoolean();Alternate=Installed&&alternate;}
    public override void AddRecipes(){
        Register(TrainingCatalog.Entries[Kind].Materials);
        if(Kind==4)Register([ItemID.CrimtaneBar,4,ItemID.TissueSample,3,ItemID.Wood,20]);
        if(Kind==13){Register([ItemID.Silk,8,-1,5,ItemID.TissueSample,6]);Register([ItemID.Silk,8,-1,5,ItemID.Bone,25]);}
    }
    void Register(int[] costs){var r=CreateRecipe();for(int i=0;i<costs.Length;i+=2){if(costs[i]<0)r.AddRecipeGroup(TrainingCatalog.Group(costs[i]),costs[i+1]);else r.AddIngredient(costs[i],costs[i+1]);}r.AddTile(Kind==19?TileID.WorkBenches:ModContent.TileType<CatWorkbenchTile>());r.Register();}
}

public sealed class CatWorkbenchTile:ModTile {
    public override string Texture=>"PalicoCompanion/Assets/Training/CatWorkbenchTile";
    public override void SetStaticDefaults(){
        Main.tileTable[Type]=true;Main.tileSolidTop[Type]=true;Main.tileNoAttach[Type]=true;Main.tileFrameImportant[Type]=true;Main.tileLavaDeath[Type]=true;
        TileID.Sets.DisableSmartCursor[Type]=true;TileID.Sets.IgnoredByNpcStepUp[Type]=true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x1);TileObjectData.newTile.CoordinateHeights=[18];TileObjectData.addTile(Type);
        AddToArray(ref TileID.Sets.RoomNeeds.CountsAsTable);AdjTiles=[TileID.WorkBenches];DustType=DustID.WoodFurniture;
        AddMapEntry(new Color(100,115,175),Language.GetOrRegister("Mods.PalicoCompanion.CatWorkbenchName"));
        RegisterItemDrop(TrainingCatalog.Type(19));
    }
    public override bool RightClick(int i,int j){Main.LocalPlayer.GetModPlayer<TrainingGuide>().UsedBench();TrainingPanel.OpenGuide();return true;}
    public override void MouseOver(int i,int j){Main.LocalPlayer.noThrow=2;Main.LocalPlayer.cursorItemIconEnabled=true;Main.LocalPlayer.cursorItemIconID=TrainingCatalog.Type(19);}
}
