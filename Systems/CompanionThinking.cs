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
    static Projectile cat;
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
        On_EmoteBubble.GetPosition+=PositionAtHead;
    }
    public override void Unload(){
        if(!Main.dedServ){On_EmoteBubble.DrawAll-=DrawAll;On_EmoteBubble.Draw-=ObserveNativeBubble;On_EmoteBubble.GetPosition-=PositionAtHead;}
        Clear();update=null;draw=null;
    }
    public override void OnWorldUnload()=>Clear();
    static void ClearVisual(){bubble=null;cat=null;reacting=null;remaining=0;}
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
            cat=owner.Cat;
            bubble=new EmoteBubble(emotion,new WorldUIAnchor(cat),180);
            EmoteBubbleLoader.OnSpawn(bubble);
        }
        update(bubble);bubble.lifeTime=thinking!=null?Math.Max(120,bubble.lifeTime):Math.Min(bubble.lifeTime,--remaining);
    }
    static Vector2 PositionAtHead(On_EmoteBubble.orig_GetPosition orig,EmoteBubble self,out SpriteEffects effect){
        Vector2 position=orig(self,out effect);
        if(self.anchor.entity is Projectile { ModProjectile: CompanionCat } entity)
            position.Y+=CompanionSpriteLayout.HeadY(entity)-entity.VisualPosition.Y;
        return position;
    }
    static void ObserveNativeBubble(On_EmoteBubble.orig_Draw orig,EmoteBubble self,SpriteBatch sb){
        if(bubble!=null&&self!=bubble&&self.lifeTime>6&&self.anchor.entity is Projectile entity&&
            (entity==cat||Vector2.DistanceSquared(entity.Bottom,cat.Bottom)<16*16))occupied=true;
        orig(self,sb);
    }
    static void DrawAll(On_EmoteBubble.orig_DrawAll orig,SpriteBatch sb){
        occupied=false;orig(sb);
        if(bubble!=null&&!occupied)draw(bubble,sb);
    }
}
