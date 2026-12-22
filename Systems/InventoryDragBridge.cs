using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace PalicoCompanion.Systems;

public sealed class InventoryDragBridge : ModSystem {
    delegate bool Drag(ModPlayer player,Item[] items,int context,int slot);
    readonly Queue<(byte Group,int Slot,Item Expected)> pending=new();
    readonly HashSet<(byte Group,int Slot)> visited=new();
    CompanionPlayer owner;

    public override bool IsLoadingEnabled(Mod mod)=>!Main.dedServ&&ModLoader.HasMod("InventoryDrag");
    public override void Load(){
        var player=ModLoader.GetMod("InventoryDrag").Code.GetType("InventoryDrag.InventoryPlayer");
        // Both buttons reach this handler after Inventory Drag checks its settings,
        // before it can drop an item or synthesize a native bank click.
        var handler=player?.GetMethod("HandleDragThrowing",BindingFlags.NonPublic|BindingFlags.Instance,
            null,[typeof(Item[]),typeof(int),typeof(int)],null);
        if(handler?.ReturnType==typeof(bool))MonoModHooks.Add(handler,HandleDrag);
    }
    bool HandleDrag(Drag orig,ModPlayer player,Item[] items,int context,int slot){
        if(context!=ItemSlot.Context.BankItem||player.Player!=Main.LocalPlayer)return orig(player,items,context,slot);
        var state=player.Player.Palico();
        byte group=CompanionInventoryOperations.Group(state,items);
        if(items!=CompanionInventoryOperations.Slots(state,group))return orig(player,items,context,slot);

        // The panel owns clicks and splits. A sweep may only withdraw supplies
        // and bag items, never trash a row or strip the companion's equipment.
        if(group is not (0 or CompanionSupplySlots.Group)||!state.PanelOpen||!Main.mouseLeft||!ItemSlot.ShiftInUse||
            ItemSlot.ControlInUse||player.Player.controlThrow||!Main.mouseItem.IsAir||Main.drawingPlayerChat||
            items[slot].IsAir||items[slot].favorited||!CompanionNetwork.CanMoveInventory(state.Player))return true;
        if(owner!=state){Reset();owner=state;}
        if(!visited.Add((group,slot)))return true;
        if(CompanionNetwork.Pending)pending.Enqueue((group,slot,items[slot].Clone()));
        else state.Take(items,slot);
        return true;
    }
    public override void UpdateUI(GameTime gameTime){
        if(owner==null)return;
        if(Main.gameMenu||!owner.PanelOpen||owner!=Main.LocalPlayer.Palico()||CompanionSession.Closing||
            !Main.mouseItem.IsAir||CompanionNetwork.Client&&!owner.NetReady){Reset();return;}
        if(!Main.mouseLeft)visited.Clear();
        // A receipt replaces the local arrays. Revalidate each queued slot
        // against the authoritative snapshot before using the next transaction.
        if(CompanionNetwork.Pending||!CompanionNetwork.CanMoveInventory(owner.Player))return;
        while(pending.TryDequeue(out var next)){
            var items=CompanionInventoryOperations.Slots(owner,next.Group);
            if(next.Slot>=items.Length||!CompanionNetwork.Same(items[next.Slot],next.Expected))continue;
            owner.Take(items,next.Slot);
            break;
        }
    }
    void Reset(){owner=null;pending.Clear();visited.Clear();}
    public override void OnWorldUnload()=>Reset();
}
