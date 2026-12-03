using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using ReLogic.OS;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.UI;
using Terraria.UI;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Uses the native pending config: Save applies everything, Back discards it.
// Tasks only return immutable results; UI and config changes stay on game thread.
public sealed class CompanionDialogueConnectionElement:ConfigElement<string> {
    CompanionDialogueConfig Config=>(CompanionDialogueConfig)Item;
    static string Text(string key)=>Language.GetTextValue("Mods.PalicoCompanion.Connection."+key);
    NativeField address,model;
    UIText status;
    UIList models;
    UIScrollbar modelScroll;
    UIAutoScaleTextTextPanel<string> keyButton;
    UIAutoScaleTextTextPanel<string> providerButton;
    readonly Dictionary<UIElement,float> form=new();
    bool providersOpen;
    string[] modelOptions;
    CancellationTokenSource cancel;
    Task<string[]> listing;
    Task<DialogueReply> checking;
    string fingerprint;
    string keyFingerprint;
    bool refreshing,fieldsChanged;
    string Fingerprint=>Config.Endpoint+"\n"+Config.Model+"\n"+Config.ProtectedCredential;
    UIAutoScaleTextTextPanel<string> Button(string label,float y,Action action){
        var b=new UIAutoScaleTextTextPanel<string>(label,.75f);b.Left.Set(8,0);b.Top.Set(y,0);b.Width.Set(-16,1);b.Height.Set(30,0);
        b.SetPadding(3);ConfigTypography.Apply(b);b.OnLeftClick+=(_,_)=>action();Append(b);if(y>=70)form[b]=y;return b;
    }
    static void Pair(UIElement left,UIElement right){
        left.Left.Set(8,0);right.Left.Set(4,.5f);
        left.Width.Set(-12,.5f);right.Width.Set(-12,.5f);
    }
    // tModLoader's own config text editor retains native IME and clipboard handling.
    // Its type is internal, so keep the version-dependent access in this adapter.
    sealed class NativeField {
        static readonly Type Type=typeof(Terraria.ModLoader.Mod).Assembly.GetType("Terraria.ModLoader.UI.UIFocusInputTextField",true);
        static readonly FieldInfo Current=Type.GetField("CurrentString",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly MethodInfo Set=Type.GetMethod("SetText");
        readonly Action<string> changed;
        internal readonly UIElement Element;
        internal NativeField(string hint,Action<string> changed){
            this.changed=changed;Element=(UIElement)Activator.CreateInstance(Type,hint);
            var evt=Type.GetEvent("OnTextChange");
            evt.AddEventHandler(Element,Delegate.CreateDelegate(evt.EventHandlerType,this,nameof(OnChanged)));
        }
        void OnChanged(object sender,EventArgs args)=>changed((string)Current.GetValue(Element));
        internal void SetText(string text)=>Set.Invoke(Element,new object[]{text});
    }
    NativeField Field(string label,string hint,float y,Action<string> changed,bool filterModels=false){
        var caption=new UIText(label,.75f);caption.Left.Set(8,0);caption.Top.Set(y+7,0);Append(caption);form[caption]=y+7;
        var panel=new UIPanel {OverflowHidden=true};panel.SetPadding(0);panel.Left.Set(108,0);panel.Top.Set(y,0);panel.Width.Set(-116,1);panel.Height.Set(30,0);Append(panel);form[panel]=y;
        // Native text edits arrive during DrawSelf. Defer tree changes until Update.
        var input=new NativeField(hint,v=>{if(!refreshing){changed(v);if(!filterModels)modelOptions=null;fieldsChanged=true;}});
        input.Element.Left.Set(8,0);input.Element.Top.Set(5,0);input.Element.Width.Set(-16,1);input.Element.Height.Set(20,0);
        panel.Append(input.Element);return input;
    }
    void Expand(bool visible,bool providers=false){
        if(models==null)return;
        providersOpen=visible&&providers;
        foreach(var (element,y) in form)element.Top.Set(y+(providersOpen?180:0),0);
        models.Top.Set(providersOpen?70:248,0);modelScroll.Top.Set(providersOpen?70:248,0);
        models.Height.Set(providersOpen?170:110,0);modelScroll.Height.Set(providersOpen?170:110,0);
        if(visible){if(models.Parent==null){Append(models);Append(modelScroll);}}
        else{models.Remove();modelScroll.Remove();}
        float height=visible?(providers?428:368):248;Height.Set(height,0);
        if(Parent!=null){Parent.Height.Set(height,0);Parent.Parent?.Recalculate();}
        Recalculate();
    }
    void Changed(){fieldsChanged=false;cancel?.Cancel();listing=null;checking=null;modelOptions=null;models?.Clear();Expand(false);status?.SetText("");Value=Config.Endpoint;}
    void Preset(string endpoint){
        if(endpoint==null){Changed();status.SetText(Text("CustomHint"));return;}
        if(endpoint==Config.Endpoint){Expand(false);return;}
        Config.Endpoint=endpoint;Config.Model="";refreshing=true;address.SetText(endpoint);model.SetText("");refreshing=false;Changed();
    }
    void Begin(){fieldsChanged=false;cancel?.Cancel();cancel?.Dispose();cancel=new();listing=null;checking=null;modelOptions=null;fingerprint=Fingerprint;models.Clear();Expand(false);status.SetText(Text("Working"));}
    void ShowModels(bool filter=false){
        models.Clear();var choices=filter?modelOptions.Where(id=>id.Contains(Config.Model,StringComparison.OrdinalIgnoreCase)).ToArray():modelOptions;
        status.SetText(Text(modelOptions.Length==0?"NoModels":choices.Length==0?"NoMatchingModels":"ChooseModel"));
        foreach(string id in choices){
            var b=new UIAutoScaleTextTextPanel<string>(id,.7f);b.Width.Set(0,1);b.Height.Set(26,0);b.SetPadding(2);
            b.OnLeftClick+=(_,_)=>{Config.Model=id;refreshing=true;model.SetText(id);refreshing=false;Changed();};models.Add(b);
        }
        Expand(choices.Length>0);
    }
    void ChooseProvider(){
        if(providersOpen){Expand(false);return;}
        Changed();
        foreach(var provider in DialogueProviders.Presets){
            var b=new UIAutoScaleTextTextPanel<string>(Text(provider.Id),.75f);b.Width.Set(0,1);b.Height.Set(26,0);b.SetPadding(2);ConfigTypography.Apply(b);
            b.OnLeftClick+=(_,_)=>{Preset(provider.Endpoint);if(provider.Id=="Qwen")status.SetText(Text("QwenHint"));};models.Add(b);
        }
        Expand(true,true);
    }
    public override void OnBind(){
        base.OnBind();Height.Set(248,0);TextDisplayFunction=()=>Text("Title");
        var help=TooltipFunction;
        TooltipFunction=()=>{var bounds=GetDimensions().ToRectangle();bounds.Width=140;bounds.Height=28;return bounds.Contains(UserInterface.ActiveInstance.MousePosition.ToPoint())?help?.Invoke():null;};
        providerButton=Button("",32,ChooseProvider);
        providerButton.SetText(Text("Provider")+": "+Text(DialogueProviders.Identify(Config.Endpoint))+" ▼");
        address=Field(Text("Address"),Text("Address"),70,v=>Config.Endpoint=DialogueSetup.Normalize(v));
        keyButton=Button(Text("PasteKey"),108,()=>{
            try{string key=Platform.Get<IClipboard>().Value;Config.ProtectedCredential=DialogueCredentials.Protect(Config.Endpoint,key);Changed();status.SetText(Text("PendingKey"));}
            catch(Exception){status.SetText(Text("KeyFailed"));}
        });
        Pair(keyButton,Button(Text("ClearKey"),108,()=>{Config.ProtectedCredential="";Changed();}));
        model=Field(Text("ModelLabel"),Text("Model"),146,v=>Config.Model=v.Trim(),true);
        Pair(Button(Text("FetchModels"),184,()=>{Begin();listing=DialogueSetup.Models(Config.Endpoint,Config.Key,cancel.Token);}),
            Button(Text("Test"),184,()=>{Begin();checking=DialogueSetup.Check(new(Config.Endpoint,Config.Model,Config.Thinking.ToString()),Config.Key,cancel.Token);}));
        status=new UIText("",.72f);status.Left.Set(8,0);status.Top.Set(220,0);Append(status);form[status]=220;
        models=new UIList();models.Left.Set(8,0);models.Top.Set(248,0);models.Width.Set(-40,1);models.Height.Set(110,0);models.ListPadding=2;
        modelScroll=new UIScrollbar();modelScroll.Left.Set(-24,1);modelScroll.Top.Set(248,0);modelScroll.Height.Set(110,0);modelScroll.SetView(100,1000);models.SetScrollbar(modelScroll);
        refreshing=true;address.SetText(Config.Endpoint);model.SetText(Config.Model);refreshing=false;
    }
    public override void Update(GameTime gameTime){
        if(fieldsChanged){var options=modelOptions;Changed();if(options!=null){modelOptions=options;ShowModels(true);}}
        base.Update(gameTime);
        if(keyFingerprint!=Fingerprint){keyFingerprint=Fingerprint;keyButton?.SetText(Text(string.IsNullOrEmpty(Config.Key)?"PasteKey":"ReplaceKey"));providerButton?.SetText(Text("Provider")+": "+Text(DialogueProviders.Identify(Config.Endpoint))+" ▼");}
        if(fingerprint!=null&&fingerprint!=Fingerprint){cancel?.Cancel();listing=null;checking=null;fingerprint=null;}
        if(listing?.IsCompleted==true){
            var task=listing;listing=null;
            if(task.IsCompletedSuccessfully){
                modelOptions=task.Result;ShowModels();
            }else{_ = task.Exception;status.SetText(Text("ModelsFailed"));}
        }
        if(checking?.IsCompleted==true){
            var task=checking;checking=null;
            status.SetText(Text(task.IsCompletedSuccessfully?DialogueSetup.ConnectionStatus(task.Result):"Failed"));_ = task.Exception;
        }
    }
    public override void OnDeactivate(){cancel?.Cancel();cancel?.Dispose();cancel=null;listing=null;checking=null;base.OnDeactivate();}
}
