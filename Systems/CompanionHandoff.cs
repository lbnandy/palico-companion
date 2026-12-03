using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PalicoCompanion.Systems.Dialogue;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

internal static class CompanionHandoff {
    internal static string Message(string key,params object[] args)=>CompanionText.MessageFull("Mods.PalicoCompanion.Llm."+key,args);
    internal static int Resolve(CompanionPlayer s,string name){
        if(string.IsNullOrWhiteSpace(name))return 0;
        bool Matches(Item item){
            bool Is(string text)=>string.Equals(name,text,StringComparison.OrdinalIgnoreCase);
            if(Is("healing"))return CompanionRecovery.Supported(item);
            if(Is("mana"))return CompanionRecovery.ManaPotion(item);
            return Is(item.Name)||Is(item.AffixName())||Is(item.ModItem?.FullName)||Is(item.ModItem?.Name)||
                (item.type<ItemID.Count&&Is(ItemID.Search.GetName(item.type)))||Is(CompanionWikiGuide.ItemEnglish(item.type));
        }
        var types=CompanionSupplySlots.Carried(s).Where(i=>!i.IsAir&&!i.favorited&&Matches(i)).Select(i=>i.type).Distinct().Take(2).ToArray();
        return types.Length switch {1=>types[0],2=>-1,_=>0};
    }

    internal static DialogueShareStock Stock(CompanionPlayer s,string target){
        int type=Resolve(s,target);
        if(type<=0)return null;
        var available=CompanionSupplySlots.Carried(s).Where(i=>i.type==type&&!i.favorited).Sum(i=>(long)i.stack);
        var held=s.Player.inventory.Take(58).Where(i=>i.type==type).Sum(i=>(long)i.stack);
        var previous=s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().Current.RecentHandoff;
        string key=type<ItemID.Count?ItemID.Search.GetName(type):ModContent.GetModItem(type).FullName;
        return new(key,Lang.GetItemNameValue(type),available,held,previous?.Result);
    }
    // Capacity is an independent snapshot. Use the actual split stacks for both
    // local delivery and the server receipt, preserving mod data and stack hooks.
    internal static InventoryOutcome Prepare(CompanionPlayer s,int identity,int type,int count,Item[] capacity,out Item[] items,out string message){
        items=Array.Empty<Item>();message=Message("GiveNear");
        if(s.Cat?.identity!=identity||!CompanionDelivery.Near(s)||s.NetLeaving)return default;
        message=Message("GiveMissing");
        if(type<=0||count<=0||capacity.Length!=50)return default;
        var result=new List<Item>();int moved=0;bool hasItem=false;
        foreach(var source in s.Bag.Concat(s.SupplySlots)){
            if(source.IsAir||source.favorited||source.type!=type)continue;
            hasItem=true;
            int amount=InventoryTransfer.Move(source.Clone(),capacity,count-moved);
            if(amount==0)continue;
            var split=ItemLoader.TransferWithLimit(source,amount);
            if(source.stack<=0)source.TurnToAir();
            PickupCredit.Clear(split);result.Add(split);moved+=amount;
            if(moved==count)break;
        }
        items=result.ToArray();
        message=moved>0?Message("Given",Lang.GetItemName(type),moved):Message(hasItem?"GiveFull":"GiveMissing");
        return InventoryOutcome.Transfer(moved);
    }
    internal static Item[] Capacity(CompanionPlayer s)=>s.Player.inventory.Take(50).Select(i=>i.Clone()).ToArray();
}
internal static partial class CompanionNetwork {
    const byte GiveRequest=49,GiveResult=50;
    internal static int RequestHandoff(CompanionPlayer s,int identity,int type,int count){
        if(!Client||Pending||CompanionSession.Closing||!s.NetReady)return 0;
        var p=Packet(GiveRequest);pending=++sequence;p.Write(pending);p.Write(identity);p.Write(type);p.Write(count);
        Items(p,s.Player.inventory.Take(50).ToArray());RememberRequest(p);p.Send();return pending;
    }
    static void ReadHandoff(CompanionPlayer s,BinaryReader r){
        int id=r.ReadInt32(),identity=r.ReadInt32(),type=r.ReadInt32(),count=r.ReadInt32();var capacity=Items(r,50);
        if(id<=s.NetCommand){ReplyAgain(s,id);return;}s.NetCommand=id;
        var outcome=CompanionHandoff.Prepare(s,identity,type,count,capacity,out var items,out var message);
        var receipt=new InventoryReceipt(GiveResult,id,outcome.Moved>0,items,outcome,message);
        RememberReply(s,receipt);using var packet=ReceiptPacket(s,receipt);packet.Send(s.Player.whoAmI);Send(s);
    }
    static void ReadHandoffResult(BinaryReader r){
        int id=r.ReadInt32();bool apply=MatchesPending(id);ReadState(r,true,apply:apply);
        var items=Items(r,256);var outcome=InventoryOutcome.Read(r);string message=r.ReadString();
        if(!apply)return;
        FinishInventoryReply();
        if(items.Length>0)CompanionInventoryOperations.GiveConfirmed(items);
        outcome.Present(Main.LocalPlayer.GetModPlayer<CompanionPlayer>());
        CompanionLlmDialogue.ControlResult(id,outcome.Moved>0,message);
    }
}
