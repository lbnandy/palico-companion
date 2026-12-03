using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace PalicoCompanion.Systems.Dialogue;

internal static class DialogueSetup {
    internal static async Task<DialogueReply> Check(DialogueSettings settings,string key,CancellationToken token,HttpMessageHandler handler=null){
        using var client=new DialogueClient(handler);
        var reply=await client.Complete(settings,key,new[]{
            new DialogueMessage("system","Connection check. Return exactly this JSON object, with no comments, Markdown or extra text: {\"text\":\"OK\",\"address\":null,\"items\":[],\"emote\":\"none\",\"lookup\":null}."),
            new DialogueMessage("user","Return the example JSON object.")},TimeSpan.FromSeconds(15),token,64,structured:true).ConfigureAwait(false);
        return reply.Success&&(string.IsNullOrWhiteSpace(reply.Text)||reply.Lookup!=null||reply.Address!=null||reply.Action!=null)?reply with{Error="FormatResponse"}:reply;
    }
    internal static string ConnectionStatus(DialogueReply reply)=>reply.Success?"Success":reply.Error switch {
        "Authentication" or "Configuration" or "RateLimited" or "Timeout" or "EmptyResponse" or
        "FormatResponse" or "IncompleteResponse" or "InvalidResponse" or "Cancelled"=>reply.Error,
        _=>"Failed"
    };
    internal static string Normalize(string value){
        value=(value??"").Trim().TrimEnd('/');
        if(!Uri.TryCreate(value,UriKind.Absolute,out var uri))return value;
        if(uri.Query.Length>0||uri.Fragment.Length>0||uri.UserInfo.Length>0)return value;
        string provider=DialogueProviders.Identify(uri);
        if(uri.AbsolutePath is "" or "/"){
            var preset=DialogueProviders.Presets.FirstOrDefault(p=>p.Id==provider&&p.Id is not ("Local" or "Custom"));
            return value+(preset==null?"/v1/chat/completions":new Uri(preset.Endpoint).AbsolutePath);
        }
        if(uri.AbsolutePath.EndsWith("/v1",StringComparison.OrdinalIgnoreCase)&&provider=="Claude")return value+"/messages";
        return uri.AbsolutePath.EndsWith("/v1",StringComparison.OrdinalIgnoreCase)||uri.AbsolutePath.EndsWith("/v3",StringComparison.OrdinalIgnoreCase)||uri.AbsolutePath.EndsWith("/openai",StringComparison.OrdinalIgnoreCase)?value+"/chat/completions":value;
    }
    internal static async Task<string[]> Models(string endpoint,string key,CancellationToken token,HttpMessageHandler handler=null){
        endpoint=Normalize(endpoint);
        if(!DialogueClient.Valid(new(endpoint,"model"),out var uri))throw new ArgumentException();
        bool native=DialogueProviders.Messages(uri);
        if(!native&&!uri.AbsolutePath.EndsWith("/chat/completions"))throw new ArgumentException();
        // ResponseHeadersRead ends HttpClient's timeout at the headers. Keep
        // one deadline through the body as well, alongside the UI cancellation.
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));token=deadline.Token;
        using var http=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false}){Timeout=Timeout.InfiniteTimeSpan};
        using var request=new HttpRequestMessage(HttpMethod.Get,endpoint[..^(native?"messages":"chat/completions").Length]+"models");
        DialogueProviders.Authenticate(request,key,native);
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var buffer=new System.IO.MemoryStream();var bytes=new byte[4096];int n;
        while((n=await stream.ReadAsync(bytes,token).ConfigureAwait(false))>0){if(buffer.Length+n>2097152)throw new System.IO.IOException();buffer.Write(bytes,0,n);}
        using var doc=JsonDocument.Parse(buffer.ToArray());
        foreach(var model in doc.RootElement.GetProperty("data").EnumerateArray())DialogueThinking.Discover(endpoint,model);
        return doc.RootElement.GetProperty("data").EnumerateArray().Select(m=>m.GetProperty("id").GetString())
            .Where(m=>!string.IsNullOrWhiteSpace(m)&&m.Length<=128&&!m.Any(char.IsControl)).Distinct().OrderBy(m=>m).Take(1000).ToArray();
    }
}
