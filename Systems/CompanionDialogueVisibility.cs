using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.Config.UI;
using Terraria.UI;

namespace PalicoCompanion.Systems;

// Filter the native settings list, retaining its bound controls and pending
// config. Toggling visibility must not reset credentials or unsaved edits.
public sealed class CompanionDialogueVisibility:ModSystem {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    Hook update;
    FieldInfo pending,list,items,refresh;
    PropertyInfo member;
    CompanionDialogueConfig previous;
    bool enabled;string endpoint,model;int capabilities;
    delegate void UpdateOriginal(UIState self,GameTime time);
    delegate void UpdateHook(UpdateOriginal original,UIState self,GameTime time);

    public override void Load(){
        if(Main.dedServ)return;
        var type=typeof(ModConfig).Assembly.GetType("Terraria.ModLoader.Config.UI.UIModConfig",true);
        pending=type.GetField("pendingConfig",Flags);list=type.GetField("mainConfigList",Flags);
        items=type.GetField("mainConfigItems",Flags);refresh=type.GetField("updateNeeded",Flags);
        member=typeof(ConfigElement).GetProperty("MemberInfo",Flags);
        update=new Hook(type.GetMethod("Update",Flags),(UpdateHook)Update);
    }
    void Update(UpdateOriginal original,UIState self,GameTime time){
        bool changed=false;
        if(pending.GetValue(self) is CompanionDialogueConfig config){
            changed=!ReferenceEquals(previous,config)||enabled!=config.Enabled||endpoint!=config.Endpoint||model!=config.Model||capabilities!=Dialogue.DialogueThinking.Revision;
            if(changed)refresh.SetValue(self,true);
            previous=config;enabled=config.Enabled;endpoint=config.Endpoint;model=config.Model;
            capabilities=Dialogue.DialogueThinking.Revision;
        }else previous=null;
        // Use the native text filter when reopening. Run after its Update so
        // filtering, revert/defaults and clicks cannot expose disabled settings.
        original(self,time);
        if(pending.GetValue(self) is not CompanionDialogueConfig active)return;
        if(changed)foreach(var row in (IEnumerable<Tuple<UIElement,UIElement>>)items.GetValue(self))
            if(row.Item2 is ConfigElement element)CompanionThinkingOptions.Bind(element,active);
        if(active.Enabled){
            if(Dialogue.DialogueThinking.Get(active.Endpoint,active.Model)==null){
                var all=(IEnumerable<Tuple<UIElement,UIElement>>)items.GetValue(self);
                var row=all.FirstOrDefault(r=>r.Item2 is ConfigElement&&((PropertyFieldWrapper)member.GetValue(r.Item2)).Name==nameof(CompanionDialogueConfig.Thinking));
                if(row?.Item1.Parent!=null){((UIList)list.GetValue(self)).Remove(row.Item1);self.Recalculate();}
            }
            return;
        }
        var rows=(IEnumerable<Tuple<UIElement,UIElement>>)items.GetValue(self);
        var toggle=rows.First(row=>row.Item2 is ConfigElement&&
            ((PropertyFieldWrapper)member.GetValue(row.Item2)).Name==nameof(CompanionDialogueConfig.Enabled));
        var options=(UIList)list.GetValue(self);
        if(options.Count==1&&toggle.Item1.Parent!=null)return;
        foreach(var connection in rows.Select(row=>row.Item2).OfType<CompanionDialogueConnectionElement>())connection.OnDeactivate();
        options.Clear();options.Add(toggle.Item1);self.Recalculate();
    }
    public override void Unload(){update?.Dispose();update=null;previous=null;}
}
