using System;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Transient owner-only presentation, separate from saved equipment/cooldowns.
// Native actions report real contributions; scanning and failed attempts do not.
public sealed class TrainingWorkFeedback : ModPlayer {
    internal const byte NoticeKind=4;
    const uint Interval=90;
    struct Cell {
        internal int Kind;
        internal uint ShownAt,SentAt;
        internal bool Sent;
    }
    Cell[] cells;
    public override void Initialize()=>cells=new Cell[2];
    static ref Cell For(CompanionPlayer s)=>ref s.Player.GetModPlayer<TrainingWorkFeedback>().cells[s.Slot];

    internal static void Trigger(CompanionPlayer s,int equipment){
        if(CompanionNetwork.Client||!TrainingCatalog.WorkGear(equipment)||!s.Training.Work(equipment)||!s.Training.Active(s))return;
        ref var feedback=ref For(s);
        uint now=Main.GameUpdateCount;
        // Coalesce bursts (tree drops, chain mining, multi-item boss rewards).
        // This gates feedback only, never the underlying equipment benefit.
        if(feedback.Sent&&now-feedback.SentAt<Interval)return;
        feedback.Sent=true;feedback.SentAt=now;
        if(CompanionNetwork.Server)CompanionNetwork.TrainingEffect(s,NoticeKind,equipment);
        else Present(s,equipment);
    }
    internal static void Present(CompanionPlayer s,int equipment){
        if(!TrainingCatalog.WorkGear(equipment)||!s.Training.Work(equipment))return;
        ref var feedback=ref For(s);
        feedback.Kind=equipment;feedback.ShownAt=Main.GameUpdateCount;
    }
    internal static float Strength(CompanionPlayer s,int equipment){
        ref var feedback=ref For(s);
        uint elapsed=Main.GameUpdateCount-feedback.ShownAt;
        if(feedback.Kind!=equipment||!s.Training.Work(equipment)||!s.Training.Active(s))return 0;
        // Quick rise, quiet fade; no repeated sounds, scaling, or timer label.
        return TrainingHudFeedback.Pulse(elapsed);
    }
}
