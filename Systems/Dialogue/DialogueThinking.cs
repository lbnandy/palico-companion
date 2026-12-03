using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PalicoCompanion.Systems.Dialogue;

// Capabilities belong to a provider AND model. In particular a hosted DeepSeek
// does not necessarily accept the official API's effort levels or parameters.
internal sealed record ThinkingProfile(string[] Levels,string Default,string Protocol);
internal static class DialogueThinking {
    static readonly ConcurrentDictionary<string,ThinkingProfile> discovered=new();
    internal static int Revision;
    static readonly string[] ordered={"Off","Minimal","Low","Medium","High","XHigh","Max"};
    // Model discovery already makes this request. Reuse advertised capabilities
    // without another HTTP call or guessing a routed model's upstream settings.
    internal static void Discover(string endpoint,JsonElement model){
        if(DialogueProviders.Identify(endpoint)!="OpenRouter"||!model.TryGetProperty("id",out var id)||id.ValueKind!=JsonValueKind.String||
            !model.TryGetProperty("reasoning",out var reasoning)||reasoning.ValueKind!=JsonValueKind.Object||
            !reasoning.TryGetProperty("supported_efforts",out var efforts)||efforts.ValueKind!=JsonValueKind.Array)return;
        if(string.IsNullOrWhiteSpace(id.GetString())||id.GetString().Length>128)return;
        var supported=efforts.EnumerateArray().Where(e=>e.ValueKind==JsonValueKind.String).Select(e=>e.GetString()).ToArray();
        bool mandatory=reasoning.TryGetProperty("mandatory",out var required)&&required.ValueKind==JsonValueKind.True;
        var levels=ordered.Where(l=>supported.Contains(l=="Off"?"none":l.ToLowerInvariant())&&(!mandatory||l!="Off")).ToArray();
        if(levels.Length==0)return;
        var baseline=For("OpenRouter",id.GetString().ToLowerInvariant());
        string preferred=baseline!=null&&levels.Contains(baseline.Default)?baseline.Default:levels.Contains("Low")?"Low":levels[0];
        discovered["OpenRouter/"+id.GetString().ToLowerInvariant()]=new(levels,preferred,"router");
        System.Threading.Interlocked.Increment(ref Revision);
    }
    static ThinkingProfile Profile(string levels,string mode,string protocol)=>new(levels.Split(','),mode,protocol);
    static bool Model(string model,string name)=>model==name||Regex.IsMatch(model,"^"+Regex.Escape(name)+@"-\d{4}-?\d{2}-?\d{2}$");
    internal static ThinkingProfile Get(string endpoint,string model)=>For(DialogueProviders.Identify(endpoint),(model??"").Trim().ToLowerInvariant());
    static ThinkingProfile For(string provider,string m){
        if(discovered.TryGetValue(provider+"/"+m,out var known))return known;
        if(provider=="OpenRouter"){
            if(m is "deepseek/deepseek-v4-flash" or "deepseek/deepseek-v4-pro")return Profile("Off,High,XHigh","Off","router");
            if(m=="anthropic/claude-sonnet-4.6")return Profile("Off,Low,Medium,High,Max","Low","router");
            int slash=m.IndexOf('/');if(slash<0)return null;
            string origin=m[..slash] switch{"openai"=>"OpenAI","anthropic"=>"Claude","google"=>"Gemini",_=>null};
            var profile=origin==null?null:For(origin,m[(slash+1)..].Replace(":free","").Replace("4.6","4-6").Replace("4.7","4-7"));
            // Router reasoning.effort=none is not accepted for Claude.
            return profile==null?null:profile with{Protocol="router",Levels=origin=="Claude"?profile.Levels.Where(l=>l!="Off").ToArray():profile.Levels};
        }
        if(provider=="DeepSeek"){
            if(m is "deepseek-flash" or "deepseek-v4-pro"||m.StartsWith("deepseek-v4.1-flash"))return Profile("Off,Low,High,Max","Low","deepseek");
            if(m is "deepseek-chat" or "deepseek-reasoner")return Profile("Off,High","Off","deepseek-toggle");
        }
        if(provider=="OpenAI"){
            if(new[]{"gpt-5.2","gpt-5.4","gpt-5.4-mini","gpt-5.4-nano","gpt-5.5"}.Any(n=>Model(m,n)))return Profile("Off,Low,Medium,High,XHigh","Low","effort");
            if(Model(m,"gpt-5.1"))return Profile("Off,Low,Medium,High","Low","effort");
            if(new[]{"gpt-5","gpt-5-mini","gpt-5-nano"}.Any(n=>Model(m,n)))return Profile("Minimal,Low,Medium,High",m.Contains("mini")||m.Contains("nano")?"Medium":"Low","effort");
            if(new[]{"o3","o3-mini","o4-mini"}.Any(n=>Model(m,n)))return Profile("Low,Medium,High","Low","effort");
            if(new[]{"gpt-6-astra","gpt-6.1-sol"}.Any(n=>Model(m,n)))return Profile("Low,Medium,High","Medium","effort");
        }
        if(provider=="Qwen"){
            if(Model(m,"qwen4-max"))return Profile("Off,Low,High,XHigh","Low","qwen");
            if(new[]{"qwen3.8-max","qwen3.8-flash","qwen3.8-27b","qwen3.8-2.4t-a95b"}.Any(n=>m==n||m==n+"-0902"))return Profile("Off,Low,Medium,XHigh","Low","qwen");
        }
        if(provider=="Doubao"&&Regex.IsMatch(m,@"^doubao-seed-(2-[01]-(pro|lite|mini|turbo|code-preview)-\d{6}|evolving)$"))return Profile("Off,Low,Medium,High","Low","doubao");
        if(provider=="Gemini"){
            if(m.StartsWith("gemini-2.5-flash"))return Profile("Off,Low,Medium,High","Low","effort");
            if(m.StartsWith("gemini-2.5-pro")||m.StartsWith("gemini-3.1-pro"))return Profile("Low,Medium,High","Low","effort");
            if(m.StartsWith("gemini-3-pro"))return Profile("Low,High","Low","effort");
            if(m.StartsWith("gemini-3-flash")||m.StartsWith("gemini-3.1-flash-lite"))return Profile("Minimal,Low,Medium,High","Low","effort");
            if(m=="gemini-4-hydrogen")return Profile("Low,Medium,High,XHigh","Low","effort");
        }
        if(provider=="Claude"){
            if(m=="claude-sonnet-5-5")return Profile("Low,Medium,High","Low","claude");
            if(m=="claude-haiku-5-5")return Profile("Off,Low,Medium,High","Medium","claude");
            if(m=="claude-sonnet-4-6")return Profile("Off,Low,Medium,High","Low","claude");
            if(m=="claude-opus-4-6")return Profile("Off,Low,Medium,High,Max","Medium","claude");
            if(m is "claude-opus-4-7" or "claude-opus-4-8" or "claude-opus-5")return Profile("Off,Low,Medium,High,XHigh,Max","Medium","claude");
            if(m is "claude-opus-5-5" or "claude-fable-5-1" or "claude-fable-5-2" or "claude-mythos-5-1" or "claude-mythos-5-2")return Profile("Low,Medium,High","Medium","claude");
        }
        if(provider=="SiliconFlow"){
            if(m is "deepseek-ai/deepseek-v4-flash" or "pro/deepseek-ai/deepseek-v4")return Profile("Off,High,Max","Off","silicon");
            if(m=="pro/zai-org/glm-5.2")return Profile("High,Max","High","silicon");
        }
        return null;
    }
    internal static string Resolve(ThinkingProfile profile,string requested){
        if(profile==null)return null;
        if(requested=="Fast")return profile.Levels[0];
        if(requested=="Deep")requested="High";
        return profile.Levels.Contains(requested)?requested:profile.Default;
    }
    internal static string Effective(DialogueSettings settings)=>Resolve(Get(settings.Endpoint,settings.Model),settings.Thinking);
    internal static bool Enabled(DialogueSettings settings)=>Effective(settings) is string level&&level!="Off";
    internal static int Budget(string level)=>level switch{"Minimal" or "Low"=>8192,"Medium"=>16384,_=>32768};
    internal static void Configure(string provider,string model,Dictionary<string,object> body,string mode){
        var profile=For(provider,(model??"").Trim().ToLowerInvariant());
        if(profile==null){
            // Retain the existing connection defaults where no selectable effort
            // is known. Never add effort overrides to arbitrary compatible URLs.
            if(provider=="Qwen"&&model.StartsWith("qwen",StringComparison.OrdinalIgnoreCase))body["enable_thinking"]=false;
            if(provider is "Doubao" or "DeepSeek")body["thinking"]=new{type="disabled"};
            if(provider=="SiliconFlow")body["enable_thinking"]=false;
            if(provider=="Gemini"){body["reasoning_effort"]="low";body["max_tokens"]=Math.Max((int)body["max_tokens"],2048);}
            return;
        }
        string level=Resolve(profile,mode),effort=level=="Off"?"none":level.ToLowerInvariant();bool on=level!="Off";
        switch(profile.Protocol){
            case "deepseek":case "deepseek-toggle":
                body["thinking"]=new{type=on?"enabled":"disabled"};
                if(on&&profile.Protocol=="deepseek")body["reasoning_effort"]=effort;
                break;
            case "qwen":body["enable_thinking"]=on;if(on)body["reasoning_effort"]=effort;break;
            case "doubao":body["thinking"]=new{type=on?"enabled":"disabled"};body["reasoning_effort"]=on?effort:"minimal";break;
            case "silicon":body["enable_thinking"]=on;if(on)body["reasoning_effort"]=effort;break;
            case "router":body["reasoning"]=new{effort};break;
            case "claude":
                body["thinking"]=new{type=on?"adaptive":"disabled"};
                // Preserve the structured-output format already in output_config.
                var output=body.TryGetValue("output_config",out var existing)?JsonSerializer.SerializeToNode(existing).AsObject():new JsonObject();
                if(on)output["effort"]=effort;body["output_config"]=output;break;
            default:body["reasoning_effort"]=effort;break;
        }
        if(!on)return;
        if(profile.Protocol=="silicon")return; // This API's max_tokens excludes reasoning.
        string budget=body.ContainsKey("max_completion_tokens")?"max_completion_tokens":"max_tokens";
        body[budget]=Math.Max((int)body[budget],Budget(level));
    }
}
