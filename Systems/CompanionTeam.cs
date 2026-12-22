using System;
using Terraria;
using Terraria.ModLoader;
using PalicoCompanion.Systems;

namespace PalicoCompanion;

// The registered ModPlayer owns the character. Only recruited partners need
// another state, created by tML's factory with the same human Player.
public sealed partial class CompanionPlayer {
    internal CompanionPlayer Partner { get; private set; }
    internal int Slot { get; private set; }
    internal int RosterIndex => Player.whoAmI + Slot * CompanionRoster.Stride;
    internal CompanionPlayer Lead => Slot == 0 ? this : Player.GetModPlayer<CompanionPlayer>();
    internal CompanionPlayer Other => Slot == 0 ? Partner : Lead;
    internal CompanionPlayer Selected => selectedSecond && Partner != null ? Partner : this;
    internal bool HighlightPortrait => Other != null && Lead.Selected == this;
    bool selectedSecond;
    internal bool PendingIntroduction;
    internal CompanionAttributeMode Mode => Slot==0 ? ModContent.GetInstance<CompanionConfig>().AttributeMode :
        Loadouts.Independent ? CompanionAttributeMode.Independent : CompanionAttributeMode.Inherited;

    internal void SetAttributeMode(CompanionAttributeMode mode) {
        if(Slot==0)ModContent.GetInstance<CompanionConfig>().SelectAttributeMode(mode);
        else {
            CompanionEquipment.SetMode(this,mode==CompanionAttributeMode.Independent);
            CompanionNetwork.Configure(this);
        }
    }

    internal CompanionPlayer EnsurePartner() {
        if (Partner != null) return Partner;
        var partner = (CompanionPlayer)NewInstance(Player);
        partner.Slot = 1;
        partner.CatName = CompanionLife.L("PartnerName");
        partner.HoodColor = CompanionAppearance.Presets[3];
        return Partner = partner;
    }

    internal bool Select() {
        var lead = Lead;
        var previous = lead.Selected;
        if (previous == this) return true;
        using var scope=previous.Focus();
        if (CompanionNetwork.Pending || CompanionSession.Closing || CompanionKiteInput.Capturing || previous.Petting.Active) return false;
        PanelOpen = previous.PanelOpen;
        previous.PanelOpen = false;
        lead.selectedSecond = Slot == 1;
        return true;
    }

    internal bool BothOut => Enabled && !Stowed && Other is { Enabled:true, Stowed:false };

    internal void MakeRoom() {
        if (!CompanionNetwork.Server || CompanionBalanceConfig.Current.AllowTwoPalicoes || Other is not { NetReady:true, Stowed:false } other) return;
        using var scope = other.Focus();
        CompanionLife.Stow(other);
        CompanionNetwork.Send(other);
    }

    internal CompanionFocus Focus() => new(Slot);
}

// Native Terraria callbacks often receive just the human Player. Keep that
// identity intact and resolve the companion for the duration of a simulation
// or network callback. Outside those callbacks input targets the selected cat.
internal readonly struct CompanionFocus : IDisposable {
    [ThreadStatic] static int? active;
    readonly int? previous;
    internal CompanionFocus(int slot) { previous = active; active = slot; }
    public void Dispose() => active = previous;
    internal static int Slot => active ?? (Main.dedServ || Main.gameMenu ? 0 : Main.LocalPlayer.GetModPlayer<CompanionPlayer>().Selected.Slot);
    internal static CompanionPlayer Resolve(Player player) {
        var lead = player.GetModPlayer<CompanionPlayer>();
        if (active.HasValue) return active == 1 && lead.Partner != null ? lead.Partner : lead;
        return player.whoAmI == Main.myPlayer ? lead.Selected : lead;
    }
}

internal static class CompanionTeam {
    internal static CompanionPlayer Palico(this Player player) => CompanionFocus.Resolve(player);
}
