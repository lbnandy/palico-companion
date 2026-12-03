using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PalicoCompanion.Systems.Dialogue;

internal sealed record DialoguePortion(int PlannedQuantity,long? AvailableBefore=null,long? PlayerHadBefore=null,string Choice=null){
    public string Basis=>AvailableBefore switch {
        null=>"explicit count in the request",1=>"only one transferable unit",
        _=>Choice switch {
            "outing"=>"I estimated a portion for the next outing",
            "more"=>"I increased the previous helping",
            "requested"=>"I followed the amount or proportion requested",
            "topup"=>"I topped up what the player already carried",
            _=>"I chose the portion from the request and inventories; no more specific reason was recorded"
        }
    };
}
internal sealed record DialogueOrderOutcome(string Id,bool Accepted,string Result,DialoguePortion Portion=null);
internal sealed record DialogueTurn(string Kind,string Input,string Reply,long At,string Emote=null,DialogueOrderOutcome Outcome=null);
internal sealed record DialogueObservation(string Event,string Detail,long At);
internal sealed record DialogueMemoryData(string Summary,DialogueTurn[] Recent,string[] Pending,DialogueObservation[] Observations=null,DialogueObservation[] Experiences=null);

// Conversation evidence, not gameplay truth. Shared by manual and ambient
// speech; deterministic local retrieval needs no embedding or per-turn LLM call.
internal sealed class DialogueMemory {
    internal const int RecentLimit=16,HistoryBudget=900,SummaryLimit=600,SummaryInterval=6;
    readonly List<DialogueTurn> recent=new();
    readonly List<string> pending=new();
    readonly List<DialogueObservation> observations=new();
    readonly List<DialogueObservation> experiences=new();
    public IReadOnlyList<DialogueTurn> Recent=>recent;
    public string Summary {get;private set;}="";
    public int Revision {get;private set;}
    public bool NeedsSummary=>pending.Count>=SummaryInterval;
    public DialogueOrderOutcome RecentOrder=>recent.TakeLast(4).LastOrDefault(t=>t.Outcome!=null&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-t.At<=300)?.Outcome;
    public DialogueOrderOutcome RecentHandoff=>recent.LastOrDefault(t=>t.Outcome is {Id:"give",Accepted:true}&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-t.At<=300)?.Outcome;
    public void Remember(string kind,string input,string reply,string emote=null,DialogueOrderOutcome outcome=null){
        input=DialogueClient.PlainText(input,600);reply=DialogueClient.PlainText(reply,640);
        if(reply.Length==0)return;
        kind=kind=="chat"?"chat":"event";
        if(kind=="event"&&recent.LastOrDefault() is {} previous&&previous.Kind==kind&&previous.Reply==reply)return;
        recent.Add(new(kind,input,reply,DateTimeOffset.UtcNow.ToUnixTimeSeconds(),Emotion(emote),outcome));
        if(recent.Count>RecentLimit)recent.RemoveAt(0);
        if(kind=="chat"){
            // Summarize only player statements. Generated speech cannot promote
            // itself into a new player preference or shared gameplay achievement.
            pending.Add(input);if(pending.Count>12)pending.RemoveAt(0);Revision++;
        }
    }
    public void Clear(){recent.Clear();pending.Clear();observations.Clear();experiences.Clear();Summary="";Revision++;}
    public void Experience(string kind,string detail){
        detail=DialogueClient.PlainText(detail,240);if(detail.Length==0)return;
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(experiences.Any(o=>o.Event==kind&&o.Detail==detail&&now-o.At<15))return;
        experiences.Add(new(DialogueClient.PlainText(kind,32),detail,now));
        if(experiences.Count>32){
            // Retire the oldest entry from the most represented event kind.
            // Neither repeated victories nor finds can crowd out every other experience.
            var crowded=experiences.GroupBy(o=>o.Event).OrderByDescending(g=>g.Count()).ThenBy(g=>Importance(g.First())).First();
            experiences.Remove(crowded.OrderBy(o=>o.At).First());
        }
    }
    static int Importance(DialogueObservation o)=>o.Event=="victory"?3:o.Event is "ownerDeath" or "companionDowned"?2:1;
    static string Emotion(string value)=>value is "happy" or "sad" or "confused" or "alert" or "sleepy" or "love"?value:null;
    // A previous expression is conversational context, not a persistent mood meter.
    public string PreviousReaction=>recent.LastOrDefault() is {} last&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-last.At<=120?Emotion(last.Emote):null;
    public DialogueObservation[] Experiences(string query)=>Recall(query,null);
    public DialogueObservation[] Recall(string query,string situation){
        bool Has(params string[] words)=>words.Any(w=>(query??"").Contains(w,StringComparison.OrdinalIgnoreCase));
        string topic=Has("打败","打过","刚才打","Boss","defeat","fight","fought")?"victory":
            Has("倒下","死了","死亡","died","death","downed")?"Down":
            Has("发现","找到","found","discover")?"discovery":null;
        bool Matches(DialogueObservation o)=>topic=="Down"?o.Event is "ownerDeath" or "companionDowned":o.Event==topic;
        string followup=Has("那次","上次","还记得","又来","再来","那时候","that time","last time","remember","again")?recent.LastOrDefault(t=>t.Kind=="chat")?.Input:null;
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return experiences.Select(o=>(Memory:o,Score:Relevance(query,o.Detail)*10+(topic!=null&&Matches(o)?20:0)+
                Relevance(situation,o.Detail)*3+Relevance(followup,o.Detail)*3+(now-o.At<=120?2:0)))
            .Where(x=>x.Score>0).OrderByDescending(x=>x.Score).ThenByDescending(x=>Importance(x.Memory)).ThenByDescending(x=>x.Memory.At)
            .Take(4).Select(x=>x.Memory).OrderBy(o=>o.At).ToArray();
    }
    public void Observe(string kind,string detail){
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();detail=DialogueClient.PlainText(detail,180);
        if(detail.Length==0||observations.Any(o=>o.Event==kind&&o.Detail==detail&&now-o.At<15))return;
        if(kind=="activity")observations.RemoveAll(o=>o.Event==kind);
        observations.Add(new(DialogueClient.PlainText(kind,32),detail,now));if(observations.Count>16)observations.RemoveAt(0);
    }
    public DialogueObservation[] Observations(string query)=>observations.Select((o,i)=>(o,i))
        .OrderByDescending(x=>Relevance(query,x.o.Detail)*10+(x.i>=observations.Count-3?5:0)).ThenByDescending(x=>x.i)
        .Take(4).OrderBy(x=>x.i).Select(x=>x.o).ToArray();
    public bool ApplySummary(string text,int revision){
        if(revision!=Revision||string.IsNullOrWhiteSpace(text))return false;
        Summary=DialogueClient.PlainText(text,SummaryLimit);pending.Clear();Revision++;return true;
    }
    public string[] SummaryEvidence()=>pending.ToArray();
    public DialogueMemoryData Export()=>new(Summary,recent.ToArray(),pending.ToArray(),observations.ToArray(),experiences.ToArray());
    public void Import(DialogueMemoryData data){
        Clear();if(data==null)return;
        Summary=DialogueClient.PlainText(data.Summary,SummaryLimit);
        foreach(var turn in (data.Recent??Array.Empty<DialogueTurn>()).TakeLast(RecentLimit)){
            if(turn==null||turn.Kind is not ("chat" or "event"))continue;
            string reply=DialogueClient.PlainText(turn.Reply,640);if(reply.Length==0)continue;
            recent.Add(new(turn.Kind,DialogueClient.PlainText(turn.Input,600),reply,Math.Clamp(turn.At,0,DateTimeOffset.UtcNow.ToUnixTimeSeconds()),Emotion(turn.Emote),turn.Outcome is {} o?new(DialogueClient.PlainText(o.Id,64),o.Accepted,DialogueClient.PlainText(o.Result,160),o.Id=="give"&&o.Accepted&&o.Portion is {PlannedQuantity:>0} portion?portion with{Choice=portion.Choice is "outing" or "more" or "requested" or "topup"?portion.Choice:null}:null):null));
        }
        foreach(string value in (data.Pending??Array.Empty<string>()).TakeLast(12)){
            string text=DialogueClient.PlainText(value,600);if(text.Length>0)pending.Add(text);
        }
        foreach(var o in (data.Observations??Array.Empty<DialogueObservation>()).TakeLast(16))
            if(o!=null)observations.Add(new(DialogueClient.PlainText(o.Event,32),DialogueClient.PlainText(o.Detail,180),Math.Clamp(o.At,0,DateTimeOffset.UtcNow.ToUnixTimeSeconds())));
        foreach(var o in (data.Experiences??Array.Empty<DialogueObservation>()).TakeLast(32))
            if(o!=null)experiences.Add(new(DialogueClient.PlainText(o.Event,32),DialogueClient.PlainText(o.Detail,240),Math.Clamp(o.At,0,DateTimeOffset.UtcNow.ToUnixTimeSeconds())));
    }
    internal static int Relevance(string query,string text){
        if(string.IsNullOrWhiteSpace(query)||string.IsNullOrWhiteSpace(text))return 0;
        var terms=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(Match m in Regex.Matches(query,@"[\p{L}\p{N}]+")){
            if(m.Value.Any(c=>c>=0x3400&&c<=0x9fff)){
                for(int i=0;i<m.Value.Length-1;i++)terms.Add(m.Value.Substring(i,2));
            }else if(m.Value.Length>=3)terms.Add(m.Value);
        }
        return terms.Count(word=>text.Contains(word,StringComparison.OrdinalIgnoreCase));
    }
    public IEnumerable<DialogueMessage> History(string query){
        // Prefer the latest three turns, plus one relevant older turn, then put
        // selected evidence back in chronological order. Cap serialized content.
        int count=recent.Count;var indexes=Enumerable.Range(Math.Max(0,count-3),Math.Min(3,count)).Reverse().ToList();
        var older=Enumerable.Range(0,Math.Max(0,count-3)).Select(i=>(i,score:Relevance(query,recent[i].Input+" "+recent[i].Reply)))
            .Where(x=>x.score>0).OrderByDescending(x=>x.score).ThenByDescending(x=>x.i).FirstOrDefault((i:-1,score:0));
        if(older.i>=0)indexes.Insert(Math.Min(1,indexes.Count),older.i);
        var selected=new List<(int Index,DialogueMessage[] Messages)>();int left=HistoryBudget;
        foreach(int index in indexes){
            var turn=recent[index];string prefix=turn.Kind=="event"?"Game event, not player speech: ":"";
            string reply=DialogueClient.PlainText(turn.Reply,240);
            int inputLimit=Math.Min(320,Math.Max(0,left-prefix.Length-reply.Length));
            if(inputLimit<20)continue;
            string input=prefix+DialogueClient.PlainText(turn.Input,inputLimit);
            var exchange=new List<DialogueMessage>{new("user",input),new("assistant",reply)};
            if(turn.Outcome is {Id:"give",Accepted:true,Portion:not null} receipt)
                exchange.Add(new("system","Confirmed handoff for "+DialogueClient.Data(input)+": "+DialogueClient.Data(receipt)));
            selected.Add((index,exchange.ToArray()));
            left-=input.Length+reply.Length;
        }
        return selected.OrderBy(x=>x.Index).SelectMany(x=>x.Messages).ToArray();
    }
}
