using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PalicoCompanion.Systems.Dialogue;

// Public Wiki evidence only. Live inventory, world flags and credentials never
// enter this cache; installed-content validation still runs on every answer.
internal sealed class WikiCache(string directory) {
    internal sealed record Entry(int Version,DateTimeOffset Saved,WikiResult Result);
    internal static readonly TimeSpan Fresh=TimeSpan.FromHours(6),Lifetime=TimeSpan.FromDays(30);
    const int Limit=786432;
    string PathFor(WikiPlan plan)=>Path.Combine(directory,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(plan))))+".json");
    internal Entry Read(WikiPlan plan){
        if(directory==null)return null;
        try{
            var path=PathFor(plan);var info=new FileInfo(path);
            if(!info.Exists||info.Length>Limit)return null;
            var entry=JsonSerializer.Deserialize<Entry>(File.ReadAllText(path));
            var age=DateTimeOffset.UtcNow-entry.Saved;
            return entry.Version==1&&age>=TimeSpan.Zero&&age<Lifetime&&entry.Result?.Status=="ok"&&
                entry.Result.Candidates!=null&&entry.Result.Sources is {Length:>0}&&entry.Result.Sources.All(s=>
                    Uri.TryCreate(s.Url,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&
                    plan.Articles.Select(a=>a.Site).Append(plan.Site).Distinct().Any(site=>uri.Host==WikiSites.Host(site)))?entry:null;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or NullReferenceException){return null;}
    }
    internal void Write(WikiPlan plan,WikiResult result){
        if(directory==null||result.Status!="ok"||result.Sources.Length==0)return;
        try{
            string json=JsonSerializer.Serialize(new Entry(1,DateTimeOffset.UtcNow,result));
            if(Encoding.UTF8.GetByteCount(json)>Limit)return;
            Directory.CreateDirectory(directory);
            string path=PathFor(plan),temp=path+".tmp";
            File.WriteAllText(temp,json);File.Move(temp,path,true);
            foreach(var old in new DirectoryInfo(directory).EnumerateFiles("*.json").Where(f=>f.Name.Length==69&&f.Name[..64].All(Uri.IsHexDigit))
                .OrderByDescending(f=>f.LastWriteTimeUtc).Skip(64))old.Delete();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){/* Cache failure must not break dialogue. */}
    }
}
