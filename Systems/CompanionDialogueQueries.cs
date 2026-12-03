using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

internal static class CompanionDialogueQueries {
    internal static bool Locations(string q)=>CompanionGameKnowledge.Has(q,"你发现","刚发现","刚才发现","发现的","你找到","you found","discovered","marked")||
        CompanionGameKnowledge.Has(q,"在哪","哪边","位置","标记","where","location","mark")&&CompanionGameKnowledge.Has(q,"箱","水晶","生命果","花苞","被绑","chest","crystal","life fruit","bulb","bound","矿","ore","vein");
    internal static bool Tasks(string q)=>CompanionGameKnowledge.Has(q,"任务","渔夫","今天钓","任务鱼","quest","angler","task");
    internal static bool Status(string q)=>CompanionGameKnowledge.Has(q,"增益","减益","中毒","掉血","buff","debuff","losing health","附近的人","附近npc","商人来了","town npc");
    internal static object Read(CompanionPlayer s,string query){
        bool tasks=Tasks(query),status=Status(query);int quest=Main.anglerQuest;
        if(!tasks&&!status&&!Locations(query))return null;
        int fish=quest>=0&&quest<Main.anglerQuestItemNetIDs.Length?Main.anglerQuestItemNetIDs[quest]:0;
        var p=s.Player;
        return new{
            discoveries=Locations(query)?s.Discovery.DialogueLocations(s,query):null,
            discoveryScope="Only previously discovered locations in this world; no chest contents, no new map reveal. Unknown location is not proof none exists.",
            angler=tasks?new{fish=fish>0?Lang.GetItemNameValue(fish):null,completedToday=Main.anglerQuestFinished,
                totalCompleted=p.anglerQuestsFinished,anglerPresent=NPC.AnyNPCs(NPCID.Angler),scope="Current native quest state for this player, not a quest accepted through dialogue"}:null,
            work=tasks?new{activity=CompanionCopy.Status(s.Status),workMode=s.WorkMode.ToString(),fishingMode=s.FishingMode.ToString(),
                paused=s.Paused,stowed=s.Stowed,stationed=s.Stationed}:null,
            ownerEffects=status?p.buffType.Select((id,i)=>new{id,index=i}).Where(v=>v.id>0).Select(v=>new{
                name=Lang.GetBuffName(v.id),description=DialogueClient.PlainText(Lang.GetBuffDescription(v.id),180),
                debuff=Main.debuff[v.id],remainingSeconds=p.buffTime[v.index]/60}).Take(12).ToArray():null,
            nearbyResidents=status?Main.npc.Where(n=>n.active&&n.townNPC&&Microsoft.Xna.Framework.Vector2.DistanceSquared(n.Center,p.Center)<1200*1200)
                .Take(8).Select(n=>new{name=n.FullName,homeless=n.homeless}).ToArray():null
        };
    }
    // Called from the HTTP worker; all game facts and Wiki plans are captured on
    // the game thread, then only immutable strings are used by network workers.
    internal static Func<DialogueLookup,CancellationToken,Task<string>> Lookup(CompanionPlayer s,KnowledgeAnswer initial,DialogueWikiUse usage=null,DialogueWebUse web=null,DialogueSettings settings=null,string key=null,bool allowWeb=false){
        var world=Main.ActiveWorldFileData.UniqueId;int cat=s.Cat.identity;string language=Language.ActiveCulture.Name;
        return async (request,token)=>{
            string query=request.Query;
            if(DialogueWebSearch.Query(query) is {} search)return await CompanionWebLookup.Lookup(settings,key,search,allowWeb,web,token).ConfigureAwait(false);
            var ready=new TaskCompletionSource<(string Facts,Func<CancellationToken,Task<string>> Wiki)>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration=token.Register(()=>ready.TrySetCanceled(token));
            Main.QueueMainThreadAction(()=>{
                if(token.IsCancellationRequested)return;
                if(Main.gameMenu||world!=Main.ActiveWorldFileData.UniqueId||language!=Language.ActiveCulture.Name||!CompanionLlmDialogue.Available(s)||s.Cat.identity!=cat){ready.TrySetCanceled();return;}
                try{
                    var knowledge=CompanionGameKnowledge.Query(s,query);
                    string facts=DialogueClient.Data(new{requestedScenario=request,game=knowledge.Data,local=Read(s,query),
                        inventory=CompanionInventoryKnowledge.Read(s),selfEquipment=CompanionDialogueManual.Equipment(s,knowledge.Manual),
                        note="Read-only lookup; no gameplay action occurred. Unknown facts require uncertainty."});
                    // A short follow-up can first reveal its guide topic during lookup.
                    if(knowledge.Guide&&!knowledge.Manual&&(!initial.Guide||initial.Manual))facts+="\n"+CompanionDialoguePrompt.GuideRules;
                    if(!initial.Recommend&&(knowledge.Recommend||request.DamageClass!=null||request.Stage!=null))facts+="\n"+CompanionDialoguePrompt.EquipmentRules;
                    ready.TrySetResult((facts,knowledge.Manual?null:CompanionWikiGuide.Prepare(s,query,usage,request)));
                }catch(Exception){ready.TrySetResult(("Lookup unavailable; do not invent missing facts.",null));}
            });
            var captured=await ready.Task.ConfigureAwait(false);
            string wiki=captured.Wiki==null?null:await captured.Wiki(token).ConfigureAwait(false);
            return captured.Facts+(wiki==null?"":"\nWiki evidence: "+wiki);
        };
    }
}
