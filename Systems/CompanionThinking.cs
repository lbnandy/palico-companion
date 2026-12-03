using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// A private presentation bubble, never inserted into the network ID dictionary.
// NewBubble is server-only in multiplayer; reuse the native instance animation
// and drawing instead of changing netMode or synchronizing private chat state.
public sealed class CompanionThinking : ModSystem {
    static EmoteBubble bubble;
    static Projectile cat,anchor;
    static Action<EmoteBubble> update;
    static Action<EmoteBubble,SpriteBatch> draw;
    static bool occupied;
    static CompanionPlayer reacting;
    static int reaction,remaining;
    static CompanionPlayer lastOwner;
    static int lastReaction;
    static long lastReactionAt;
    public override void Load(){
        if(Main.dedServ)return;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        update=typeof(EmoteBubble).GetMethod("Update",flags).CreateDelegate<Action<EmoteBubble>>();
        draw=typeof(EmoteBubble).GetMethod("Draw",flags).CreateDelegate<Action<EmoteBubble,SpriteBatch>>();
        On_EmoteBubble.DrawAll+=DrawAll;
        On_EmoteBubble.Draw+=ObserveNativeBubble;
    }
    public override void Unload(){
        if(!Main.dedServ){On_EmoteBubble.DrawAll-=DrawAll;On_EmoteBubble.Draw-=ObserveNativeBubble;}
        Clear();update=null;draw=null;
    }
    public override void OnWorldUnload()=>Clear();
    static void ClearVisual(){bubble=null;cat=null;anchor=null;reacting=null;remaining=0;}
    internal static void Clear(){ClearVisual();lastOwner=null;lastReactionAt=0;}
    internal static void React(CompanionPlayer owner,string emotion){
        int id=emotion switch {"happy"=>EmoteID.EmoteHappiness,"sad"=>EmoteID.EmoteSadness,"confused"=>EmoteID.EmoteConfused,
            "alert"=>EmoteID.EmotionAlert,"sleepy"=>EmoteID.EmoteSleep,"love"=>EmoteID.EmotionLove,_=>-1};
        if(id<0||!CompanionExpression.EmotesEnabled(owner)){ClearVisual();return;}
        long now=Environment.TickCount64;
        if(lastOwner==owner&&lastReaction==id&&now-lastReactionAt<6000){
            if(reacting!=owner)ClearVisual();
            return;
        }
        lastOwner=owner;lastReaction=id;lastReactionAt=now;
        ClearVisual();reacting=owner;reaction=id;remaining=150;
    }
    public override void PostUpdateEverything(){
        var thinking=CompanionLlmDialogue.ThinkingOwner;
        if(thinking!=null){reacting=null;remaining=0;}
        var owner=thinking??(remaining>0&&CompanionLlmDialogue.Available(reacting)?reacting:null);
        if(owner==null||!CompanionExpression.EmotesEnabled(owner)||CompanionRestVisual.Hidden(owner.Vitals)){ClearVisual();return;}
        int emotion=thinking!=null?EmoteID.DebuffSilence:reaction;
        if(bubble==null||cat!=owner.Cat||bubble.emote!=emotion){
            cat=owner.Cat;anchor=new Projectile();
            bubble=new EmoteBubble(emotion,new WorldUIAnchor(anchor),180);
            EmoteBubbleLoader.OnSpawn(bubble);
        }
        anchor.width=cat.width;anchor.height=CompanionSpriteLayout.StandingHeight;
        anchor.Bottom=cat.Bottom+new Vector2(0,cat.gfxOffY);anchor.direction=cat.direction;
        update(bubble);bubble.lifeTime=thinking!=null?Math.Max(120,bubble.lifeTime):Math.Min(bubble.lifeTime,--remaining);
    }
    static void ObserveNativeBubble(On_EmoteBubble.orig_Draw orig,EmoteBubble self,SpriteBatch sb){
        if(bubble!=null&&self!=bubble&&self.lifeTime>6&&self.anchor.entity is Projectile entity&&
            (entity==cat||Vector2.DistanceSquared(entity.Bottom,anchor.Bottom)<16*16))occupied=true;
        orig(self,sb);
    }
    static void DrawAll(On_EmoteBubble.orig_DrawAll orig,SpriteBatch sb){
        occupied=false;orig(sb);
        if(bubble!=null&&!occupied)draw(bubble,sb);
    }
}
