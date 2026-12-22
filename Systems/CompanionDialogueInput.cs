using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Chat;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.GameContent.UI.Elements;

namespace PalicoCompanion.Systems;

// Keep Terraria's input, IME, command processing and submission cleanup. Only
// consume confirmed ordinary messages, before either local echo or networking.
public sealed class CompanionDialogueInput : ModSystem {
    static bool selected,submitted,handlingChat;
    static string rejectedDraft;
    internal static ModKeybind ChatKey;
    static readonly UIPanel badge=new();
    static CompanionDialogueConfig Config=>ModContent.GetInstance<CompanionDialogueConfig>();
    static CompanionPlayer Owner=>Main.LocalPlayer.Palico();
    internal static bool Targeted=>selected||Main.netMode==NetmodeID.SinglePlayer&&Config.Enabled&&Config.SinglePlayerChat&&
        CompanionLlmDialogue.Available(Owner)&&CompanionExpression.ChatEnabled(Owner);
    static string L(string key)=>CompanionLlmDialogue.Text(key);

    public override void Load(){
        if(Main.dedServ)return;
        ChatKey=KeybindLoader.RegisterKeybind(Mod,"DialogueTarget","J");
        On_ChatCommandProcessor.ProcessIncomingMessage+=RouteLocal;
        On_ChatHelper.SendChatMessageFromClient+=RouteNetwork;
        On_Main.DoUpdate_HandleChat+=HandleChat;
    }
    public override void Unload(){
        if(!Main.dedServ){
            On_ChatCommandProcessor.ProcessIncomingMessage-=RouteLocal;
            On_ChatHelper.SendChatMessageFromClient-=RouteNetwork;
            On_Main.DoUpdate_HandleChat-=HandleChat;
        }
        ChatKey=null;selected=submitted=handlingChat=false;rejectedDraft=null;
    }
    public override void OnWorldUnload(){selected=submitted=false;rejectedDraft=null;}

    // Editors may replace Main's input implementation entirely. Both native
    // input and replacement editors dispatch confirmed messages through these
    // endpoints. Scope routing to the local editor, never received player chat.
    static void RouteLocal(On_ChatCommandProcessor.orig_ProcessIncomingMessage orig,ChatCommandProcessor self,ChatMessage message,int player){
        if(Main.netMode==NetmodeID.SinglePlayer&&player==Main.myPlayer&&handlingChat&&ConsumeSubmission())return;
        orig(self,message,player);
    }
    static void RouteNetwork(On_ChatHelper.orig_SendChatMessageFromClient orig,ChatMessage message){
        if(handlingChat&&ConsumeSubmission())return;
        orig(message);
    }
    static bool ConsumeSubmission(){
        string text=Main.chatText;
        if(!Targeted||string.IsNullOrWhiteSpace(text)||text.TrimStart().StartsWith('/'))return false;
        // Escape may coincide with Enter in a keyboard snapshot. A cancelled
        // private draft must become neither a model request nor public chat.
        if(Main.keyState.IsKeyDown(Keys.Escape))return true;
        var owner=Owner;
        string result=CompanionLlmDialogue.Chat(owner,text);
        bool accepted=result==null;
        if(accepted)Main.NewText(Language.GetTextValue("Mods.PalicoCompanion.Llm.YouToPalico",owner.CatName,text),Color.LightSkyBlue);
        else {rejectedDraft=text;Main.NewText(result,Color.SandyBrown);}
        submitted=true;
        return true;
    }
    static void HandleChat(On_Main.orig_DoUpdate_HandleChat orig){
        bool escape=(Main.drawingPlayerChat||selected)&&Main.keyState.IsKeyDown(Keys.Escape);
        // Keep target selected through orig: cancelled private text must never
        // fall through to a public send even if both keys were pressed.
        submitted=false;rejectedDraft=null;
        handlingChat=true;
        try{orig();}finally{handlingChat=false;}
        if(escape){selected=false;return;}
        if(submitted){Main.OpenPlayerChat();Main.chatText=rejectedDraft??"";}
    }
    internal static void Open(){
        if(Main.gameMenu||Main.dedServ||Main.inFancyUI||Main.editSign||Main.editChest||Main.CurrentInputTextTakerOverride!=null)return;
        if(!Config.Enabled){Main.NewText(L("Disabled"),Color.SandyBrown);return;}
        selected=true;Owner.PanelOpen=false;TrainingPanel.Open=false;Main.playerInventory=false;
        if(!Main.drawingPlayerChat)Main.chatText="";
        Main.OpenPlayerChat();Main.chatRelease=false;
    }
    internal static void Toggle(){
        if(Main.netMode==NetmodeID.SinglePlayer){Open();return;}
        if(selected){selected=false;if(!Main.drawingPlayerChat)Main.OpenPlayerChat();}
        else Open();
    }
    internal static Rectangle BadgeBounds()=>new(4,Main.screenHeight-37,70,32);
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        int index=layers.FindIndex(l=>l.Name=="Vanilla: Mouse Text");
        if(index>=0)layers.Insert(index,new LegacyGameInterfaceLayer("PalicoCompanion: Chat target",DrawTarget,InterfaceScaleType.UI));
    }
    static bool DrawTarget(){
        if(Main.gameMenu||!Main.drawingPlayerChat||!Config.Enabled&&!selected)return true;
        bool target=Targeted;var box=BadgeBounds();var mouse=new Point(Main.mouseX,Main.mouseY);bool hover=box.Contains(mouse);
        badge.Left.Set(box.X,0);badge.Top.Set(box.Y,0);badge.Width.Set(box.Width,0);badge.Height.Set(box.Height,0);
        badge.BackgroundColor=target?new Color(42,72,103):new Color(45,45,65);badge.Recalculate();badge.Draw(Main.spriteBatch);
        CenteredButtonText.Draw(Main.spriteBatch,target&&Owner.Other!=null?Owner.CatName:L(target?"TargetPalico":"TargetPlayers"),box,hover?Main.OurFavoriteColor:Color.White,.8f);
        if(hover){
            Main.LocalPlayer.mouseInterface=true;Main.instance.MouseText(L(target?"TargetPalicoHint":"TargetPlayersHint"));
            if(Main.mouseLeft&&Main.mouseLeftRelease){Main.mouseLeftRelease=false;Toggle();}
        }
        return true;
    }
}

public sealed class CompanionDialogueInputPlayer : ModPlayer {
    public override void ProcessTriggers(TriggersSet triggersSet){
        if(Player.whoAmI!=Main.myPlayer||Main.gameMenu||Main.inFancyUI||Main.mapFullscreen||Main.drawingPlayerChat||PlayerInput.WritingText)return;
        if(CompanionDialogueInput.ChatKey?.JustPressed==true)CompanionDialogueInput.Toggle();
    }
}
