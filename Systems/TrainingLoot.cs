using System;
using System.Linq;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
namespace PalicoCompanion.Systems;

public sealed class TrainingLootSnapshot:GlobalNPC {
    public override bool InstancePerEntity=>true;
    List<(int Provider,int Tier)> eligible;
    internal bool BagHandled;
    internal List<(int Provider,int Tier)> Snapshot(NPC npc){
        if(eligible!=null)return eligible;
        eligible=new();
        // Native companion damage credits its real owner before loot is rolled.
        // Participation, not distance or the final killing blow, grants the bonus.
        for(int i=0;i<Main.maxPlayers;i++){
            if(!npc.playerInteraction[i])continue;
            var p=CompanionRoster.Owner(i);
            if(p.active&&!p.dead&&CompanionTraining.WorkProvider(p,8) is {} s)
                eligible.Add((s.RosterIndex,s.Training.Tier));
        }
        return eligible;
    }
}
public sealed class TrainingLoot:GlobalItem {
    // Boss rewards are crafting materials only; bags, equipment, trophies and
    // rare world keys are never repeated. Actual registered bag rules supply
    // the material quantities and their conditions, not a parallel loot table.
    internal static readonly HashSet<int> BossMaterials=[ItemID.Gel,ItemID.DemoniteOre,ItemID.CrimtaneOre,ItemID.ShadowScale,ItemID.TissueSample,ItemID.BeeWax,ItemID.HallowedBar,ItemID.SoulofMight,ItemID.SoulofSight,ItemID.SoulofFright,ItemID.LunarOre];
    internal static int Bonus(int stack,float rate){float expected=stack*rate;return (int)expected+(Main.rand.NextFloat()<expected-(int)expected?1:0);}
    public override void OnSpawn(Item item,IEntitySource source){
        if(CompanionNetwork.Client||source is not EntitySource_Loot loot||loot.Entity is not NPC npc||npc.friendly||npc.SpawnedFromStatue)return;
        var snapshot=npc.GetGlobalNPC<TrainingLootSnapshot>();var eligible=snapshot.Snapshot(npc);if(eligible.Count==0)return;
        if(ItemID.Sets.BossBag[item.type]){
            if(snapshot.BagHandled)return;snapshot.BagHandled=true;
            var rates=new List<DropRateInfo>();foreach(var rule in Main.ItemDropsDB.GetRulesForItemID(item.type))rule.ReportDroprates(rates,new DropRateInfoChainFeed(1));
            foreach(var e in eligible){
                if(CompanionRoster.Resolve(e.Provider) is not {} provider)continue;
                var info=new DropAttemptInfo{player=provider.Player,item=item.type,npc=npc,IsExpertMode=Main.expertMode,IsMasterMode=Main.masterMode,rng=Main.rand};
                foreach(var rate in rates.Where(r=>BossMaterials.Contains(r.itemId))){if(rate.conditions!=null&&rate.conditions.Any(c=>!c.CanDrop(info)))continue;if(Main.rand.NextFloat()>=rate.dropRate)continue;int amount=Bonus(Main.rand.Next(rate.stackMin,rate.stackMax+1),TrainingTiers.At(e.Tier).BossLoot/100f);if(amount>0)Spawn(npc,rate.itemId,amount,provider,true);}
            }return;
        }
        if(item.type is ItemID.JungleKey or ItemID.CorruptionKey or ItemID.CrimsonKey or ItemID.HallowedKey or ItemID.FrozenKey or ItemID.DungeonDesertKey)return;
        if(item.type is ItemID.CopperCoin or ItemID.SilverCoin or ItemID.GoldCoin or ItemID.PlatinumCoin or ItemID.Heart or ItemID.Star||item.maxStack<=1||!npc.boss&&item.rare>=ItemRarityID.Cyan)return;
        var best=eligible.MaxBy(e=>e.Tier);int tier=best.Tier,bonus;
        bool boss=npc.boss||npc.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail||npc.realLife>=0&&Main.npc[npc.realLife].boss;
        if(boss){if(!BossMaterials.Contains(item.type))return;bonus=Bonus(item.stack,TrainingTiers.At(tier).BossLoot/100f);}
        else bonus=Main.rand.NextFloat()<TrainingTiers.At(tier).Loot/100f?1:0;
        if(bonus>0&&CompanionRoster.Resolve(best.Provider) is {} winner)Spawn(npc,item.type,bonus,winner,false);
    }
    static void Spawn(NPC npc,int type,int count,CompanionPlayer provider,bool instanced){
        int n=Item.NewItem(new EntitySource_Misc("PalicoPlunder"),npc.Hitbox,type,count,noBroadcast:instanced);
        if(n>=Main.maxItems)return;
        using var focus=provider.Focus();
        TrainingWorkFeedback.Trigger(provider,8);
        if(provider.Cat is {} cat)provider.Expression.TrySay(provider,cat,"Loot",Terraria.GameContent.UI.EmoteID.EmoteHappiness,
            context:CompanionText.MessageFull(Lang.GetItemName(type).Key)+" ×"+count,variant:"Plunder");
        if(!instanced)return;
        int owner=provider.Player.whoAmI;
        Main.timeItemSlotCannotBeReusedFor[n]=54000;
        Main.item[n].playerIndexTheItemIsReservedFor=owner;
        if(CompanionNetwork.Server){NetMessage.SendData(MessageID.InstancedItem,owner,-1,null,n);Main.item[n].active=false;}
    }
}
