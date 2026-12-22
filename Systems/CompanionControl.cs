using System.IO;
using Microsoft.Xna.Framework;
using Terraria;

namespace PalicoCompanion.Systems;

internal enum CompanionControlOp:byte { Direct, Skill, SwitchLoadout, Environment, CombatMode, AccessoryVisibility, Station, WorkMode, FishingMode, Interrupt, Regroup, FocusEnemy }

internal static class CompanionControl {
    internal static bool Execute(CompanionPlayer s,CompanionControlOp op,int index,Point cell,string name,out string message) {
        message=CompanionText.Message("CompanionControl.Unavailable");
        if(CompanionNetwork.Client||s.Player.dead||s.NetLeaving)return false;
        int targetType=-1;
        if(!string.IsNullOrEmpty(name)){
            var binding=name.Split('/');
            if(binding.Length!=2||!int.TryParse(binding[0],out int identity)||!int.TryParse(binding[1],out targetType)||
                !s.Enabled||s.Stowed||s.Vitals.Downed||s.Cat?.identity!=identity)return false;
            if(op==CompanionControlOp.Direct&&!CompanionDialogueActions.StillMatches((DirectiveKind)index,cell,targetType)){
                message=CompanionText.Message("CompanionDirective.NoTarget");return false;
            }
        }
        switch(op) {
            case CompanionControlOp.FocusEnemy:
                message=CompanionText.Message("CompanionSkillActivation.NoTarget");
                if(!s.Enabled||s.Stowed||s.Paused||s.Vitals.Downed||!s.AttacksEnabled||
                    s.Cat?.ModProjectile is not CompanionCat fighter||index<0||index>=Main.maxNPCs)return false;
                var enemy=Main.npc[index];
                if(enemy.type!=targetType||!CompanionTargeting.Attackable(s.Player,fighter.Projectile.Center,enemy,CompanionCombatReach.TrackingRange)||
                    CompanionTargeting.Marked(s.Player,fighter.Projectile.Center) is {} marked&&enemy!=marked)return false;
                fighter.Focus(enemy);message=enemy.FullName;return true;
            case CompanionControlOp.Regroup:
            case CompanionControlOp.Interrupt:
                if(!s.Enabled||s.Stowed||s.Vitals.Downed||s.Cat?.ModProjectile is not CompanionCat worker)return false;
                worker.Fishing.InterruptVisit(s);
                if(op==CompanionControlOp.Regroup){
                    CompanionLife.Follow(s);
                    message=s.Status;
                }else{
                    CompanionLife.Stop(s);
                    message=CompanionText.MessageFull("Mods.PalicoCompanion.Llm.WorkStopped");
                }
                return true;
            case CompanionControlOp.Station:
                if(index is not (0 or 1)||!CompanionStation.Set(s,index==1))return false;
                message=s.Status;return true;
            case CompanionControlOp.AccessoryVisibility:
                if(!CompanionEquipment.Independent(s)||cell.X!=s.Loadouts.Current||cell.Y is not (0 or 1)||
                    index<CompanionEquipment.AccessoryStart||index>=CompanionEquipment.AccessoryStart+CompanionEquipment.AccessoryCount||
                    !CompanionEquipmentSlots.Unlocked(s,index))return false;
                s.Loadouts.SetHidden(index,cell.Y==1);
                message=CompanionText.MessageFull(Lang.inter[s.Loadouts.Hidden(index)?60:59].Key);
                return true;
            case CompanionControlOp.CombatMode:
                if(index is <0 or >2)return false;
                var mode=(CompanionCombatMode)index;
                if(s.CombatMode!=mode){
                    s.CombatMode=mode;
                    if(s.Cat?.ModProjectile is CompanionCat cat){
                        cat.ClearCombat();
                        if(mode==CompanionCombatMode.Passive){
                            cat.Weapons.Cancel(preserveSkills:false);
                            if(cat.Barrel.Preparing||cat.Barrel.Carrying)cat.Barrel.Cancel(cat);
                        }
                    }
                }
                message=CompanionText.MessageFull("Mods.PalicoCompanion.UI."+CompanionCombatModes.Key(mode));
                return true;
            case CompanionControlOp.WorkMode:
                if(index is <0 or >2)return false;
                CompanionEnvironment.SetMode(s,(CompanionWorkMode)index);
                message=CompanionWorkModes.Label("Work",s.WorkMode);return true;
            case CompanionControlOp.FishingMode:
                if(index is <0 or >2)return false;
                s.FishingMode=(CompanionWorkMode)index;
                if(s.FishingMode==CompanionWorkMode.Off&&!string.IsNullOrEmpty(name)&&s.Directive.Kind==DirectiveKind.Fish)s.Directive.Clear(s);
                if(s.Cat?.ModProjectile is CompanionCat fishingCat&&!fishingCat.Fishing.RequestedWater.HasValue)
                    fishingCat.Fishing.Cancel();
                message=CompanionWorkModes.Label("Fishing",s.FishingMode);return true;
            case CompanionControlOp.Environment:
                if(index is not (0 or 1))return false;
                CompanionEnvironment.SetPaused(s,index==1);
                message=CompanionText.MessageFull("Mods.PalicoCompanion.UI."+(s.EnvironmentPaused?"EnvironmentPaused":"EnvironmentResumed"));
                return true;
            case CompanionControlOp.Direct:return s.Directive.Request(s,(DirectiveKind)index,cell,out message,targetType);
            case CompanionControlOp.Skill:return s.Training.Activate(s,index,true,out message);
            case CompanionControlOp.SwitchLoadout:return s.Loadouts.Switch(s,index,out message);
        }
        return false;
    }
    internal static void Request(CompanionPlayer s,CompanionControlOp op,int index,Point cell=default,string name="") {
        if(CompanionNetwork.Pending){s.Report(CompanionText.Message("CompanionControl.Pending"));CompanionControlUI.Notify(s.Notice);return;}
        if(CompanionNetwork.Client){CompanionNetwork.Control(op,index,cell,name);return;}
        bool accepted=Execute(s,op,index,cell,name,out string message);s.Report(message);CompanionControlUI.Notify(message);
        if(accepted)new InventoryOutcome(InventoryCue.Tick).Present(s);
    }
}

internal static partial class CompanionNetwork {
    const byte ControlRequest=33,ControlResult=34;
    internal static int Control(CompanionControlOp op,int index,Point cell,string name) {
        if(!Client||Pending||CompanionSession.Closing||!Main.LocalPlayer.Palico().NetReady)return 0;
        var p=Packet(ControlRequest);CurrentJournal.pending=++CurrentJournal.sequence;p.Write(CurrentJournal.pending);p.Write((byte)op);p.Write(index);p.Write(cell.X);p.Write(cell.Y);p.Write(name??"");
        RememberRequest(p);p.Send();return CurrentJournal.pending;
    }
    static void ReadControl(CompanionPlayer s,BinaryReader r) {
        int id=r.ReadInt32();var op=(CompanionControlOp)r.ReadByte();int index=r.ReadInt32();var cell=new Point(r.ReadInt32(),r.ReadInt32());string name=r.ReadString();
        if(id<=s.NetCommand){ReplyAgain(s,id);return;}s.NetCommand=id;
        bool accepted=CompanionControl.Execute(s,op,index,cell,name,out var message);
        var receipt=new InventoryReceipt(ControlResult,id,accepted,System.Array.Empty<Item>(),new InventoryOutcome(accepted?InventoryCue.Tick:InventoryCue.None),message);
        RememberReply(s,receipt);using var reply=ReceiptPacket(s,receipt);
        bool deliver=true;
        if(deliver)reply.Send(s.Player.whoAmI);Send(s);
    }
    static void ReadControlResult(BinaryReader r) {
        int id=r.ReadInt32();bool apply=MatchesPending(id);
        ReadState(r,true,apply:apply);var outcome=InventoryOutcome.Read(r);string message=r.ReadString();
        if(!apply)return;
        FinishInventoryReply();var s=Main.LocalPlayer.Palico();s.Report(message);CompanionControlUI.Notify(message);outcome.Present(s);
        CompanionLlmDialogue.ControlResult(id,outcome.Cue==InventoryCue.Tick,message);
    }
}
