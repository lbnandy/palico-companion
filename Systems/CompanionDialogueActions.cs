using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;

namespace PalicoCompanion.Systems;

// Resolve semantic orders on the game thread. Model output never supplies world coordinates or entity indices.
internal sealed class CompanionDialogueActions {
    internal sealed record Order(CompanionControlOp Op,int Index,Point Cell,int TargetType=-1);
    readonly CompanionPlayer owner;
    readonly Point origin;
    readonly Dictionary<string,int> skills=new();
    internal CompanionDialogueActions(CompanionPlayer s){
        owner=s;origin=s.Player.Center.ToTileCoordinates();
        foreach(var item in s.Training.Slots){
            int kind=TrainingCatalog.Id(item);
            if(CompanionTraining.ManualSkill(kind)&&s.Training.Find(s,kind)>=0)
                skills["use"+TrainingCatalog.Entries[kind].Key]=kind;
        }
    }
    internal object Snapshot()=>new {support=skills.ToDictionary(k=>k.Key,k=>TrainingCatalog.Entries[k.Value].Name),
        stationed=owner.Stationed,combat=owner.CombatMode.ToString(),work=owner.WorkMode.ToString(),
        fishing=owner.FishingMode.ToString(),loadout=owner.Loadouts.Current+1};
    internal Order Resolve(string id,string target){
        string[] parts=id.Split('.');
        var kind=parts[0] switch {"mine"=>DirectiveKind.Mine,"chop"=>DirectiveKind.Tree,
            "collect"=>DirectiveKind.Collect,"fish"=>DirectiveKind.Fish,_=>DirectiveKind.None};
        if(kind!=DirectiveKind.None){
            if(parts.Length>2||parts.Length==2&&parts[1] is not ("left" or "right"))return null;
            return FindWork(kind,parts.Length==1?0:parts[1]=="left"?-1:1,target);
        }
        if(id=="attack"){
            var cat=owner.Cat;
            var enemy=Main.npc.Where(n=>n.active&&(target==null||string.Equals(n.FullName,target,StringComparison.OrdinalIgnoreCase))&&
                CompanionTargeting.Attackable(owner.Player,cat.Center,n,CompanionCombatReach.TrackingRange))
                .OrderBy(n=>n.whoAmI==owner.Player.MinionAttackTargetNPC?0:1).ThenBy(n=>Vector2.DistanceSquared(n.Center,cat.Center)).FirstOrDefault();
            return enemy==null?null:new(CompanionControlOp.FocusEnemy,enemy.whoAmI,default,enemy.type);
        }
        if(target!=null)return null;
        if(skills.TryGetValue(id,out int skill))return new(CompanionControlOp.Skill,skill,default);
        return id switch {
            "follow"=>new(CompanionControlOp.Regroup,0,default),"stay"=>new(CompanionControlOp.Station,1,default),
            "stopJob"=>new(CompanionControlOp.Interrupt,0,default),
            "combatProactive" or "combatAssist" or "combatPassive"=>new(CompanionControlOp.CombatMode,(int)Enum.Parse<CompanionCombatMode>(id[6..]),default),
            "workAutomatic" or "workAssist" or "workOff"=>new(CompanionControlOp.WorkMode,(int)Enum.Parse<CompanionWorkMode>(id[4..]),default),
            "fishAutomatic" or "fishAssist" or "fishOff"=>new(CompanionControlOp.FishingMode,(int)Enum.Parse<CompanionWorkMode>(id[4..]),default),
            "loadout1" or "loadout2" or "loadout3"=>new(CompanionControlOp.SwitchLoadout,id[^1]-'1',default),
            _=>null
        };
    }
    // Ordinary chat never scans the world. Resolve one requested job from the owner's
    // position at send time and recheck it on the authority when accepting the order.
    Order FindWork(DirectiveKind kind,int side,string target){
        int radius=kind==DirectiveKind.Tree?20:30;
        int best=radius*radius+1;
        Order found=null;
        bool Candidate(Point cell,out int distance){
            int dx=cell.X-origin.X,dy=cell.Y-origin.Y;
            distance=dx*dx+dy*dy;
            return distance<best&&(side==0||Math.Sign(dx)==side)&&CompanionStation.Contains(owner,cell.ToWorldCoordinates())&&
                Vector2.DistanceSquared(cell.ToWorldCoordinates(),owner.Player.Center)<=radius*radius*256;
        }
        bool Matches(string name)=>target==null||string.Equals(name,target,StringComparison.OrdinalIgnoreCase);
        void Pick(Point cell,int type,int distance){found=new(CompanionControlOp.Direct,(int)kind,cell,type);best=distance;}
        var other=owner.Other;
        if(kind==DirectiveKind.Collect){
            foreach(var item in Main.item){
                if(!item.active||item.IsAir||other?.Directive.Selects(item)==true||!Matches(item.Name))continue;
                var cell=item.Center.ToTileCoordinates();
                if(Candidate(cell,out int d)&&CompanionPickup.CanCollect(item,owner.Player,owner,false))Pick(cell,target==null?-1:item.type,d);
            }
            return found;
        }
        for(int x=origin.X-radius;x<=origin.X+radius;x++)for(int y=origin.Y-radius;y<=origin.Y+radius;y++){
            Point cell=new(x,y);
            if(!Candidate(cell,out int d)||!WorldGen.InWorld(x,y,10))continue;
            var tile=Main.tile[cell];
            switch(kind){
                case DirectiveKind.Mine when tile.HasTile&&FieldAssist.AllowedOre(tile.TileType)&&other?.Mining.Busy(cell,true)!=true:
                case DirectiveKind.Tree when tile.HasTile&&other?.Trees.Targets(cell)!=true&&TreeAssist.Mature(cell,out int top)&&!TreeAssist.Protected(owner.Player,cell,top):
                    if(target==null||Matches(Lang.GetMapObjectName(Terraria.Map.MapHelper.TileToLookup(tile.TileType,0))))
                        Pick(cell,tile.TileType,d);
                    break;
                case DirectiveKind.Fish when tile.LiquidAmount>0&&Main.tile[x,y-1].LiquidAmount==0&&CompanionFishing.TrySurface(cell,out _):
                    if(Matches(((LiquidKind)tile.LiquidType).ToString()))Pick(cell,tile.LiquidType,d);
                    break;
            }
        }
        return found;
    }
    enum LiquidKind {Water,Lava,Honey,Shimmer}
    internal static bool StillMatches(DirectiveKind kind,Point cell,int type){
        if(!WorldGen.InWorld(cell.X,cell.Y,10))return false;
        var tile=Main.tile[cell];
        return kind switch {
            DirectiveKind.Mine or DirectiveKind.Tree=>tile.HasTile&&tile.TileType==type,
            DirectiveKind.Fish=>tile.LiquidAmount>0&&tile.LiquidType==type,
            DirectiveKind.Collect=>Main.item.Any(i=>i.active&&!i.IsAir&&(type<0||i.type==type)&&Vector2.DistanceSquared(i.Center,cell.ToWorldCoordinates())<112*112),
            _=>false
        };
    }
}
