using System;
using System.Linq;
using System.Text.Json;

namespace PalicoCompanion.Systems.Dialogue;

// Keep semantic query parameters separate from the words used to find items.
// Plain-string queries remain compatible with existing conversations/providers.
internal sealed record DialogueLookup(string Query,string Stage=null,string DamageClass=null) {
    internal static readonly string[] Classes={"melee","ranged","magic","summon","rogue","bard","healer","thrower","mixed"};
    internal static bool Read(JsonElement root,out DialogueLookup lookup){
        lookup=null;
        if(!root.TryGetProperty("lookup",out var value)||value.ValueKind is JsonValueKind.Null)return true;
        if(value.ValueKind==JsonValueKind.String){
            string query=value.GetString();
            if(string.IsNullOrWhiteSpace(query))return true;
            if(query.Length>300)return false;
            lookup=new(DialogueClient.PlainText(query,300));return true;
        }
        if(value.ValueKind!=JsonValueKind.Object)return false;
        string Text(string name,int max)=>value.TryGetProperty(name,out var p)&&p.ValueKind==JsonValueKind.String&&p.GetString().Length<=max?p.GetString():null;
        string q=Text("query",300),stage=Text("stage",80),cls=Text("damageClass",16);
        if(string.IsNullOrWhiteSpace(q))return false;
        foreach(string name in new[]{"stage","damageClass"})
            if(value.TryGetProperty(name,out var p)&&p.ValueKind!=JsonValueKind.Null&&(p.ValueKind!=JsonValueKind.String||Text(name,name=="stage"?80:16)==null))return false;
        if(cls!=null&&!Classes.Contains(cls))return false;
        lookup=new(DialogueClient.PlainText(q,300),stage,cls);return true;
    }
}
