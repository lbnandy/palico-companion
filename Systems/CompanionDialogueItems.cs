using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.GameContent.UI.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Explicit semantic references, not a word-replacement dictionary. Only the
// annotated occurrence can acquire an icon, even when the same word is a verb.
public sealed class CompanionDialogueItems : ModSystem {
    internal sealed record Mention(int Start,int Length,int Type){internal int End=>Start+Length;}
    static Dictionary<string,int[]> names;
    static string culture;
    public override void Unload(){names=null;culture=null;}
    static void Index(){
        if(names!=null&&culture==Language.ActiveCulture.Name)return;
        culture=Language.ActiveCulture.Name;
        names=ContentSamples.ItemsByType.Where(p=>p.Key>0&&!p.Value.IsAir)
            .GroupBy(p=>Lang.GetItemNameValue(p.Key),StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g=>g.Key,g=>g.Select(p=>p.Key).ToArray(),StringComparer.OrdinalIgnoreCase);
    }
    static bool Word(char c)=>c<128&&(char.IsLetterOrDigit(c)||c=='_');
    internal static Mention[] Resolve(string text,DialogueItemReference[] references){
        if(string.IsNullOrEmpty(text)||references==null||references.Length==0)return Array.Empty<Mention>();
        Index();var result=new List<Mention>();var shown=new HashSet<int>();
        foreach(var reference in references.Take(4)){
            if(reference==null||string.IsNullOrEmpty(reference.Name)||reference.Occurrence<1||reference.Occurrence>100||!names.TryGetValue(reference.Name,out var candidates))continue;
            var matching=candidates.Where(id=>string.IsNullOrEmpty(reference.Mod)||
                string.Equals(ContentSamples.ItemsByType[id].ModItem?.Mod.Name??"Terraria",reference.Mod,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(matching.Length!=1||shown.Contains(matching[0]))continue;
            int from=0,at=-1;
            for(int n=0;n<reference.Occurrence;n++){
                at=text.IndexOf(reference.Name,from,StringComparison.OrdinalIgnoreCase);if(at<0)break;from=at+reference.Name.Length;
            }
            if(at<0)continue;
            int end=at+reference.Name.Length;
            if(at>0&&Word(reference.Name[0])&&Word(text[at-1])||end<text.Length&&Word(reference.Name[^1])&&Word(text[end]))continue;
            if(result.Any(s=>at<s.End&&end>s.Start))continue;
            result.Add(new(at,reference.Name.Length,matching[0]));shown.Add(matching[0]);
        }
        return result.OrderBy(s=>s.Start).ToArray();
    }
    internal static string Decorate(string text,Mention[] mentions,int offset){
        var result=new StringBuilder();int copied=0;
        foreach(var mention in mentions){
            if(mention.Start<offset||mention.End>offset+text.Length)continue;
            int at=mention.Start-offset;
            result.Append(text,copied,at-copied);
            result.Append(ItemTagHandler.GenerateTag(ContentSamples.ItemsByType[mention.Type]));
            copied=at;
        }
        result.Append(text,copied,text.Length-copied);
        return result.ToString();
    }
}
