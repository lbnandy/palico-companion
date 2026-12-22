using System.Linq;
using System.Text.Json.Nodes;
using Terraria.Localization;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

internal static class CompanionDialogueContext {
    internal static object Event(string key,string cue)=>new{
        kind=CompanionSpeechContext.Event(key),cue,
        scope="Authoritative event cue; wording may include character reactions. It does not record attack sequences, used weapons or individual contributions."
    };
    internal static object Capture(CompanionPlayer s,string input,KnowledgeAnswer knowledge,bool ambient,object gameEvent,CompanionDialogueActions actions=null){
        var memory=s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(s).Current;
        var scene=JsonNode.Parse(DialogueClient.Data(CompanionDialoguePerception.Snapshot(s,knowledge.Guide))).AsObject();
        // Equipment has one owner and one location. A current held item is not
        // evidence of which weapon was used during a past encounter.
        scene["owner"].AsObject().Remove("held");
        scene["companion"].AsObject().Remove("weapon");
        var armor=scene["equipment"]?.DeepClone();scene.Remove("equipment");
        return new{
            language=Language.ActiveCulture.Name,scene,
            participants=ambient?null:new{
                owner=new{role="player, the person you are speaking to",held=CompanionInventoryKnowledge.Held(s),equipment=armor},
                companion=new{role="you, the Palico",equipment=CompanionDialogueManual.Equipment(s,false)}
            },
            currentEvent=gameEvent,chatActions=actions?.Snapshot(),lastGameAction=ambient?null:memory.RecentOrder,
            adventures=s.Dialogue.Memories.DialogueContext(input),
            observed=memory.Observations(input).Where(o=>!ambient||o.Event!="companionEquipment").ToArray(),
            experiences=memory.Recall(input,ambient?DialogueClient.Data(gameEvent):CompanionDialoguePerception.Encounter(s)),
            previousReaction=memory.PreviousReaction,
            local=ambient?null:CompanionDialogueQueries.Read(s,input),
            referent=ambient?null:CompanionGameKnowledge.Referent(s,input)
        };
    }
}
