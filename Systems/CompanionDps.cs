using System;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class CompanionDps : InfoDisplay {
    public override string Texture => DPSMeter.Texture;
    public override string HoverTexture => DPSMeter.HoverTexture;

    public override void Load() {
        if (!Main.dedServ) IL_Main.DrawInfoAccs += PlaceAfterPlayerDps;
    }

    public override void Unload() {
        if (!Main.dedServ) IL_Main.DrawInfoAccs -= PlaceAfterPlayerDps;
    }

    void PlaceAfterPlayerDps(ILContext il) {
        // Change only the order in which the HUD visits displays. Their registered
        // IDs still identify the correct visibility toggle in each character save.
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(MoveType.After,
            i => i.MatchLdsfld(typeof(InfoDisplayLoader), "InfoDisplays"),
            i => i.MatchLdloc(out _))) {
            Mod.Logger.Warn("Could not place the companion DPS display after the player's DPS meter.");
            return;
        }
        cursor.EmitDelegate<Func<int, int>>(index => {
            int next = DPSMeter.Type + 1;
            if (index == next) return Type;
            return index > next && index <= Type ? index - 1 : index;
        });
    }

    public override bool Active() {
        if (!DPSMeter.Active()) return false;
        var state = Main.LocalPlayer.GetModPlayer<CompanionPlayer>();
        return state.Stats.Available(state);
    }

    public override string DisplayValue(ref Color displayColor, ref Color displayShadowColor) {
        var state = Main.LocalPlayer.GetModPlayer<CompanionPlayer>();
        int dps = state.Stats.Dps;
        if (dps == 0) displayColor = InactiveInfoTextColor;
        string value = dps == 0 ? Language.GetTextValue("GameUI.NoDPS") : Language.GetTextValue("GameUI.DPS", dps);
        return this.GetLocalization("Reading").Format(state.CatName, value);
    }
}
