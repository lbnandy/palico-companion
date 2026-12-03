using Terraria.ModLoader;
namespace PalicoCompanion;
public sealed class PalicoCompanion : Mod
{
    internal static ModKeybind PanelKey, RecallKey, DirectKey, EnvironmentKey, HudKey, StowKey;
    public override void HandlePacket(System.IO.BinaryReader reader,int whoAmI){
        long start=reader.BaseStream.Position;byte kind=reader.ReadByte();
        if(kind==1){reader.BaseStream.Position=start;Systems.CompanionProfileNet.Receive(reader,whoAmI);}
        else if(kind==Systems.CompanionDialogueExperience.PacketKind){if(Systems.CompanionNetwork.Client)Systems.CompanionDialogueExperience.Read(reader);}
        else Systems.CompanionNetwork.Receive(kind,reader,whoAmI);
    }
    public override void Load() {
        PanelKey = KeybindLoader.RegisterKeybind(this, "Panel", "P");
        RecallKey = KeybindLoader.RegisterKeybind(this, "Recall", "K");
        DirectKey = KeybindLoader.RegisterKeybind(this, "Direct", "V");
        EnvironmentKey = KeybindLoader.RegisterKeybind(this, "Environment", Microsoft.Xna.Framework.Input.Keys.None);
        HudKey = KeybindLoader.RegisterKeybind(this, "Hud", Microsoft.Xna.Framework.Input.Keys.None);
        StowKey = KeybindLoader.RegisterKeybind(this, "Stow", Microsoft.Xna.Framework.Input.Keys.None);
    }
    public override void Unload() { PanelKey = RecallKey = DirectKey = EnvironmentKey = HudKey = StowKey = null; Systems.CenteredButtonText.Clear(); }
}
