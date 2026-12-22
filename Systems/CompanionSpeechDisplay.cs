using System.Collections.Generic;
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Presentation only: the existing expression/pacing and owner-only network
// delivery decide what is said. Never borrow a real player's overhead message.
public sealed class CompanionSpeechDisplay : ModSystem {
    Player.OverheadMessage message;
    Projectile anchor;
    int identity;
    string chatLine;
    string annotation;
    bool logged;
    bool guide;
    bool reply,longReply;
    CompanionDialogueItems.Mention[] items=Array.Empty<CompanionDialogueItems.Mention>();
    readonly Queue<(string Text,int Offset)> pages=new();
    internal static bool ReadingGuide=>!Main.dedServ&&ModContent.GetInstance<CompanionSpeechDisplay>() is {} d&&d.guide&&d.message.timeLeft>0;
    static CompanionSpeechMode Mode=>ModContent.GetInstance<CompanionConfig>().SpeechDisplay;

    internal static void Show(CompanionPlayer owner,string text,bool guide=false)=>ShowCore(owner,text,guide,false);
    internal static void ShowReply(CompanionPlayer owner,string text,bool guide)=>ShowCore(owner,text,guide,true);
    internal static void ShowGenerated(CompanionPlayer owner,string text,bool guide,bool reply,DialogueItemReference[] items,string annotation=null,string sources=null)=>ShowCore(owner,text,guide,reply,items,annotation,sources);
    static void ShowCore(CompanionPlayer owner,string text,bool guide,bool reply,DialogueItemReference[] items=null,string annotation=null,string sources=null) {
        if(!CompanionExpression.IsLocalListener(owner)||!CompanionExpression.ChatEnabled(owner))return;
        var display=ModContent.GetInstance<CompanionSpeechDisplay>();
        display.Clear();
        display.anchor=owner.Cat;
        display.identity=display.anchor?.identity??-1;
        display.items=CompanionDialogueItems.Resolve(text,items);
        display.annotation=string.IsNullOrEmpty(annotation)?"":" [c/aaaaaa:"+annotation+"]";
        display.chatLine=owner.CatName+"："+CompanionDialogueItems.Decorate(text,display.items,0)+display.annotation+(sources??"");
        int offset=0;
        display.guide=guide;
        display.reply=reply;display.longReply=text.Length>120||text.Contains('\n');
        if(guide&&text.Length>180){
            // Full response goes to chat at most once. Head-only readers receive
            // complete sentence/word pages through the same native renderer.
            while(text.Length>180){
                int cut=180;for(int i=179;i>=90;i--)if("。！？.!?;； ".Contains(text[i])){cut=i+1;break;}
                if(char.IsHighSurrogate(text[cut-1]))cut--;
                foreach(var item in display.items)if(item.Start<offset+cut&&item.End>offset+cut){cut=item.Start>offset?item.Start-offset:item.End-offset;break;}
                string rest=text[cut..];string trimmed=rest.TrimStart();
                display.pages.Enqueue((text[..cut].TrimEnd(),offset));offset+=cut+rest.Length-trimmed.Length;text=trimmed;
            }
            if(text.Length>0)display.pages.Enqueue((text,offset));
            (text,offset)=display.pages.Dequeue();
        }
        display.SetMessage(text,offset);
        if(Mode is CompanionSpeechMode.Chat or CompanionSpeechMode.Both ||
            Mode==CompanionSpeechMode.Automatic&&(reply||!display.HasAnchor(owner)))display.WriteChat();
    }
    void SetMessage(string text,int offset){
        // Validated spans refer to the complete plain reply, including which
        // occurrence was an item. Paging never re-matches ordinary words.
        text=CompanionDialogueItems.Decorate(text,items,offset);
        if(offset==0)text+=annotation;
        message.NewMessage(text,guide?Math.Max(Main.PlayerOverheadChatMessageDisplayTime,Math.Min(720,text.Length*5)):Main.PlayerOverheadChatMessageDisplayTime);
        message.color=Color.SandyBrown;
        // Vanilla player chat has no width limit. Reuse its chat wrapping for
        // longer localized callouts, keeping the full text and native snippets.
        if(message.messageSize.X>360f){
            var lines=Utils.WordwrapStringSmart(text,Color.White,FontAssets.MouseText.Value,360,int.MaxValue);
            var snippets=new List<TextSnippet>();
            foreach(var line in lines){
                if(snippets.Count>0)snippets.Add(new TextSnippet("\n"));
                snippets.AddRange(line);
            }
            message.snippets=snippets.ToArray();
            message.messageSize=ChatManager.GetStringSize(FontAssets.MouseText.Value,message.snippets,Vector2.One);
        }
    }

    public override void Load(){if(!Main.dedServ)On_Main.DrawPlayerChatBubbles+=Draw;}
    public override void Unload(){On_Main.DrawPlayerChatBubbles-=Draw;Clear();}
    public override void OnWorldUnload()=>Clear();
    void Clear(){message=default;anchor=null;chatLine=null;annotation=null;logged=false;guide=false;reply=false;longReply=false;items=Array.Empty<CompanionDialogueItems.Mention>();pages.Clear();}

    bool HasAnchor(CompanionPlayer owner)=>anchor is {active:true} && anchor.identity==identity &&
        owner.Cat==anchor && !CompanionRestVisual.Hidden(owner.Vitals);

    void WriteChat(){
        // One receipt per utterance, shared by every display mode. Moving back
        // and forth, multiple draws, and changing modes must not copy it again.
        if(logged||chatLine==null)return;
        logged=true;
        Main.NewText(chatLine,Color.SandyBrown);
    }

    public override void PostUpdateEverything(){
        if(Main.dedServ||message.timeLeft<=0)return;
        var owner=(anchor?.ModProjectile as CompanionCat)?.State??Main.LocalPlayer.Palico();
        if(Main.gameMenu||!ModContent.GetInstance<CompanionConfig>().Chatter||!owner.Enabled||owner.Stowed){Clear();return;}
        if(Mode is CompanionSpeechMode.Chat or CompanionSpeechMode.Both||Mode==CompanionSpeechMode.Automatic&&reply)WriteChat();
        if(!HasAnchor(owner)){
            if(Mode==CompanionSpeechMode.Automatic)WriteChat();
            Clear();return;
        }
        if(--message.timeLeft==0){if(pages.Count>0){var page=pages.Dequeue();SetMessage(page.Text,page.Offset);}else Clear();}
    }

    Vector2 Position(){
        // The same UI-scale batch and world projection used by player chat.
        // Reserve a stable lane for emotes so text never jumps when one closes.
        Vector2 head=new(anchor.Bottom.X,CompanionSpriteLayout.HeadY(anchor));
        Vector2 at=head.ToScreenPosition();
        at-=new Vector2(message.messageSize.X/2f,message.messageSize.Y+2f+
            (ModContent.GetInstance<CompanionConfig>().Emotes?36f:0f));
        if(Main.LocalPlayer.gravDir==-1f)at.Y=Main.screenHeight/Main.UIScale-at.Y-message.messageSize.Y;
        return at.Floor();
    }

    bool FitsOnScreen(Vector2 at){
        Vector2 size=new(Main.screenWidth/Main.UIScale,Main.screenHeight/Main.UIScale);
        Vector2 center=anchor.Center.ToScreenPosition();
        if(Main.LocalPlayer.gravDir==-1f)center.Y=size.Y-center.Y;
        // Test the actual projected text, including its outline, rather than
        // distance from the player: zoom, camera movement and UI scale matter.
        const float border=2f;
        return center.X>=0&&center.Y>=0&&center.X<size.X&&center.Y<size.Y &&
            at.X>=border&&at.Y>=border&&at.X+message.messageSize.X+border<=size.X&&
            at.Y+message.messageSize.Y+border<=size.Y;
    }

    bool Present(out Vector2 at){
        at=default;
        if(message.timeLeft<=0||Main.gameMenu||!ModContent.GetInstance<CompanionConfig>().Chatter)return false;
        var owner=(anchor?.ModProjectile as CompanionCat)?.State??Main.LocalPlayer.Palico();
        if(!owner.Enabled||owner.Stowed)return false;
        if(Mode is CompanionSpeechMode.Chat or CompanionSpeechMode.Both||Mode==CompanionSpeechMode.Automatic&&reply)WriteChat();
        if(!HasAnchor(owner)){
            if(Mode==CompanionSpeechMode.Automatic)WriteChat();
            return false;
        }
        at=Position();
        if(Mode==CompanionSpeechMode.Chat||Mode==CompanionSpeechMode.Automatic&&reply&&longReply)return false;
        if(Mode==CompanionSpeechMode.Automatic&&!FitsOnScreen(at)){WriteChat();return false;}
        return true;
    }

    void Draw(On_Main.orig_DrawPlayerChatBubbles orig,Main self){
        orig(self);
        // Evaluate visibility with the finalized drawing camera, not the
        // previous frame's projection during a simulation update.
        if(!Present(out Vector2 at))return;
        ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch,FontAssets.MouseText.Value,
            message.snippets,at,0f,message.color,Vector2.Zero,Vector2.One,out _);
    }
}
