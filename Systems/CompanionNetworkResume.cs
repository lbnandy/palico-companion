using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader.IO;
namespace PalicoCompanion.Systems;

internal static partial class CompanionNetwork {
    sealed class ResumeRecord {internal byte[] State;internal InventoryReceipt Reply,SavedReply;internal int Command;internal TagCompound Dialogue;}
    static readonly Dictionary<string,ResumeRecord> sessions=new();

    internal static void Cache(CompanionPlayer s){if(!Server||!s.NetReady||string.IsNullOrEmpty(s.NetSession))return;if(!sessions.TryGetValue(s.NetSession,out var record))sessions[s.NetSession]=record=new();using var stream=new MemoryStream();using var w=new BinaryWriter(stream);WriteState(s,w);record.State=stream.ToArray();record.Command=s.NetCommand;record.Dialogue=s.Dialogue.Save();}
    static byte[] Body(Terraria.ModLoader.ModPacket packet){packet.Flush();using var blank=Terraria.ModLoader.ModContent.GetInstance<PalicoCompanion>().GetPacket();return ((MemoryStream)packet.BaseStream).ToArray().Skip((int)blank.BaseStream.Position).ToArray();}
    const byte KeepSavedReply=204;

    static void RememberRequest(Terraria.ModLoader.ModPacket packet){
        var journal=CurrentJournal;
        journal.request=Body(packet);
        // A character save can outlive many later commands. Before replacing its
        // receipt, keep that one result alongside the normal latest result.
        if(journal.savedPending<=0)return;
        using var bookmark=Packet(KeepSavedReply);bookmark.Write(journal.savedPending);bookmark.Send();
        journal.savedPending=0;
    }
    static void KeepReceipt(CompanionPlayer s,int id){
        if(sessions.TryGetValue(s.NetSession,out var record)&&record.Reply?.Id==id)
            record.SavedReply=record.Reply;
    }
    static InventoryReceipt FindReceipt(CompanionPlayer s,int id){
        if(id<=0||!sessions.TryGetValue(s.NetSession,out var record))return null;
        return record.Reply?.Id==id?record.Reply:record.SavedReply?.Id==id?record.SavedReply:null;
    }
    static void RememberReply(CompanionPlayer s,InventoryReceipt receipt){Cache(s);if(sessions.TryGetValue(s.NetSession,out var record))record.Reply=receipt;}
    static bool ReplyAgain(CompanionPlayer s,int id){
        if(FindReceipt(s,id) is not {} receipt)return false;
        // Preserve the committed transfer result, but use today's owner index and
        // state. Cached packet bytes would roll back work completed after the ack.
        using var packet=ReceiptPacket(s,receipt);packet.Send(s.Player.whoAmI);return true;
    }
    static bool Restore(CompanionPlayer s){if(!sessions.TryGetValue(s.NetSession,out var record)||record.State==null)return false;using var stream=new MemoryStream(record.State);using var r=new BinaryReader(stream);ReadState(r,true,s);s.NetCommand=record.Command;if(record.Dialogue!=null)s.Dialogue.Load(record.Dialogue);s.NetLeaving=false;s.NetReady=true;return true;}
    static void SendResume(CompanionPlayer s,int? savedRequest,int sender){
        if(s.Slot==1&&s.BothOut&&!CompanionBalanceConfig.Current.AllowTwoPalicoes)CompanionLife.Stow(s);
        var receipt=FindReceipt(s,savedRequest.GetValueOrDefault());
        using var ready=Packet(Resume,s);WriteState(s,ready);
        if(savedRequest.HasValue){ready.Write(s.NetCommand);ready.Write(receipt!=null);}
        ready.Send(sender);
        if(receipt!=null){using var reply=ReceiptPacket(s,receipt);reply.Send(sender);}
        Send(s);
    }
    static void ReadResume(BinaryReader r){
        var journal=CurrentJournal;
        ReadState(r,true);
        if(r.BaseStream.Position==r.BaseStream.Length){RetryRequest();return;}
        int committed=r.ReadInt32();bool replaying=r.ReadBoolean();
        journal.sequence=Math.Max(journal.sequence,committed);
        if(journal.pending==0||replaying)return;
        if(journal.pending>committed){
            if(journal.request is {Length:>0}){RetryRequest();return;}
            // No serialized request and the server never processed it. Restore
            // only the items that were actually reserved on this character.
            if(journal.escrow is {IsAir:false})CompanionInventoryOperations.GiveConfirmed([journal.escrow]);
            if(journal.bulkEscrow!=null)CompanionInventoryOperations.GiveConfirmed(journal.bulkEscrow);
        }
        // An older save can predate receipt retention. Its committed transfer
        // cannot safely be issued or refunded again.
        FinishInventoryReply();journal.trainingApplication=journal.trainingReturnToBag=false;journal.trainingUpgradeKind=-1;
    }
    static void RetryRequest(){if(CurrentJournal.pending==0||CurrentJournal.request==null)return;using var packet=Terraria.ModLoader.ModContent.GetInstance<PalicoCompanion>().GetPacket();packet.Write(CurrentJournal.request);packet.Send();}
    internal static void RetryClosingRequest(){
        for(int slot=0;slot<journals.Length;slot++){using var scope=new CompanionFocus(slot);RetryRequest();}
    }
    internal static TagCompound SaveResume(CompanionPlayer s){
        var journal=journals[s.Slot];
        if(!ReferenceEquals(s,journal.localState))return s.NetResume;
        journal.savedPending=journal.pending;
        var tag=new TagCompound{
            {"sequence",journal.sequence},{"pending",journal.pending},
            {"automaticMaterial",journal.automaticMaterial},{"trainingReturn",journal.trainingReturnToBag},
            {"upgradeKind",journal.trainingUpgradeKind}
        };
        if(journal.request!=null)tag["request"]=journal.request;
        if(journal.escrow!=null)tag["cursor"]=ItemIO.Save(journal.escrow);
        if(journal.bulkEscrow!=null)tag["bulk"]=journal.bulkEscrow.Select(ItemIO.Save).ToList();
        return tag;
    }
    static void EnterResume(CompanionPlayer s){
        var tag=s.NetResume;
        var journal=journals[s.Slot]=new Journal{
            localState=s,
            automaticMaterial=tag.GetBool("automaticMaterial"),
            trainingReturnToBag=tag.GetBool("trainingReturn"),
            trainingUpgradeKind=tag.ContainsKey("upgradeKind")?tag.GetInt("upgradeKind"):-1,
            sequence=tag.GetInt("sequence"),
            pending=tag.GetInt("pending"),
            request=tag.ContainsKey("request")?tag.GetByteArray("request"):null,
            escrow=tag.ContainsKey("cursor")?ItemIO.Load(tag.GetCompound("cursor")):null,
            bulkEscrow=tag.ContainsKey("bulk")?tag.GetList<TagCompound>("bulk").Select(ItemIO.Load).ToArray():null
        };
        journal.trainingApplication=journal.trainingReturnToBag;
        journal.savedPending=journal.pending;
        if(string.IsNullOrEmpty(s.NetSession))s.NetSession=Guid.NewGuid().ToString("N");
    }
    static void EndResume(){
        var journal=CurrentJournal;
        if(journal.localState!=null){
            journal.localState.NetSession="";
            journal.localState.NetResume=new();
        }
        journal.request=null;
        journal.localState=null;
    }
    internal static void ClearSessions()=>sessions.Clear();
    internal static void UnloadJournals(){
        // On abrupt disconnect the player save may follow world teardown.
        foreach(var journal in journals)
            if(journal.localState is {} state)state.NetResume=SaveResume(state);
        ResetJournals();
    }
}
public sealed class CompanionSessionCache:Terraria.ModLoader.ModSystem {
    public override void OnWorldUnload(){
        if(CompanionNetwork.Server)CompanionNetwork.ClearSessions();
        CompanionNetwork.UnloadJournals();
    }
}
