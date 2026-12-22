using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

[ExtendsFromMod("FargowiltasSouls")]
public sealed class FargoProjectileBridge : ModSystem {
    public override void PostSetupContent(){
        if(Main.dedServ&&ModContent.TryFind<GlobalProjectile>("FargowiltasSouls/SpearRework",out var spear)){
            var swing=spear.GetType().GetMethod("ReworkedSpearSwing",BindingFlags.Public|BindingFlags.Static);
            if(swing!=null)MonoModHooks.Modify(swing,ServerSpearSize);
        }
        if(!ModContent.TryFind<ModProjectile>("FargowiltasSouls/HallowSword",out var sword))return;
        void Bind(string name,ILContext.Manipulator patch){
            var method=sword.GetType().GetMethod(name,BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly);
            if(method!=null)MonoModHooks.Modify(method,patch);
        }
        Bind(nameof(ModProjectile.ReceiveExtraAI),ReadSlashRotation);
        if(Main.dedServ){
            Bind(nameof(ModProjectile.AI),ServerMinionWidth);
            Bind(nameof(ModProjectile.Colliding),ServerMinionWidth);
        }
    }

    // Dedicated servers have no projectile textures. Substitute dimensions
    // only for companion shots, preserving Fargo's scale and collision math.
    static void ServerSpearSize(ILContext il){
        var c=new ILCursor(il);
        if(!c.TryGotoNext(ProjectileTextures,i=>i.MatchLdarg(0),i=>i.MatchLdfld<Projectile>(nameof(Projectile.type)),
            i=>i.OpCode==OpCodes.Ldelem_Ref,i=>i.Operand is MethodReference {Name:"op_Explicit"},
            i=>i.MatchCall(typeof(Utils),nameof(Utils.Size))))return;
        SubstituteFrame(c,(Projectile p)=>p,frame=>frame.Size());
    }
    static void ServerMinionWidth(ILContext il){
        var c=new ILCursor(il);
        if(!c.TryGotoNext(ProjectileTextures,i=>i.MatchLdarg(0),i=>i.MatchCall<ModProjectile>("get_Type"),
            i=>i.OpCode==OpCodes.Ldelem_Ref,i=>i.Operand is MethodReference {Name:"get_Value"},
            i=>i.MatchCallvirt<Texture2D>("get_Width")))return;
        SubstituteFrame(c,(ModProjectile m)=>m.Projectile,frame=>frame.Width);
    }
    static bool ProjectileTextures(Instruction i)=>i.MatchLdsfld(typeof(TextureAssets),nameof(TextureAssets.Projectile));
    static void SubstituteFrame<T,TValue>(ILCursor c,Func<T,Projectile> shot,Func<Rectangle,TValue> measure){
        var original=c.Next;
        var resume=c.Context.Instrs[c.Index+6];
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<T,bool>>(value=>CompanionOwnedShot.Of(shot(value))!=null);
        c.Emit(OpCodes.Brfalse,original);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<T,TValue>>(value=>measure(CompanionGrip.ProjectileFrame(shot(value))));
        c.Emit(OpCodes.Br,resume);
    }
    static void ReadSlashRotation(ILContext il){
        // Fargo writes a float. Reading a character shifts the shared stream
        // before GlobalProjectile receives ownership, so fix the read on both peers.
        var c=new ILCursor(il);
        if(!c.TryGotoNext(i=>i.MatchCallvirt<BinaryReader>(nameof(BinaryReader.Read))&&
            i.Operand is MethodReference {Parameters.Count:0},i=>i.OpCode==OpCodes.Conv_R4,
            i=>i.OpCode==OpCodes.Stfld&&i.Operand is FieldReference {Name:"SlashPosRot",FieldType.MetadataType:MetadataType.Single}))return;
        c.RemoveRange(2);
        c.Emit(OpCodes.Callvirt,typeof(BinaryReader).GetMethod(nameof(BinaryReader.ReadSingle),Type.EmptyTypes));
    }
}
