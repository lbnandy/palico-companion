using System;
using System.Linq;
using System.Reflection;
using Terraria.Localization;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.UI;
using Terraria.UI;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Adapt only the native enum's options. tML still owns layout, clicks, modal
// dismissal and pending-config persistence; no second settings implementation.
internal static class CompanionThinkingOptions {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static string Text(string key)=>Language.GetTextValue("Mods.PalicoCompanion.ThinkingChoices."+key);
    internal static void Bind(ConfigElement native,CompanionDialogueConfig config){
        var type=native.GetType();
        if(type.Name!="EnumElement2")return;
        var member=(PropertyFieldWrapper)typeof(ConfigElement).GetProperty("MemberInfo",Flags).GetValue(native);
        if(member.Name!=nameof(CompanionDialogueConfig.Thinking))return;
        var profile=DialogueThinking.Get(config.Endpoint,config.Model);if(profile==null)return;
        var names=new[]{"Default"}.Concat(profile.Levels).ToArray();
        var labels=names.Select(n=>n=="Default"?Text(n)+" · "+Text(profile.Default):Text(n)).ToArray();
        void Set(string name,object value)=>type.GetField(name,Flags).SetValue(native,value);
        int Current(){int i=Array.IndexOf(names,config.Thinking.ToString());return i<0?0:i;}
        // Reuse DefaultSetValue rather than wrapping our prior mapping on refresh.
        var setter=type.GetMethod("DefaultSetValue",Flags);
        Set("valueStrings",labels);Set("tooltips",new string[names.Length]);Set("max",names.Length);
        Set("_getIndex",(Func<int>)Current);Set("_getValueString",(Func<string>)(()=>labels[Current()]));
        Set("_setValue",(Action<int>)(i=>{if(i>=0&&i<names.Length)setter.Invoke(native,new object[]{(int)Enum.Parse<CompanionThinkingMode>(names[i])});}));
        var choice=(UIAutoScaleTextTextPanel<string>)type.GetProperty("OptionChoice",Flags).GetValue(native);choice.SetText(labels[Current()]);
        var panel=(UIElement)type.GetProperty("ChooserPanel",Flags).GetValue(native);
        panel.Height.Set(names.Length>4?19+(float)Math.Ceiling(names.Length/4f)*35:names.Length*35+11,0);
        if(names.Length<=4)panel.Width.Set(132,0);
        type.GetProperty("Options",Flags).SetValue(native,null);
    }
}
