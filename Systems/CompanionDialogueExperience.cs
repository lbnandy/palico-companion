using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Only authoritative gameplay evidence crosses the existing owner connection.
// No dialogue, preferences, credentials or model output is sent to the server.
internal static class CompanionDialogueExperience {
    internal const byte PacketKind=200;
    internal static void Victory(CompanionPlayer s,NPC npc){
        if(CompanionNetwork.Server){
            var packet=ModContent.GetInstance<PalicoCompanion>().GetPacket();packet.Write(PacketKind);packet.Write((byte)s.Slot);
            packet.Write(npc.type);packet.Write(npc.Center.X);packet.Write(npc.Center.Y);packet.Send(s.Player.whoAmI);
        }else Receive(s,npc.type,npc.Center);
    }
    internal static void Receive(CompanionPlayer s,int type,Vector2 at){
        if(type<=0||type>=NPCLoader.NPCCount||!float.IsFinite(at.X)||!float.IsFinite(at.Y))return;
        Remember(s,"victory",Lang.GetNPCNameValue(type)+" defeated together",at);
    }
    internal static void Read(BinaryReader reader){
        using var scope=new CompanionFocus(reader.ReadByte()==1?1:0);
        int type=reader.ReadInt32();var at=new Vector2(reader.ReadSingle(),reader.ReadSingle());
        if(CompanionNetwork.Client)Receive(Main.LocalPlayer.Palico(),type,at);
    }
    internal static void Remember(CompanionPlayer s,string kind,string detail,Vector2 at){
        if(!CompanionExpression.IsLocalListener(s)||!s.Bonded||s.Stowed||!s.Enabled||!ModContent.GetInstance<CompanionDialogueConfig>().Enabled)return;
        // World partition lives in MemoryPlayer. Positions describe the event,
        // not a claim that a moving entity still occupies that place.
        var p=s.Player;string place=p.ZoneDungeon?"dungeon":p.ZoneJungle?"jungle":p.ZoneSnow?"snow":p.ZoneDesert?"desert":p.ZoneBeach?"ocean":"";
        s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(s).Current.Experience(kind,
            detail+"; "+place+" at tile "+(int)(at.X/16)+","+(int)(at.Y/16));
    }
}
