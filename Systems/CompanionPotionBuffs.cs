using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

// Potion sources come from item metadata. Stations and recovery auras
// follow the owner's active buffs, including portable sources.
public sealed class CompanionPotionBuffs : ModSystem {
    static readonly HashSet<int> potions=new();
    internal static readonly Dictionary<int,HashSet<int>> WeaponForms=new();
    public override void PostSetupContent(){
        potions.Clear();
        potions.UnionWith(new[]{
            BuffID.Sharpened,BuffID.AmmoBox,BuffID.Clairvoyance,BuffID.Bewitched,BuffID.WarTable,
            BuffID.Campfire,BuffID.HeartLamp,BuffID.StarInBottle
        });
        foreach(var item in ContentSamples.ItemsByType.Values){
            int type=item.buffType;
            // Consumption and buff metadata define the benefit. Modded potion
            // bundles can use an eating/holding animation instead of drinking.
            if(!item.consumable||item.buffTime<=0||type<=0||
                ItemID.Sets.IsFood[item.type]||Main.debuff[type]||Main.vanityPet[type]||Main.lightPet[type]||
                BuffID.Sets.IsFedState[type]||BuffID.Sets.TimeLeftDoesNotDecrease[type]||BuffID.Sets.BasicMountData[type]!=null)continue;
            potions.Add(type);
        }
    }
    public override void Unload(){
        potions.Clear();
        WeaponForms.Clear();
    }

    internal sealed class Sharing {
        readonly HashSet<int> borrowed=new();
        internal void Update(Player actor,Player owner,bool enabled){
            // Only reclaim our short-lived entries. An independently applied
            // longer buff remains the cat's own even when sharing is switched off.
            foreach(int type in borrowed){
                int index=actor.FindBuffIndex(type);
                if(index>=0&&actor.buffTime[index]<=2)actor.DelBuff(index);
            }
            borrowed.Clear();
            // A weapon's selected form is independent of potion sharing.
            WeaponForms.TryGetValue(actor.HeldItem.type,out var forms);
            if(!enabled&&forms==null)return;
            for(int i=0;i<owner.buffType.Length;i++){
                int type=owner.buffType[i];
                if(owner.buffTime[i]<=0)continue;
                if(forms?.Contains(type)!=true&&(!enabled||!potions.Contains(type)))continue;
                if(actor.HasBuff(type)||actor.buffImmune[type])continue;
                // Native AddBuff replaces other flasks. Sharing must not erase
                // an imbue the cat already has from its own equipment or potion.
                if(Main.meleeBuff[type]&&System.Array.Exists(actor.buffType,b=>b>0&&Main.meleeBuff[b]))continue;
                // Never evict equipment buffs or debuffs to make room. The
                // owner's native buff sync supplies presence, not remote timers.
                if(System.Array.IndexOf(actor.buffType,0)<0)break;
                actor.AddBuff(type,2,quiet:true);
                if(actor.HasBuff(type))borrowed.Add(type);
            }
        }
    }
}
