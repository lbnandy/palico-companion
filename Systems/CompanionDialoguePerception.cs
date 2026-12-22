using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Client-local observation only. Never runs workers, marks victories, inspects
// other players' inventories, or treats model words as observed events.
public sealed class CompanionDialoguePerception : ModPlayer {
    int tick;bool initialized,dead,downed;int health,catWeapon;string status;
    Guid world;int observedSlot;
    internal int FocusItem,FocusNpc;
    internal (bool Npc,int Id)[] FocusEntities=Array.Empty<(bool,int)>();
    internal DialogueMemory Memory=>Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(Player.Palico()).Current;
    public override void OnEnterWorld(){initialized=false;tick=FocusItem=FocusNpc=0;FocusEntities=Array.Empty<(bool,int)>();world=Guid.Empty;}
    internal static void Event(CompanionPlayer s,string kind,string detail){
        if(CompanionExpression.IsLocalListener(s)&&ModContent.GetInstance<CompanionDialogueConfig>().Enabled)
            s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(s).Current.Observe(kind,detail);
    }
    public override void PostUpdate(){
        if(Main.dedServ||Main.gameMenu||Player.whoAmI!=Main.myPlayer||!ModContent.GetInstance<CompanionDialogueConfig>().Enabled||++tick%60!=0)return;
        if(world!=Main.ActiveWorldFileData.UniqueId){world=Main.ActiveWorldFileData.UniqueId;initialized=false;FocusItem=FocusNpc=0;FocusEntities=Array.Empty<(bool,int)>();}
        var s=Player.Palico();if(s.Slot!=observedSlot){initialized=false;observedSlot=s.Slot;}int equipped=s.Gear.FirstOrDefault()?.type??0;
        if(initialized){
            if(!dead&&Player.dead){Memory.Observe("ownerDeath","Owner died; cause not observed.");CompanionDialogueExperience.Remember(s,"ownerDeath","Owner died; cause not observed",Player.Center);}
            if(dead&&!Player.dead)Memory.Observe("ownerRespawn","Owner respawned.");
            if(s.Enabled&&s.Bonded){
                if(!downed&&s.Vitals.Downed){Memory.Observe("companionDowned","Companion was downed.");CompanionDialogueExperience.Remember(s,"companionDowned","Companion was downed",Player.Center);}
                if(downed&&!s.Vitals.Downed)Memory.Observe("companionRecovered","Companion recovered; whether helped or naturally recovered is unknown.");
                if(equipped!=catWeapon)Memory.Observe("companionEquipment","Companion weapon changed from "+ItemName(catWeapon)+" to "+ItemName(equipped));
                if(health>Player.statLifeMax2/4&&Player.statLife<=Player.statLifeMax2/4&&!Player.dead)Memory.Observe("ownerDanger","Owner health became critical.");
                if(status!=s.Status&&s.Status!="Ready")Memory.Observe("activity",CompanionCopy.Status(s.Status));
            }
        }
        dead=Player.dead;downed=s.Vitals.Downed;health=Player.statLife;catWeapon=equipped;status=s.Status;initialized=true;
    }
    static string ItemName(int type)=>type>0?Lang.GetItemNameValue(type):"none";
    internal static string Encounter(CompanionPlayer s)=>string.Join(" ",Main.npc
        .Where(n=>n.active&&n.boss&&Vector2.DistanceSquared(n.Center,s.Player.Center)<1200*1200)
        .Select(n=>Lang.GetNPCNameValue(n.type)).Distinct().Take(3));
    internal static object Snapshot(CompanionPlayer s,bool detail){
        var p=s.Player;var cat=s.Cat;var conflicts=detail?CompanionProgressKnowledge.Conflicts():Array.Empty<string>();
        var near=Main.npc.Where(n=>n.active&&!n.friendly&&n.life>0&&!n.dontTakeDamage&&Vector2.DistanceSquared(n.Center,p.Center)<1200*1200)
            .OrderByDescending(n=>n.boss).ThenBy(n=>Vector2.DistanceSquared(n.Center,p.Center)).Take(3)
            .Select(n=>new{name=Lang.GetNPCNameValue(n.type),boss=n.boss,life=n.life,max=n.lifeMax,distanceTiles=(int)(Vector2.Distance(n.Center,p.Center)/16)}).ToArray();
        var biomes=new List<string>();
        void Add(bool when,string name){if(when)biomes.Add(name);}
        Add(p.ZoneUnderworldHeight,"underworld");Add(p.ZoneDungeon,"dungeon");Add(p.ZoneJungle,"jungle");Add(p.ZoneSnow,"snow");Add(p.ZoneDesert,"desert");Add(p.ZoneCorrupt,"corruption");Add(p.ZoneCrimson,"crimson");Add(p.ZoneHallow,"hallow");Add(p.ZoneBeach,"ocean");Add(p.ZoneGlowshroom,"glowing mushroom");
        if(CompanionSpeechContent.Place?.Invoke(p) is {} extra)biomes.Add(extra);
        return new{
            atUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds(),companionName=DialogueClient.PlainText(s.CatName,32),
            time=Main.dayTime?"day":"night",weather=Main.raining?"rain":"clear",biomes,
            depth=p.ZoneSkyHeight?"sky":p.ZoneUnderworldHeight?"underworld":p.ZoneRockLayerHeight?"cavern":p.ZoneDirtLayerHeight?"underground":"surface",
            progressConflicts=detail?conflicts:null,
            worldStage=conflicts.Length>0?null:NPC.downedMoonlord?"post Moon Lord":Main.hardMode?"hardmode":"pre hardmode",difficulty=Main.masterMode?"master":Main.expertMode?"expert":"normal",
            owner=new{life=p.statLife,max=p.statLifeMax2,mana=p.statMana,manaMax=p.statManaMax2,defense=(int)p.statDefense,dead=p.dead,held=ItemName(p.HeldItem.type),buffs=Buffs(p)},
            companion=new{life=s.Vitals.Health,max=s.Vitals.MaxHealth,mana=s.Vitals.Mana,downed=s.Vitals.Downed,stowed=s.Stowed,
                distanceTiles=cat==null?-1:(int)(Vector2.Distance(p.Center,cat.Center)/16),activity=CompanionCopy.Status(s.Status),
                notice=s.NoticeTicks>0?DialogueClient.PlainText(CompanionText.Resolve(s.Notice),160):null,
                bagOccupied=s.Bag.Count(i=>!i.IsAir),bagSlots=s.Bag.Length,paused=s.Paused,environmentPaused=s.EnvironmentPaused,combat=s.CombatMode.ToString(),weapon=ItemName(s.Gear.FirstOrDefault()?.type??0),
                order=Main.netMode==0&&s.Directive.Active?s.Directive.Kind.ToString():null,
                mining=Main.netMode==0&&s.Mining.Active?new{done=s.Mining.Completed,planned=s.Mining.Planned,status=DialogueClient.PlainText(CompanionText.Resolve(s.Mining.Status),100)}:null},
            nearbyThreats=near,enemyCoverage="within 75 tiles of owner; not whole world",
            equipment=detail?p.armor.Take(10).Where(i=>!i.IsAir).Select(i=>new{name=i.Name,defense=i.defense,accessory=i.accessory}).ToArray():null
        };
    }
    static string[] Buffs(Player p)=>p.buffType.Where(i=>i>0).Take(5).Select(i=>Lang.GetBuffName(i)).ToArray();
}
