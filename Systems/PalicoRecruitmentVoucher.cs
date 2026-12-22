using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class PalicoRecruitmentVoucher : ModItem {
    public override string Texture => $"Terraria/Images/Item_{ItemID.LicenseCat}";
    static Texture2D icon;

    // Keep the original lightness, saturation and alpha, including the shaded edges.
    static Color VoucherColor(Color c) {
        if(c.A==0)return c;
        int high=System.Math.Max(c.R,System.Math.Max(c.G,c.B));
        int low=System.Math.Min(c.R,System.Math.Min(c.G,c.B));
        int range=high-low;
        if(range==0)return c;
        bool ribbon=c.B>c.R && range>32;
        return ribbon ? new Color(low+range/5,low,high,c.A)
                      : new Color(high,low+2*range/3,low,c.A);
    }

    public override void SetStaticDefaults() {
        if(Main.dedServ)return;
        Main.QueueMainThreadAction(()=>{
            var source=Main.Assets.Request<Texture2D>($"Images/Item_{ItemID.LicenseCat}",AssetRequestMode.ImmediateLoad).Value;
            var colors=new Color[source.Width*source.Height];
            source.GetData(colors);
            for(int i=0;i<colors.Length;i++)colors[i]=VoucherColor(colors[i]);
            icon=new Texture2D(source.GraphicsDevice,source.Width,source.Height);
            icon.SetData(colors);
        });
    }
    public override void Unload(){
        if(icon!=null)Main.QueueMainThreadAction(icon.Dispose);
        icon=null;
    }

    public override bool PreDrawInInventory(SpriteBatch batch,Vector2 position,Rectangle frame,Color drawColor,Color itemColor,Vector2 origin,float scale) {
        if(icon==null)return true;
        batch.Draw(icon,position,frame,drawColor,0,origin,scale,SpriteEffects.None,0);
        return false;
    }
    public override bool PreDrawInWorld(SpriteBatch batch,Color lightColor,Color alphaColor,ref float rotation,ref float scale,int whoAmI) {
        if(icon==null)return true;
        var origin=icon.Size()/2;
        batch.Draw(icon,Item.Bottom-Main.screenPosition-new Vector2(0,origin.Y),null,alphaColor,rotation,origin,scale,SpriteEffects.None,0);
        return false;
    }

    public override void SetDefaults() {
        Item.width=28;
        Item.height=28;
        Item.rare=ItemRarityID.Green;
        Item.useStyle=ItemUseStyleID.HoldUp;
        Item.useAnimation=Item.useTime=30;
        Item.UseSound=SoundID.Item4;
        Item.consumable=true;
        Item.maxStack=1;
    }

    public override void AddRecipes() {
        foreach(int material in new[]{ItemID.ShadowScale,ItemID.TissueSample})
            CreateRecipe().AddIngredient(ItemID.Silk,5).AddIngredient(ItemID.GoldCoin,5)
                .AddIngredient(material,5).AddTile<CatWorkbenchTile>()
                .AddCondition(new Condition(this.GetLocalization("Unlock"),()=>NPC.downedBoss2)).Register();
    }

    public override bool CanUseItem(Player player) =>
        player.GetModPlayer<CompanionPlayer>() is { Bonded:true, Partner:null } lead &&
        (!CompanionNetwork.Client || lead.NetReady && !CompanionNetwork.Pending) &&
        !CompanionSession.Closing && !Main.inFancyUI && !CompanionKiteInput.Capturing;

    public override bool? UseItem(Player player) {
        if(player.whoAmI!=Main.myPlayer || Main.dedServ)return null;
        if(!CanUseItem(player))return false;
        var second=player.GetModPlayer<CompanionPlayer>().EnsurePartner();
        second.Bonded=true;
        second.Stowed=CompanionNetwork.Client && !CompanionBalanceConfig.Current.AllowTwoPalicoes && second.Lead.Enabled;
        second.Loadouts.Independent=second.Lead.Loadouts.Independent;
        second.EnterWorld();
        second.Select();
        second.PendingIntroduction=true;
        return true;
    }
}
