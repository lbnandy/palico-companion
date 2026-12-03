using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace PalicoCompanion.Systems.Dialogue;

internal sealed record WikiPage(WikiSite Site,string Title);
internal sealed record WikiPlan(WikiSite Site,string Page,string Stage,string Class,bool Recommend,WikiPage[] Articles,string Detail="",string Section="");
internal sealed record WikiCandidate(string Name,string Group,string Note);
internal sealed record WikiEvidence(string Url,string Revision,string Text);
internal sealed record WikiResult(string Status,WikiCandidate[] Candidates,WikiEvidence[] Sources,string CachedAt=null);

// Public MediaWiki API only. No player text, credentials or identifiers leave
// through this client. Workers deal only with immutable requests/results.
internal sealed class WikiClient : IDisposable {
    readonly HttpClient http;
    readonly Dictionary<string,(DateTime Until,string Json)> cache=new();
    readonly object gate=new();
    readonly WikiCache disk;
    readonly Dictionary<WikiSite,DateTime> retryAfter=new();
    internal WikiClient(HttpMessageHandler handler=null,string cacheDirectory=null){
        disk=new(cacheDirectory);
        http=new(handler??new HttpClientHandler{AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.All});
        http.Timeout=Timeout.InfiniteTimeSpan;
        http.DefaultRequestHeaders.UserAgent.ParseAdd("PalicoCompanion/1.2.10 (optional in-game wiki guide)");
    }
    internal static string PageUrl(WikiSite site,string title)=>"https://"+WikiSites.Host(site)+"/wiki/"+Uri.EscapeDataString(title.Replace(' ','_'));
    async Task<JsonDocument> Get(WikiSite site,string query,CancellationToken token){
        string url="https://"+WikiSites.Host(site)+"/api.php?format=json&"+query;
        lock(gate)if(cache.TryGetValue(url,out var hit)&&hit.Until>DateTime.UtcNow)return JsonDocument.Parse(hit.Json);
        using var response=await http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var buffer=new MemoryStream();byte[] bytes=new byte[8192];int n;
        while((n=await stream.ReadAsync(bytes.AsMemory(),token).ConfigureAwait(false))>0){
            if(buffer.Length+n>786432)throw new IOException("Wiki response limit");buffer.Write(bytes,0,n);
        }
        string json=System.Text.Encoding.UTF8.GetString(buffer.ToArray());
        var doc=JsonDocument.Parse(json);
        if(doc.RootElement.TryGetProperty("error",out _)){doc.Dispose();throw new IOException("Wiki API error");}
        lock(gate){if(cache.Count>=64)cache.Remove(cache.Keys.First());cache[url]=(DateTime.UtcNow.AddHours(6),json);}
        return doc;
    }
    internal async Task<WikiResult> Retrieve(WikiPlan plan,CancellationToken cancellation){
        cancellation.ThrowIfCancellationRequested();
        var stored=disk.Read(plan);
        WikiResult Cached(bool stale)=>stored.Result with{Status=stale?"stale-cache":"cached",CachedAt=stored.Saved.ToString("O")};
        if(stored!=null&&DateTimeOffset.UtcNow-stored.Saved<WikiCache.Fresh)return Cached(false);
        bool waiting;lock(gate)waiting=retryAfter.TryGetValue(plan.Site,out var until)&&until>DateTime.UtcNow;
        if(waiting)return stored!=null?Cached(true):new("unavailable",Array.Empty<WikiCandidate>(),Array.Empty<WikiEvidence>());
        var result=await Fetch(plan,cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        if(result.Status=="ok"){disk.Write(plan,result);lock(gate)retryAfter.Remove(plan.Site);}
        else if(result.Status is "unavailable" or "timeout"){
            lock(gate)retryAfter[plan.Site]=DateTime.UtcNow.AddSeconds(30);
            if(stored!=null)return Cached(true);
        }
        return result;
    }
    async Task<WikiResult> Fetch(WikiPlan plan,CancellationToken cancellation){
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation);timeout.CancelAfter(TimeSpan.FromSeconds(8));
        var token=timeout.Token;var sources=new List<WikiEvidence>();var candidates=new List<WikiCandidate>();
        try{
            if(plan.Recommend){
                using var index=await Get(plan.Site,"action=parse&prop=sections&page="+Uri.EscapeDataString(plan.Page),token).ConfigureAwait(false);
                var sections=index.RootElement.GetProperty("parse").GetProperty("sections");
                var section=sections.EnumerateArray().FirstOrDefault(s=>Norm(Plain(s.GetProperty("line").GetString()))==Norm(plan.Stage));
                if(section.ValueKind==JsonValueKind.Undefined)return new("stage-not-found",Array.Empty<WikiCandidate>(),Array.Empty<WikiEvidence>());
                string sectionId=section.GetProperty("index").GetString();
                using var page=await Get(plan.Site,"action=parse&prop=wikitext|revid&page="+Uri.EscapeDataString(plan.Page)+"&section="+Uri.EscapeDataString(sectionId),token).ConfigureAwait(false);
                var parsed=page.RootElement.GetProperty("parse");string wiki=parsed.GetProperty("wikitext").GetProperty("*").GetString();
                if(plan.Site==WikiSite.Calamity){
                    // Read the current guide's actual template arguments; do not
                    // duplicate its Cargo database or freeze equipment tables.
                    var template=Regex.Match(wiki,@"\{\{ClassSetupsTier\|"+Regex.Escape(plan.Class=="mixed"?"melee":plan.Class)+@"\|([^}|]+)\}\}",RegexOptions.IgnoreCase);
                    if(!template.Success)throw new IOException("Wiki class layout changed");
                    string templateText=plan.Class=="mixed"?"{{ClassSetupsTier|all|"+template.Groups[1].Value+"}}":template.Value;
                    using var expanded=await Get(WikiSite.Calamity,"action=expandtemplates&prop=wikitext&text="+Uri.EscapeDataString(templateText),token).ConfigureAwait(false);
                    candidates.AddRange(ParseCalamity(expanded.RootElement.GetProperty("expandtemplates").GetProperty("wikitext").GetString()));
                }else if(plan.Site==WikiSite.Thorium){
                    candidates.AddRange(ParseThorium(wiki,plan.Class));

                }else {
                    candidates.AddRange(ParseTerraria(wiki,plan.Class));
                    // Some stages explicitly inherit armor/accessories from a
                    // linked earlier section. Follow that scoped reference, not
                    // arbitrary hyperlinks or a hardcoded previous-stage table.
                    string inherited=wiki;var visited=new HashSet<string>{sectionId};
                    for(int depth=0;depth<2;depth++){
                        int firstCard=inherited.IndexOf("{{infocard/start",StringComparison.OrdinalIgnoreCase);
                        string introduction=firstCard>=0?inherited[..firstCard]:"";
                        var link=Regex.Match(introduction,@"\[\[Guide:Class setups#([^\]|]+)",RegexOptions.IgnoreCase);if(!link.Success)break;
                        var previous=sections.EnumerateArray().FirstOrDefault(s=>Norm(s.GetProperty("anchor").GetString())==Norm(link.Groups[1].Value));
                        if(previous.ValueKind==JsonValueKind.Undefined||!visited.Add(previous.GetProperty("index").GetString()))break;
                        using var inheritedPage=await Get(WikiSite.Terraria,"action=parse&prop=wikitext|revid&page="+Uri.EscapeDataString(plan.Page)+"&section="+Uri.EscapeDataString(previous.GetProperty("index").GetString()),token).ConfigureAwait(false);
                        var prior=inheritedPage.RootElement.GetProperty("parse");inherited=prior.GetProperty("wikitext").GetProperty("*").GetString();
                        candidates.AddRange(ParseTerraria(inherited,plan.Class).Where(c=>c.Group is "armor" or "accessory"));
                        sources.Add(new(PageUrl(WikiSite.Terraria,plan.Page)+"#"+Uri.EscapeDataString(previous.GetProperty("anchor").GetString()),prior.GetProperty("revid").ToString(),"Armor/accessories explicitly inherited by the requested guide stage."));
                    }
                }
                if(candidates.Count==0)throw new IOException("Wiki class layout not recognized");
                sources.Add(new(PageUrl(plan.Site,plan.Page)+"#"+Uri.EscapeDataString(section.GetProperty("anchor").GetString()),parsed.GetProperty("revid").ToString(),
                    "Class setups: "+plan.Stage+", "+plan.Class+". Community recommendations, not proof of present availability. May target a different game/mod version."));
            }
            foreach(var article in plan.Articles.Take(3)){
                using var doc=await Get(article.Site,"action=query&redirects=1&prop=extracts|revisions&explaintext=1&exintro=1&exchars=1200&rvprop=ids&titles="+Uri.EscapeDataString(article.Title),token).ConfigureAwait(false);
                foreach(var entry in doc.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject()){
                    var p=entry.Value;if(p.TryGetProperty("missing",out _))continue;
                    string extract=p.TryGetProperty("extract",out var e)?Plain(e.GetString()):"";
                    if(extract.Length>0)sources.Add(new(PageUrl(article.Site,p.GetProperty("title").GetString()),p.GetProperty("revisions")[0].GetProperty("revid").ToString(),DialogueClient.PlainText(extract,1200)));
                }
            }
            // Read only relevant current headings, after introductions have been
            // preserved. A failed detail request still leaves usable evidence.
            if(plan.Detail.Length>0&&plan.Articles.Length>0){
                var article=plan.Articles[0];
                using var index=await Get(article.Site,"action=parse&redirects=1&prop=sections&page="+Uri.EscapeDataString(article.Title),token).ConfigureAwait(false);
                var sections=index.RootElement.GetProperty("parse").GetProperty("sections");
                bool hasRecipeChildren=sections.EnumerateArray().Any(s=>Norm(Plain(s.GetProperty("line").GetString())) is "recipes" or "usedin");
                var selected=sections.EnumerateArray().Where(s=>!hasRecipeChildren||Norm(Plain(s.GetProperty("line").GetString()))!="crafting").Select(s=>(Section:s,Score:SectionScore(Plain(s.GetProperty("line").GetString()),plan.Detail,plan.Section)))
                    .Where(x=>x.Score>0).OrderByDescending(x=>x.Score).Take(plan.Detail=="progression"?1:2).ToArray();
                foreach(var entry in selected){
                    var section=entry.Section;
                    using var page=await Get(article.Site,"action=parse&redirects=1&prop=text|revid&disableeditsection=1&page="+Uri.EscapeDataString(article.Title)+"&section="+Uri.EscapeDataString(section.GetProperty("index").GetString()),token).ConfigureAwait(false);
                    var parsed=page.RootElement.GetProperty("parse");
                    string html=parsed.GetProperty("text").GetProperty("*").GetString();
                    html=Regex.Replace(html,@"<(script|style)\b[^>]*>.*?</\1>","",RegexOptions.Singleline|RegexOptions.IgnoreCase);
                    string content=Plain(html);
                    if(plan.Detail=="acquisition"&&Norm(Plain(section.GetProperty("line").GetString()))=="notes")
                        content=string.Join(" ",Regex.Split(content,@"(?<=[.!?])\s+").Where(line=>Regex.IsMatch(line,@"\b(obtain(?:ed|ing)?|found|chests?|crates?|purchased?|sold|crafted|fishing)\b",RegexOptions.IgnoreCase)));
                    content=DialogueClient.PlainText(content,1500);
                    if(content.Length>0)sources.Add(new(PageUrl(article.Site,parsed.TryGetProperty("title",out var title)?title.GetString():article.Title)+"#"+Uri.EscapeDataString(section.GetProperty("anchor").GetString()),parsed.GetProperty("revid").ToString(),content));
                }
            }
            return new(sources.Count==0?"not-found":"ok",candidates.DistinctBy(c=>(c.Name,c.Group)).Take(80).ToArray(),sources.ToArray());
        }catch(OperationCanceledException) when(!cancellation.IsCancellationRequested){return new("timeout",candidates.ToArray(),sources.ToArray());}
        catch(Exception e) when(e is HttpRequestException or IOException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException){return new("unavailable",candidates.ToArray(),sources.ToArray());}
    }
    internal static int SectionScore(string heading,string detail,string section){
        string h=Norm(heading);
        if(detail=="progression")return h==Norm(section)?10:0;
        string[] preferred=detail switch{
            "crafting"=>new[]{"recipes","recipe","crafting"},
            "acquisition"=>new[]{"obtaining","acquisition","recipes","crafting","notes"},
            "combat"=>new[]{"behavior","spawn","summoning","tips","notes"},_=>Array.Empty<string>()};
        int index=Array.IndexOf(preferred,h);return index<0?0:preferred.Length-index;
    }
    internal static string Norm(string s)=>Regex.Replace((s??"").ToLowerInvariant(),@"[^\p{L}\p{N}]","");
    internal static string Plain(string s)=>WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(s??"",@"<!--.*?-->","",RegexOptions.Singleline),"<[^>]*>"," "));
    internal static WikiCandidate[] ParseThorium(string wiki,string damageClass){
        var result=new List<WikiCandidate>();
        string label=damageClass=="summon"?"summoner":damageClass;
        // Current Thorium guide uses one infocard per class and named fields.
        // Read only that class; item identity remains validated in the registry.
        foreach(string card in Regex.Split(wiki,@"\{\{infocard\|",RegexOptions.IgnoreCase).Skip(1)){
            var name=Regex.Match(card,@"(?m)^\|\s*name\s*=\s*([^\r\n]+)");
            if(!name.Success||damageClass!="mixed"&&Norm(name.Groups[1].Value)!=Norm(label)&&Norm(name.Groups[1].Value)!="mixed")continue;
            var fields=Regex.Matches(card,@"(?m)^\|\s*(weapons|armors|accessories|bannersSentries)\s*=\s*(.*?)(?=^\||\z)",RegexOptions.Singleline|RegexOptions.IgnoreCase);
            foreach(Match field in fields){
                string group=field.Groups[1].Value.ToLowerInvariant() switch{"armors"=>"armor","accessories"=>"accessory",_=>"weapon"};
                foreach(Match item in Regex.Matches(field.Groups[2].Value,@"\{\{item\|([^}|]+)",RegexOptions.IgnoreCase))
                    result.Add(new(Plain(item.Groups[1].Value).Trim(),group,"Listed for "+name.Groups[1].Value.Trim()+" in this guide stage; verify prerequisites and installed version."));
            }
        }
        return result.DistinctBy(x=>(x.Name,x.Group)).ToArray();
    }
    internal static WikiCandidate[] ParseCalamity(string wiki){
        var result=new List<WikiCandidate>();var cells=Regex.Split(wiki,@"\r?\n\|\r?\n");
        string[] groups={"weapon","armor/mobility","accessory","buff/ammo"};
        for(int i=1;i<cells.Length&&i<=4;i++){
            var matches=Regex.Matches(cells[i],"<span class=\"i\"><a[^>]*title=\"([^\"]+)\"",RegexOptions.IgnoreCase);
            for(int j=0;j<matches.Count;j++){
                var m=matches[j];int end=j+1<matches.Count?matches[j+1].Index:cells[i].Length;
                string part=cells[i].Substring(m.Index,end-m.Index);
                var notes=Regex.Matches(part,"<span class=\"tooltiptext\">(.*?)</span>",RegexOptions.Singleline);
                result.Add(new(WebUtility.HtmlDecode(m.Groups[1].Value),groups[i-1],DialogueClient.PlainText(string.Join(" ",notes.Select(n=>Plain(n.Groups[1].Value))),180)));
            }
        }
        return result.ToArray();
    }
    internal static WikiCandidate[] ParseTerraria(string wiki,string damageClass){
        string label=damageClass switch{"magic"=>"Magic","summon"=>"Summoning",_=>damageClass};
        var starts=Regex.Matches(wiki,@"\{\{infocard/start\|[^\r\n]*",RegexOptions.IgnoreCase);
        string block=null;
        for(int i=0;i<starts.Count;i++)if(Regex.IsMatch(starts[i].Value,@"\|name=(?:"+Regex.Escape(label)+"|"+Regex.Escape(damageClass)+@")(?=[|}])",RegexOptions.IgnoreCase)){
            block=wiki.Substring(starts[i].Index,(i+1<starts.Count?starts[i+1].Index:wiki.Length)-starts[i].Index);break;
        }
        if(block==null)return Array.Empty<WikiCandidate>();
        var result=new List<WikiCandidate>();string group="weapon",context="";
        foreach(Match m in Regex.Matches(block,@"\{\{infocard/box/start\|title=([^}\r\n]+)\}\}|\{\{item\|([^|}\r\n]+)",RegexOptions.IgnoreCase)){
            if(m.Groups[1].Success){string title=m.Groups[1].Value.ToLowerInvariant();context=Plain(m.Groups[1].Value);
                if(title.Contains("armor"))group="armor";else if(title.Contains("accessor"))group="accessory";
                else if(title.Contains("weapon")||title.Contains("minion")||title.Contains("whip"))group="weapon";else if(title.Contains("ammun")||title.Contains("ammo")||title.Contains("potion")||title.Contains("buff"))group="buff/ammo";
            }else {
                int end=block.IndexOf("{{item|",m.Index+m.Length,StringComparison.OrdinalIgnoreCase);if(end<0)end=block.Length;
                string note=block.Substring(m.Index+m.Length,Math.Min(end-m.Index-m.Length,600));
                int nextBox=note.IndexOf("{{infocard",StringComparison.OrdinalIgnoreCase);if(nextBox>=0)note=note[..nextBox];
                note=Plain(note).Replace("{{footnote|","").Replace("{{item|","").Replace("}","").Replace("{","").Replace("|", " ");
                result.Add(new(m.Groups[2].Value.Trim(),group,DialogueClient.PlainText(context+"; "+note,180)));
            }
        }
        // The class-specific accessory column can contain only newer-version
        // items. Shared movement/defense recommendations live in Mixed.
        if(damageClass!="mixed")result.AddRange(ParseTerraria(wiki,"mixed").Where(c=>c.Group=="accessory"));
        return result.DistinctBy(c=>(c.Name,c.Group)).ToArray();
    }
    public void Dispose()=>http.Dispose();
}
