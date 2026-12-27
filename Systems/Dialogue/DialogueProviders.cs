using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;

namespace PalicoCompanion.Systems.Dialogue;

internal sealed record DialogueProvider(string Id,string Endpoint);
// Presets select an address, not a model or a second configuration system.
// Keep protocol differences here; arbitrary compatible endpoints retain defaults.
internal static class DialogueProviders {
    internal static readonly DialogueProvider[] Presets={
        new("OpenAI","https://api.openai.com/v1/chat/completions"),
        new("DeepSeek","https://api.deepseek.com/chat/completions"),
        new("Qwen","https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions"),
        new("Doubao","https://ark.cn-beijing.volces.com/api/v3/chat/completions"),
        new("Gemini","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions"),
        new("Claude","https://api.anthropic.com/v1/messages"),
        new("SiliconFlow","https://api.siliconflow.cn/v1/chat/completions"),
        new("OpenRouter","https://openrouter.ai/api/v1/chat/completions"),
        new("Local","http://127.0.0.1:1234/v1/chat/completions"),new("Custom",null)
    };
    // The local preset targets LM Studio. Other local servers commonly use JSON mode.
    static readonly int localPort=new Uri(Presets.Single(p=>p.Id=="Local").Endpoint).Port;
    internal static bool PrefersSchema(string provider,Uri endpoint)=>
        provider is "OpenAI" or "Gemini" || provider=="Local"&&endpoint.Port==localPort;
    internal static string Identify(Uri uri){
        string h=uri.Host;
        if(uri.IsLoopback)return "Local";
        if(h=="dashscope.aliyuncs.com"||h=="dashscope-intl.aliyuncs.com"||h=="dashscope-us.aliyuncs.com"||h.EndsWith(".dashscope.aliyuncs.com")||h.EndsWith(".maas.aliyuncs.com"))return "Qwen";
        if(h=="api.siliconflow.com")return "SiliconFlow";
        return Presets.FirstOrDefault(p=>p.Endpoint!=null&&new Uri(p.Endpoint).Host==h)?.Id??"Custom";
    }
    internal static string Identify(string endpoint)=>Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)?Identify(uri):"Custom";
    internal static bool Messages(Uri uri)=>uri.AbsolutePath.TrimEnd('/').EndsWith("/messages",StringComparison.OrdinalIgnoreCase);
    internal static void Authenticate(HttpRequestMessage request,string key,bool native=false){
        bool messages=native||Messages(request.RequestUri);
        if(!string.IsNullOrWhiteSpace(key)){
            if(messages||request.RequestUri.Host=="api.anthropic.com")request.Headers.Add("x-api-key",key.Trim());
            else request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key.Trim());
        }
        if(messages||request.RequestUri.Host=="api.anthropic.com")request.Headers.Add("anthropic-version","2023-06-01");
    }
    internal static void Configure(string provider,string model,Dictionary<string,object> body,string thinking="Default")=>DialogueThinking.Configure(provider,model,body,thinking);
}
