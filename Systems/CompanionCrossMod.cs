using System;
using System.Linq.Expressions;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Localization;

namespace PalicoCompanion.Systems;

internal readonly record struct CompanionSentryPlacement(Vector2? Point,int Carried);

public sealed class CompanionCrossMod:ModSystem {
    internal static void HookProjectilePreAI(string modName,string typeName,
        Func<Func<GlobalProjectile,Projectile,bool>,GlobalProjectile,Projectile,bool> hook){
        if(!ModLoader.TryGetMod(modName,out var mod))return;
        var type=mod.Code.GetType(typeName);
        if(type==null||!typeof(GlobalProjectile).IsAssignableFrom(type))return;
        var method=type.GetMethod(nameof(GlobalProjectile.PreAI),new[]{typeof(Projectile)});
        if(method?.DeclaringType==type&&method.ReturnType==typeof(bool))MonoModHooks.Add(method,hook);
    }

    internal static Func<float> InfernoOpacity;
    internal static Func<float> SupportProgression;
    internal static Action<Player> InitializeActor;
    internal static Action<Player,Vector2> PrepareActor;
    internal static Action<System.IO.BinaryReader,int> CiveDefaults;
    internal const byte CiveDefaultsPacket=202;
    // Optional non-combat respawn limits, queried without running death hooks.
    internal static Func<int,int> PeacefulRespawnLimit;
    internal static int PeacefulRespawnTicks(int normal){
        int limit=normal;
        if(PeacefulRespawnLimit!=null)foreach(Func<int,int> cap in PeacefulRespawnLimit.GetInvocationList())
            limit=Math.Min(limit,Math.Clamp(cap(normal),1,normal));
        return limit;
    }
    internal static Func<Item,bool> SupportTool,SafeThrow;
    internal static bool AllowsThrow(Item item){
        if(SafeThrow==null)return false;
        foreach(Func<Item,bool> accepts in SafeThrow.GetInvocationList())if(accepts(item))return true;
        return false;
    }
    internal static Action<CompanionNativeUse> UpdateResources;
    internal static Action<CompanionNativeUse,CompanionStats> CaptureResources;
    internal static Func<Item,bool> UsesInspiration;
    internal static Action<CompanionNativeUse> UpdateEquipment;
    internal static Func<CompanionNativeUse,CompanionSentryPlacement?> SentryPlacement;
    internal static Func<CompanionPlayer,Item,int,bool> ArmAccepts;
    internal static Func<CompanionPlayer,bool> ArmLayoutAvailable;
    internal static Func<Rectangle> ArmLayoutBounds;
    internal static Func<Point,bool> ArmLayoutBlocks;
    internal static Action<Microsoft.Xna.Framework.Graphics.SpriteBatch,CompanionPlayer,Point,bool> ArmLayoutOverlay;
    internal static Func<Microsoft.Xna.Framework.Graphics.SpriteBatch,CompanionPlayer,Rectangle,Rectangle,Point,bool,bool,bool> ArmLayoutUI;
    internal static CompanionSentryPlacement? SentryPoint(CompanionNativeUse use){
        if(SentryPlacement!=null)foreach(Func<CompanionNativeUse,CompanionSentryPlacement?> place in SentryPlacement.GetInvocationList())
            if(place(use) is {} point)return point;
        return null;
    }
    internal static Action<CompanionNativeUse> UpdateInheritedStatus;
    internal static Action<Player,Player,float> InheritStats;
    internal static Action<CompanionNativeUse> BeforeReset;
    internal static Func<CompanionNativeUse,Player> SupportTarget;
    internal static Func<CompanionNativeUse,bool> ResourceReady;
    internal static bool ResourcesReady(CompanionNativeUse use){
        if(ResourceReady==null)return true;
        foreach(Func<CompanionNativeUse,bool> ready in ResourceReady.GetInvocationList())if(!ready(use))return false;
        return true;
    }
    internal static Action<CompanionNativeUse> PlanUse;
    internal static Action<CompanionNativeUse> MaintainHeldWeapon;
    // Some weapons use the minion flag for a hand-controlled projectile.
    // They belong to the primary weapon, not to the equipped minion staff.
    internal static readonly System.Collections.Generic.HashSet<int> HeldMinions=new();
    internal static Func<Item,Player,float?> WeaponReach;
    internal delegate void AmmoPreview(Item weapon,Player actor,ref int projectile,ref float speed);
    internal static AmmoPreview PreviewAmmo;
    internal static Func<Projectile,Player,CompanionBallisticProfile?> ProjectileFlight;
    internal static CompanionBallisticProfile? Flight(Projectile projectile,Player actor){
        if(ProjectileFlight!=null)foreach(Func<Projectile,Player,CompanionBallisticProfile?> profile in ProjectileFlight.GetInvocationList())
            if(profile(projectile,actor) is {} flight)return flight;
        return null;
    }
    internal static float? Reach(Item item,Player actor=null){
        if(WeaponReach!=null)foreach(Func<Item,Player,float?> range in WeaponReach.GetInvocationList())
            if(range(item,actor) is float value)return value;
        return null;
    }
    internal static Action<CompanionNativeUse,int,byte,byte,float> WeaponEffect;
    internal static ICompanionStorageProvider Storage;
    internal static Func<Item,Item,int> UsesPerMaterial;
    internal static readonly System.Collections.Generic.List<Func<Item,Projectile,CompanionNativeUse,bool?>> ChargeComplete=new();
    internal static bool? Charged(Item weapon,Projectile shot,CompanionNativeUse use){
        foreach(var charge in ChargeComplete)
            if(charge(weapon,shot,use) is bool complete)return complete;
        return null;
    }
    // Optional metadata only. Actual consumption remains in tML's item hooks.
    internal static Func<Item,int> InfiniteStack;
    internal static Action<Player,Point,int> MinedOre;
    internal static Action<Player,Point,int,int> ExcavateOre;
    internal static bool RecipeCategoryRegistered {get;private set;}
    internal static void ConfigureItemAnimations(Player actor){
        // Look 5.2 introduced a per-player opt-out. A dedicated server has no held-item textures.
        if(Main.dedServ&&ModLoader.TryGetMod("Look",out var look)&&look.Version>=new System.Version(5,2))
            look.Call("SuppressItemAnimations",actor,true);
    }
    static void BindOathbladeAim(){
        if(!ModContent.TryFind<ModPlayer>("MaomaoOathblades/StandaloneOathPlayer",out var input))return;
        // Standalone swords read their own PreUpdate snapshot, even with Calamity loaded.
        // Bind only the aim fields. Running PreUpdate per projectile would tick cooldowns.
        var type=input.GetType();
        var world=type.GetField("mouseWorld");
        var delta=type.GetField("mouseWorldDeltaFromPlayer");
        if(world?.FieldType!=typeof(Vector2)||world.IsStatic||world.IsInitOnly||
           delta?.FieldType!=typeof(Vector2)||delta.IsStatic||delta.IsInitOnly)return;
        var state=Expression.Parameter(typeof(ModPlayer));
        var player=Expression.Convert(state,type);
        var aim=Expression.Parameter(typeof(Vector2));
        var offset=Expression.Parameter(typeof(Vector2));
        var setAim=Expression.Lambda<Action<ModPlayer,Vector2,Vector2>>(Expression.Block(
            Expression.Assign(Expression.Field(player,world),aim),
            Expression.Assign(Expression.Field(player,delta),offset)),state,aim,offset).Compile();
        PrepareActor+=(actor,target)=>setAim(actor.GetModPlayer(input),target,target-actor.MountedCenter);
    }
    public override void PostSetupContent(){
        BindOathbladeAim();
        // Fervent Arms resets its per-player armor bonuses in PreUpdate.
        // The companion runs equipment hooks outside the full player update.
        if(ModContent.TryFind<ModPlayer>("ferventarms/MPlayer",out var ferventPlayer))
            BeforeReset+=use=>use.Actor.GetModPlayer(ferventPlayer).PreUpdate();
        if(Main.dedServ||!ModLoader.TryGetMod("RecipeBrowser",out var recipes))return;
        // Public Recipe Browser API; no reflection into its UI or forced keys.
        var icon=ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>("PalicoCompanion/Assets/Training/HoneyCage");
        var result=recipes.Call("AddItemCategory",Language.ActiveCulture.Name=="zh-Hans"?"呆猫装备":"Palico equipment","",icon,(Predicate<Item>)(item=>item.ModItem is TrainingItem));
        RecipeCategoryRegistered=result is string status&&status=="Success";
    }
    public override void Unload(){SupportProgression=null;PeacefulRespawnLimit=null;InitializeActor=null;PrepareActor=null;CaptureResources=null;UsesInspiration=null;SupportTool=null;SafeThrow=null;UpdateResources=null;UpdateEquipment=null;SentryPlacement=null;ArmAccepts=null;ArmLayoutUI=null;ArmLayoutAvailable=null;ArmLayoutBounds=null;ArmLayoutBlocks=null;ArmLayoutOverlay=null;UpdateInheritedStatus=null;InheritStats=null;BeforeReset=null;SupportTarget=null;ResourceReady=null;PlanUse=null;MaintainHeldWeapon=null;WeaponReach=null;ProjectileFlight=null;PreviewAmmo=null;WeaponEffect=null;Storage=null;UsesPerMaterial=null;ChargeComplete.Clear();HeldMinions.Clear();InfiniteStack=null;MinedOre=null;ExcavateOre=null;RecipeCategoryRegistered=false;CompanionRecovery.Unload();}
}
