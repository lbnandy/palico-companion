using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Overhaul stores gun modules, the selected fish and the umbrella's charms on the character.
public sealed class OverhaulLegendLoadout : ModSystem {
    internal const byte FishSelectionPacket = 205;
    static ModPlayer shpc, halibut;
    static FieldInfo modules, selected, cooldown, skillId, held;
    static PropertyInfo id;
    static IDictionary registry;
    static Func<Player,object> fishPlayer;
    static Func<object,object,Player,bool> updateFish;
    static ModPlayer talismanHost;
    static Func<ModPlayer,object> rope;
    static Func<object,int> ropeVersion;
    static Action<object,object> copyRope;
    static int umbrellaType;
    static int shpcType, halibutType;
    static bool Ready => registry != null && fishPlayer != null;

    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("CalamityOverhaul",out var mod))return;
        if(mod.TryFind<ModPlayer>("SHPCPlayer",out shpc) && mod.TryFind<ModItem>("SHPCItem",out var gun)){
            modules=shpc.GetType().GetField("Modules");
            if(modules?.FieldType==typeof(Item[]))shpcType=gun.Type;
        }
        if(mod.TryFind<ModPlayer>("HalibutSave",out halibut) && mod.TryFind<ModItem>("HalibutItem",out var fish)){
            selected=halibut.GetType().GetField("FishSkill");
            var skill=selected?.FieldType;
            var state=mod.Code.GetType("CalamityOverhaul.Content.LegendWeapon.HalibutLegend.HalibutPlayer");
            var getter=mod.Code.GetType("CalamityOverhaul.CWRUtils")?.GetMethod("TryGetHalibutPlayer",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
            // Later Overhaul versions use InnoVault's per-player override lookup directly.
            if(getter==null && state!=null && ModLoader.TryGetMod("InnoVault",out var vault)){
                getter=vault.Code.GetType("InnoVault.VaultUtils")?.GetMethods().FirstOrDefault(m=>
                    m.Name=="TryGetOverride" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length==1 &&
                    m.GetParameters() is [{ParameterType:var player},{ParameterType:var result}] &&
                    player==typeof(Player) && result==m.GetGenericArguments()[0].MakeByRefType() &&
                    m.GetGenericArguments()[0].GetGenericParameterConstraints().All(c=>c.IsAssignableFrom(state)))?.MakeGenericMethod(state);
            }
            var tick=state==null?null:skill?.GetMethod("UpdateCooldown",new[]{state,typeof(Player)});
            id=skill?.GetProperty("ID");cooldown=skill?.GetField("Cooldown");
            skillId=state?.GetField("SkillID");held=state?.GetField("HeldHalibut");
            if(getter?.ReturnType==typeof(bool) && getter.GetParameters() is [{ParameterType:var first},{ParameterType:var second}]
                && first==typeof(Player) && state!=null && second==state.MakeByRefType() && tick?.ReturnType==typeof(bool)
                && id?.PropertyType==typeof(int) && cooldown?.FieldType==typeof(int) && skillId?.FieldType==typeof(int) && held?.FieldType==typeof(bool)
                && skill.GetField("IDToInstance")?.GetValue(null) is IDictionary registered){
                var p=Expression.Parameter(typeof(Player));var native=Expression.Variable(state);
                fishPlayer=Expression.Lambda<Func<Player,object>>(Expression.Block(new[]{native},Expression.Call(getter,p,native),Expression.Convert(native,typeof(object))),p).Compile();
                var f=Expression.Parameter(typeof(object));var h=Expression.Parameter(typeof(object));
                updateFish=Expression.Lambda<Func<object,object,Player,bool>>(Expression.Call(Expression.Convert(f,skill),tick,Expression.Convert(h,state),p),f,h,p).Compile();
                registry=registered;halibutType=fish.Type;
            }
        }
        if(mod.TryFind<ModPlayer>("KikasaTalismanPlayer",out talismanHost) && mod.TryFind<ModItem>("KikasaItem",out var umbrella)){
            var host=talismanHost.GetType();
            var store=host.GetProperty("Talismans",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            var version=store?.PropertyType.GetProperty("Version");
            var copy=store?.PropertyType.GetMethod("CopyFrom",new[]{store.PropertyType});
            if(store?.CanRead==true && version?.PropertyType==typeof(int) && copy?.ReturnType==typeof(void)){
                var player=Expression.Parameter(typeof(ModPlayer));var to=Expression.Parameter(typeof(object));var from=Expression.Parameter(typeof(object));
                rope=Expression.Lambda<Func<ModPlayer,object>>(Expression.Property(Expression.Convert(player,host),store),player).Compile();
                ropeVersion=Expression.Lambda<Func<object,int>>(Expression.Property(Expression.Convert(from,store.PropertyType),version),from).Compile();
                copyRope=Expression.Lambda<Action<object,object>>(Expression.Call(Expression.Convert(to,store.PropertyType),copy,Expression.Convert(from,store.PropertyType)),to,from).Compile();
                umbrellaType=umbrella.Type;
            }
        }
        if(shpcType!=0||Ready||umbrellaType!=0){
            CompanionCrossMod.BeforeReset+=Prepare;
            CompanionCrossMod.UpdateEquipment+=Tick;
            CompanionCrossMod.UpdateInheritedStatus+=Tick;
        }
    }

    static void Prepare(CompanionNativeUse use){
        var actor=use.Actor;
        var data=actor.GetModPlayer<OverhaulLegendSelection>();
        if(umbrellaType!=0 && actor.HeldItem.type==umbrellaType){
            var source=rope(use.State.Player.GetModPlayer(talismanHost));
            int version=ropeVersion(source);
            if(!ReferenceEquals(data.RopeSource,source)||data.RopeVersion!=version){
                copyRope(rope(actor.GetModPlayer(talismanHost)),source);
                data.RopeSource=source;data.RopeVersion=version;
            }
        }
        bool gun=shpcType!=0 && actor.HeldItem.type==shpcType;
        if(gun || data.HasModules){
            var from=(Item[])modules.GetValue(use.State.Player.GetModPlayer(shpc));
            var to=(Item[])modules.GetValue(actor.GetModPlayer(shpc));
            for(int i=0;i<to.Length;i++){
                int type=gun && i<from.Length ? from[i]?.type??0 : 0;
                // A barrel can keep heat, shot counters and collections on the item instance.
                if((to[i]?.type??0)!=type)to[i]=new Item(type);
            }
            data.HasModules=gun;
        }
        if(!Ready)return;
        bool holding=actor.HeldItem.type==halibutType;
        if(!holding && !data.HeldFish)return;
        data.NativeFishPlayer??=fishPlayer(actor);
        if(data.NativeFishPlayer==null)return;
        int chosen=holding?Selection(use.State.Player):0;
        if(data.HeldFish!=holding || data.ActiveId!=chosen){
            held.SetValue(data.NativeFishPlayer,holding);
            skillId.SetValue(data.NativeFishPlayer,chosen);
            data.HeldFish=holding;data.ActiveId=chosen;
            data.ActiveFish=null;
            if(chosen!=0 && registry[chosen] is {} template){
                data.Skills??=new();
                if(!data.Skills.TryGetValue(chosen,out data.ActiveFish)){
                    data.ActiveFish=Activator.CreateInstance(template.GetType(),true);
                    data.Skills.Add(chosen,data.ActiveFish);
                }
            }
        }
    }

    static int Selection(Player owner){
        if(CompanionNetwork.Server || CompanionNetwork.Client && owner.whoAmI!=Main.myPlayer)
            return owner.GetModPlayer<OverhaulLegendSelection>().RemoteId;
        return selected.GetValue(owner.GetModPlayer(halibut)) is {} skill?(int)id.GetValue(skill):0;
    }

    static void Tick(CompanionNativeUse use){
        var data=use.Actor.GetModPlayer<OverhaulLegendSelection>();
        if(data.LastUpdate==Main.GameUpdateCount)return;
        data.LastUpdate=Main.GameUpdateCount;
        if(data.HasModules)use.Actor.GetModPlayer(shpc).PostUpdate();
        if(umbrellaType!=0 && use.Actor.HeldItem.type==umbrellaType)use.Actor.GetModPlayer(talismanHost).PreUpdate();
        if(data.ActiveFish==null || CompanionNetwork.Client || !use.State.Combat)return;
        if(updateFish(data.ActiveFish,data.NativeFishPlayer,use.Actor)){
            int remaining=(int)cooldown.GetValue(data.ActiveFish);
            if(remaining>0)cooldown.SetValue(data.ActiveFish,remaining-1);
        }
    }

    // FishSkill.GetT and the gun's firing hooks resolve a shared instance by ID.
    // Expose the actor's own instance only during its native item/projectile execution.
    internal readonly struct FishScope {
        readonly object key,previous;
        public FishScope(CompanionNativeUse use){
            if(!Ready || use.Actor.HeldItem.type!=halibutType)return;
            var data=use.Actor.GetModPlayer<OverhaulLegendSelection>();
            if(data.ActiveFish==null)return;
            key=data.ActiveId;previous=registry[key];registry[key]=data.ActiveFish;
        }
        public void Restore(){if(key!=null)registry[key]=previous;}
    }

    internal static void SyncSelection(OverhaulLegendSelection data){
        if(!Ready || !CompanionNetwork.Client || data.Player.whoAmI!=Main.myPlayer || !data.Player.GetModPlayer<CompanionPlayer>().NetReady)return;
        int current=Selection(data.Player);
        if(current==data.RemoteId)return;
        data.RemoteId=current;Send(data);
    }
    internal static void Send(OverhaulLegendSelection data,int to=-1,int ignore=-1){
        var packet=ModContent.GetInstance<PalicoCompanion>().GetPacket();
        packet.Write(FishSelectionPacket);packet.Write((byte)data.Player.whoAmI);packet.Write(data.RemoteId);packet.Send(to,ignore);
    }
    internal static void Receive(BinaryReader reader,int sender){
        int owner=reader.ReadByte(), value=reader.ReadInt32();
        if(!Ready||owner>=Main.maxPlayers||!Main.player[owner].active||CompanionNetwork.Server&&sender!=owner||value!=0&&!registry.Contains(value))return;
        var data=Main.player[owner].GetModPlayer<OverhaulLegendSelection>();data.RemoteId=value;
        if(CompanionNetwork.Server)Send(data,-1,sender);
    }
    public override void Unload(){
        CompanionCrossMod.BeforeReset-=Prepare;CompanionCrossMod.UpdateEquipment-=Tick;CompanionCrossMod.UpdateInheritedStatus-=Tick;
        modules=selected=cooldown=skillId=held=null;id=null;registry=null;fishPlayer=null;updateFish=null;shpc=halibut=null;
        shpcType=halibutType=0;
        umbrellaType=0;talismanHost=null;rope=null;ropeVersion=null;copyRope=null;
    }
}

public sealed class OverhaulLegendSelection : ModPlayer {
    public override bool IsLoadingEnabled(Mod mod)=>ModLoader.HasMod("CalamityOverhaul");
    internal bool HasModules,HeldFish;
    internal int RemoteId,ActiveId;
    internal uint LastUpdate=uint.MaxValue;
    public override void OnEnterWorld(){if(CompanionNetwork.Client)RemoteId=-1;}
    internal object NativeFishPlayer,ActiveFish;
    internal object RopeSource;
    internal int RopeVersion;
    internal Dictionary<int,object> Skills;
    public override void PostUpdate()=>OverhaulLegendLoadout.SyncSelection(this);
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer){
        if(CompanionNetwork.Server && RemoteId!=0)OverhaulLegendLoadout.Send(this,toWho,fromWho);
    }
}
