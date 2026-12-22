using System;
using Terraria;
using Terraria.ModLoader;
namespace PalicoCompanion.Systems;

// A projectile slot/identity may be reused. A server-issued lifetime token
// distinguishes its replacement from a delayed update for the old companion.
public sealed class CompanionRoster:ModSystem {
    static ulong serial;
    internal const int Stride=256, Capacity=2*Stride;
    static readonly ulong[] expected=new ulong[Capacity],stamp=new ulong[Capacity],highest=new ulong[Capacity];
    static readonly bool[] known=new bool[Capacity];
    internal static Player Owner(int owner)=>CompanionNativeUse.Current?.State.Player.whoAmI==owner?CompanionNativeUse.Current.State.Player:Main.player[owner];
    // Lookups from loot and healing must never recruit a partner or follow UI selection.
    internal static CompanionPlayer Resolve(int index){
        if((uint)index>=Capacity||index%Stride>=Main.maxPlayers)return null;
        var player=Owner(index%Stride);
        if(!player.active)return null;
        var lead=player.GetModPlayer<CompanionPlayer>();
        return index<Stride?lead:lead.Partner;
    }
    internal static ulong Next(int slot)=>(++serial<<1)|(uint)slot;
    internal static bool Retired(int owner,ulong token)=>RetiredAt(owner+(int)(token&1)*Stride,token);
    static bool RetiredAt(int owner,ulong token)=>known[owner]&&(expected[owner]==0?token<=highest[owner]:token<expected[owner]);
    public override void OnWorldLoad(){serial=0;Array.Clear(expected);Array.Clear(stamp);Array.Clear(highest);Array.Clear(known);}
    internal static void Confirm(int owner,ulong token,ulong time){
        if(!CompanionNetwork.Client||owner<0||owner>=known.Length||time<stamp[owner])return;
        stamp[owner]=time;expected[owner]=token;highest[owner]=Math.Max(highest[owner],token);known[owner]=true;Prune(owner);
    }
    internal static bool Observe(CompanionCat cat,ulong time){
        int owner=cat.RosterIndex;ulong token=cat.NetworkInstance;
        if(token==0||known[owner]&&token!=expected[owner]&&(time<stamp[owner]||time==stamp[owner]&&token<expected[owner])){cat.Projectile.active=false;return false;}
        if(!known[owner]||time>=stamp[owner]){stamp[owner]=time;expected[owner]=token;highest[owner]=Math.Max(highest[owner],token);known[owner]=true;}
        Prune(owner,cat.Projectile);return cat.Projectile.active;
    }
    static void Prune(int owner,Projectile preferred=null){
        foreach(var p in Main.projectile)if(p.active&&p.ModProjectile is CompanionCat c&&c.RosterIndex==owner){
            if(!Main.player[c.OwnerIndex].active||known[owner]&&(expected[owner]==0||c.NetworkInstance!=expected[owner])||preferred!=null&&p!=preferred)
                p.active=false; // Replica retirement must not send a Kill to the server.
        }
    }
    public override void PostUpdateEverything(){if(CompanionNetwork.Client&&!Main.gameMenu)for(int i=0;i<known.Length;i++)if(known[i])Prune(i);}
}
