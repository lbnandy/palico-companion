using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

public sealed class CompanionLlmDialogue : ModSystem {
    static DialogueSession session;
    static CompanionPlayer listener;
    static string fallback;
    static string language;
    static int catIdentity;
    static long started;
    static CompanionDialogueActions actions;
    static string currentInput;
    static int orderId;
    static DialogueReply orderedReply;
    static long sentAt;
    static DialogueWikiUse wikiUse;
    static DialogueWebUse webUse;
    static CompanionDialogueConfig Config=>ModContent.GetInstance<CompanionDialogueConfig>();
    static DialogueSettings Settings=>new(Config.Endpoint,Config.Model,Config.Thinking.ToString());
    internal static CompanionPlayer ThinkingOwner=>session?.Busy==true&&!session.IsAmbient&&!session.IsSummary&&Available(listener)?listener:null;
    internal static string Text(string key)=>Language.GetTextValue("Mods.PalicoCompanion.Llm."+key);
    public override void Load(){if(!Main.dedServ)session=new(new DialogueClient(diagnostic:failure=>Mod.Logger.Warn("AI reply rejected: "+DialogueClient.Data(failure))));}
    public override void OnWorldUnload()=>Reset();
    public override void Unload(){session?.Dispose();session=null;listener=null;fallback=null;}
    internal static void Reset(){session?.Reset();listener=null;fallback=null;wikiUse=null;webUse=null;actions=null;currentInput=null;orderId=0;orderedReply=null;CompanionWebLookup.Clear();CompanionThinking.Clear();}
    internal static bool Available(CompanionPlayer s)=>!Main.gameMenu&&CompanionExpression.IsLocalListener(s)&&
        s.Player.active&&!s.Player.dead&&s.Enabled&&!s.Stowed&&!s.Vitals.Downed&&s.Cat!=null;
    static DialogueMemory Memory(CompanionPlayer s)=>s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(s).Current;
    static void Print(CompanionPlayer s,string line,string gameEvent=null,bool guide=false,bool reply=false,DialogueItemReference[] items=null,string annotation=null,string sources=null){
        if(items!=null)CompanionSpeechDisplay.ShowGenerated(s,line,guide,reply,items,annotation,sources);
        else if(reply)CompanionSpeechDisplay.ShowReply(s,line,guide);else CompanionSpeechDisplay.Show(s,line,guide);
        if(gameEvent!=null&&Config.Enabled&&CompanionExpression.ChatEnabled(s))Memory(s).Remember("event",gameEvent,line);
    }
    internal static void Forget(CompanionPlayer s){s.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(s).Forget(Main.ActiveWorldFileData.UniqueId);Reset();}

    // Both single-player speech and server-authorized speech arrive here locally.
    // There are no LLM packets, no other players' chat, and no server credentials.
    internal static void Present(CompanionPlayer s,string key,string original) {
        if(!CompanionExpression.IsLocalListener(s))return;
        CompanionDialoguePerception.Event(s,key,original);
        if(CompanionSpeechDisplay.ReadingGuide&&CompanionSpeechContext.Event(key) is not ("OwnerHurt" or "Boss"))return;
        if(session?.Busy==true&&listener!=s)return;
        if(session?.Busy==true&&session.IsAmbient){session.Cancel();fallback=null;}
        bool eligible=SituationalEvent(key);
        if(Config.Enabled&&Config.SituationalLines&&eligible&&Available(s)&&
            DialogueClient.Valid(Settings,out _)&&Start(s,
                CompanionDialoguePrompt.EventInput(),true,key+": "+original,CompanionDialogueContext.Event(key,original))) {
            fallback=original;return;
        }
        Print(s,original,key);
    }
    internal static bool SituationalEvent(string key)=>CompanionSpeechContext.Event(key) is
        "Welcome" or "Pet" or "Rest" or "BossVictory" or "Loot" or "Tree" or "Build" ||
        key is "FishCaughtCrate" or "FishCaughtQuest";
    internal static string Chat(CompanionPlayer s,string input) {
        if(!Config.Enabled)return Text("Disabled");
        if(!Available(s))return Text("NoCat");
        if(!CompanionExpression.ChatEnabled(s))return Text("Muted");
        if(!DialogueClient.Valid(Settings,out _))return Text("Configuration");
        if(string.IsNullOrWhiteSpace(input))return Text("Usage");
        if(input.Trim() is "资料来源" or "参考来源" or "wiki sources")return (CompanionWikiGuide.LastSources+"\n"+CompanionWebLookup.LastSources).Trim() is {Length:>0} sources?sources:Text("NoWikiSources");
        if(input.Length>600)return Text("TooLong");
        if(session?.Busy==true&&session.IsAmbient){session.Cancel();if(fallback!=null)Print(listener,fallback,"authored event");fallback=null;}
        if(!Start(s,input,false))return Text("Busy");
        return null;
    }
    static bool Start(CompanionPlayer s,string input,bool ambient,string eventEvidence=null,object gameEvent=null) {
        if(session==null||orderedReply!=null||session.Busy&&listener!=s)return false;
        session.Bind(Memory(s));
        long now=Environment.TickCount64;
        if(!session.CanStart(ambient,now))return false;
        string lang=Language.ActiveCulture.Name;
        var knowledge=ambient?new KnowledgeAnswer(false,""):CompanionGameKnowledge.Query(s,input);
        var options=!ambient&&Config.ChatActions&&DialogueSession.CanOrder(input)?new CompanionDialogueActions(s):null;
        var context=CompanionDialogueContext.Capture(s,input,knowledge,ambient,gameEvent,options);
        var usage=new DialogueWikiUse();var web=new DialogueWebUse();
        var settings=Settings;string key=Config.Key;
        bool guideHeadings=knowledge.Recommend||(!ambient&&session.IsGuide&&(knowledge.Guide||CompanionWikiGuide.Class(input,null)!="mixed"));
        string snapshot=DialogueClient.Data(context);
        string prompt=CompanionDialoguePrompt.Build(snapshot,knowledge,ambient,ambient?null:DialogueWebSearch.Rules(Config.WebSearch,settings)+"\n"+CompanionWikiGuide.LookupRules(guideHeadings));
        int sendingCat=s.Cat.identity;
        var sendingWorld=Main.ActiveWorldFileData.UniqueId;
        if(!session.Start(settings,key,prompt,input,ambient,now,eventEvidence,knowledge.Guide,CompanionDialoguePrompt.AddressRule(CompanionAddress.Value,ambient),structured:true,
            retrieve:knowledge.Guide&&!knowledge.Recommend&&!knowledge.Manual&&!ambient?CompanionWikiGuide.Prepare(s,input,usage):null,
            guideAnswer:ambient?null:()=>CompanionDialoguePrompt.GuideAnswer(snapshot,lang=="zh-Hans"),
            lookup:ambient?null:CompanionDialogueQueries.Lookup(s,knowledge,usage,web,settings,key,Config.WebSearch),allowActions:options!=null,
            shareStock:(target,token)=>Main.RunOnMainThread(()=>{
                token.ThrowIfCancellationRequested();
                return Available(s)&&s.Cat.identity==sendingCat&&Main.ActiveWorldFileData.UniqueId==sendingWorld?CompanionHandoff.Stock(s,target):null;
            }).WaitAsync(token)))return false;
        wikiUse=usage;webUse=web;actions=options;currentInput=input;
        listener=s;language=lang;catIdentity=s.Cat.identity;started=now;return true;
    }
    static bool OrderOwnerAvailable()=>Config.Enabled&&Config.ChatActions&&Available(listener)&&listener.Cat.identity==catIdentity&&language==Language.ActiveCulture.Name;
    static void ExecuteOrder(DialogueReply reply){
        orderedReply=reply;
        var action=reply.Action;
        if(!OrderOwnerAvailable()||CompanionSession.Closing){
            FinishOrder(false,Text("OrderUnconfirmed"));return;
        }
        if(action.Id=="point"){
            bool found=listener.Discovery.PointTo(listener,action.Target??"last",out string hint);
            FinishOrder(found,hint);return;
        }
        if(CompanionNetwork.Pending){
            FinishOrder(false,CompanionText.Message("CompanionControl.Pending"));return;
        }
        if(action.Id=="give"){
            int type=CompanionHandoff.Resolve(listener,action.Target);

            if(type<=0){
                FinishOrder(false,CompanionHandoff.Message(type<0?"GiveAmbiguous":"GiveMissing"));return;
            }
            if(action.Quantity is not int count){FinishOrder(false,Text("GiveCount"));return;}
            if(CompanionNetwork.Client){
                sentAt=Environment.TickCount64;orderId=CompanionNetwork.RequestHandoff(listener,catIdentity,type,count);
                if(orderId==0)FinishOrder(false,Text("OrderUnconfirmed"));
            }else{
                var outcome=CompanionHandoff.Prepare(listener,catIdentity,type,count,CompanionHandoff.Capacity(listener),out var items,out string message);
                CompanionDelivery.Receive(listener,items,DeliveryDestination.RequestedInventory);
                FinishOrder(outcome.Moved>0,message);
            }
            return;
        }
        var order=actions?.Resolve(action.Id,action.Target);
        if(order==null){FinishOrder(false,CompanionText.Message("CompanionDirective.NoTarget"));return;}
        string binding=catIdentity+"/"+order.TargetType;
        if(CompanionNetwork.Client){
            sentAt=Environment.TickCount64;
            orderId=CompanionNetwork.Control(order.Op,order.Index,order.Cell,binding);
            if(orderId==0)FinishOrder(false,Text("OrderUnconfirmed"));
        }else{
            bool accepted=CompanionControl.Execute(listener,order.Op,order.Index,order.Cell,binding,out var message);
            listener.Report(message);
            FinishOrder(accepted,message);
        }
    }
    internal static void ControlResult(int id,bool accepted,string message){
        if(orderedReply==null||id!=orderId)return;
        if(OrderOwnerAvailable())FinishOrder(accepted,message);else Reset();
    }
    static void FinishOrder(bool accepted,string message){
        var reply=orderedReply;orderedReply=null;orderId=0;
        bool useSpeech=accepted&&reply.Action.Id!="point"&&reply.Action.Id!="give"&&!string.IsNullOrWhiteSpace(reply.Text);
        string line=useSpeech?reply.Text:CompanionCopy.Status(message);
        Print(listener,line,reply:true,items:useSpeech?reply.Items:null);
        string emote=accepted?reply.Emote:null;
        if(accepted)CompanionThinking.React(listener,emote);
        Memory(listener).Remember("chat",currentInput,line,emote,new(reply.Action.Id,accepted,DialogueClient.PlainText(CompanionCopy.Status(message),160),accepted?reply.Portion:null));
    }
    public override void PostUpdateEverything() {
        if(session==null||Main.gameMenu)return;
        using var scope=new CompanionFocus((orderedReply!=null||session.Busy)&&listener!=null?listener.Slot:Main.LocalPlayer.Palico().Slot);
        if(orderedReply!=null){
            if(!OrderOwnerAvailable()){Reset();return;}
            if(Environment.TickCount64-sentAt>15000||!CompanionNetwork.MatchesPending(orderId))
                FinishOrder(false,Text("OrderUnconfirmed"));
            return;
        }
        if(!session.Busy){
            var local=Main.LocalPlayer.Palico();
            if(!Config.Enabled||!Config.RememberConversations||!Available(local)||!CompanionExpression.ChatEnabled(local)||!DialogueClient.Valid(Settings,out _))return;
            session.Bind(Memory(local));
            if(session.StartSummary(Settings,Config.Key,Environment.TickCount64)){
                listener=local;language=Language.ActiveCulture.Name;catIdentity=local.Cat.identity;
            }
            return;
        }
        if(!Config.Enabled||!Available(listener)||language!=Language.ActiveCulture.Name||listener.Cat.identity!=catIdentity||
            !ModContent.GetInstance<CompanionConfig>().Chatter) {Reset();return;}
        // Reject obsolete events before Take commits the spoken reply to memory.
        if(session.IsAmbient&&Environment.TickCount64-started>=8000){session.Cancel();fallback=null;return;}
        if(!session.Take(Environment.TickCount64,out var reply,CompanionDialoguePreferences.Apply,CompanionAddress.Current))return;
        if(session.IsSummary)return;
        if(reply.Success&&reply.Action!=null){
            ExecuteOrder(reply);
            return;
        }
        if(reply.Success) {
            // A long pause must not turn an old event into a new line on resume.
            if(!session.IsAmbient||Environment.TickCount64-started<8000){
                Print(listener,reply.Text,guide:session.IsGuide,reply:!session.IsAmbient,items:reply.Items,
                    annotation:wikiUse?.Stale==true?Text("StaleWiki"):null,sources:CompanionWebLookup.Sources(webUse?.Result));
                if(!session.IsAmbient){
                    if(actions!=null)listener.Discovery.MarkSpokenDirections(listener,currentInput,reply.Text);
                    CompanionThinking.React(listener,reply.Emote);
                }
            }
        } else if(session.IsAmbient) {
            if(fallback!=null&&Environment.TickCount64-started<8000)Print(listener,fallback,"authored event");
        } else Main.NewText(Text(reply.Error),Color.SandyBrown);
        fallback=null;
    }
}

public sealed class CompanionChatCommand : ModCommand {
    public override string Command=>"palicochat";
    public override CommandType Type=>CommandType.Chat;
    public override string Usage=>CompanionLlmDialogue.Text("Usage");
    public override string Description=>CompanionLlmDialogue.Text("Description");
    public override void Action(CommandCaller caller,string input,string[] args) {
        if(Main.dedServ||caller.Player.whoAmI!=Main.myPlayer)return;
        string message=string.Join(" ",args);
        var state=caller.Player.Palico();
        if(message=="/clear") {CompanionLlmDialogue.Forget(state);caller.Reply(CompanionLlmDialogue.Text("Cleared"));return;}
        if(message=="/memory"){
            var memory=caller.Player.GetModPlayer<CompanionDialogueMemoryPlayer>().For(state).Current;
            caller.Reply(CompanionLlmDialogue.Text("Memory")+" "+(memory.Summary.Length>0?memory.Summary:CompanionLlmDialogue.Text("NoSummary")));
            return;
        }
        string error=CompanionLlmDialogue.Chat(state,message);
        if(error!=null)caller.Reply(error);
    }
}
