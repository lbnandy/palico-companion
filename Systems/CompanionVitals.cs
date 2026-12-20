using System;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace PalicoCompanion.Systems;
// Independent companion health: no player damage or permanent item loss.
public sealed class CompanionVitals {
    public const int LegacyMaxHealth=120, RecoveryTime=1800;
    public int MaxHealth=LegacyMaxHealth, MaxMana=20;
    public int Health=LegacyMaxHealth, Mana=20, Recovery, Immunity, QuietTicks;
    public int RecoveryTotal=600;
    public int RecoveryProgress=>Math.Clamp(RecoveryTotal-Recovery,0,RecoveryTotal);
    public int PotionDelay;
    public int FoodTime,FoodDuration;
    internal int FeedCooldown;
    int foodRegenRemainder,ownerRegenRemainder,ownerLifeRegen;
    bool independentRegen;
    int peacefulRecoveryTicks;
    public int ManaSickness, ManaDelay, LifeCounter, ManaCounter;
    public float LifeSteal=80;
    public float MagicMultiplier=>1f-Player.manaSickLessDmg*Math.Clamp(ManaSickness/(float)Player.manaSickTime,0,Player.manaSickTimeMax/(float)Player.manaSickTime);
    public static int RespawnTicks(bool expert,bool boss=false)=>(expert?900:600)*(boss?2:1);
    public int EffectiveDefense { get; internal set; }
    internal float RecoveryPerSecond;
    internal float EffectiveEndurance;
    public void Sync(Player owner,Item[] gear) {
        var state=owner.GetModPlayer<CompanionPlayer>();
        bool independent=CompanionEquipment.Independent(state);
        ownerLifeRegen=independent?state.Equipment.Regen:CompanionRegeneration.Bonus(owner);
        // Native regeneration assumes at least the player's starting 20 mana.
        // Retain that floor for modded owners below the native starting value.
        var balance=CompanionBalanceConfig.Current;
        int health=Math.Max(1,Math.Clamp(independent?owner.statLifeMax+state.Equipment.HealthBonus:owner.statLifeMax2,100,100000)*balance.HealthRatio/100),mana=Math.Clamp(independent?owner.statManaMax+state.Equipment.ManaBonus:owner.statManaMax2,20,100000);
        // Preserve injury/resource fractions: swapping buffs or armor never refills us.
        if(health!=MaxHealth){Health=Downed?0:Math.Max(1,(int)((long)Health*health/Math.Max(1,MaxHealth)));MaxHealth=health;}
        if(mana!=MaxMana){Mana=MaxMana>0?(int)((long)Mana*mana/MaxMana):0;MaxMana=mana;}
        Health=Math.Clamp(Health,0,MaxHealth);Mana=Math.Clamp(Mana,0,MaxMana);
        EffectiveDefense=independent?state.Equipment.Defense:Math.Clamp((int)owner.statDefense,0,10000)*balance.DefenseRatio/100;
        EffectiveEndurance=independent?state.Equipment.Endurance:Math.Clamp(owner.endurance,0,1)*balance.DamageReductionInheritanceScale;
        independentRegen=independent;
    }
    public bool Downed => Recovery>0;
    // Weapons use their native admission policy; armor is validated by CompanionEquipment.
    public static bool Accepts(Item item,int slot) => item.IsAir || (slot==CompanionWeapons.SummonSlot?CompanionWeapons.SummonWeapon(item)&&!CompanionWeaponPolicy.Sentry(item):slot==CompanionWeapons.SentrySlot?CompanionWeapons.SummonWeapon(item)&&CompanionWeaponPolicy.Sentry(item):slot==0&&CompanionWeapons.MainWeapon(item));
    internal static int AfterDefense(int damage,int defense,float penetration=0)=>Math.Max(1,
        (int)Math.Floor(damage-Math.Max(0,defense-penetration)*(Main.masterMode?1f:Main.expertMode?.75f:.5f)));
    public bool Hurt(int damage,int defense,bool boss=false) => HurtFinal(AfterDefense(damage,defense),boss,damage>0);
    internal bool HurtFinal(int damage,bool boss,bool valid=true,int immunityTicks=60) {
        if(!valid||damage<=0 || Downed || Immunity>0)return false;
        Health=Math.Max(0,Health-damage);Immunity=immunityTicks;QuietTicks=0;LifeCounter=0;ownerRegenRemainder=0;
        if(Health==0){Recovery=RecoveryTotal=RespawnTicks(Main.expertMode,boss);peacefulRecoveryTicks=0;}
        return true;
    }
    // Health keeps its existing baseline; mana uses the installed tML runtime.
    // The selected attribute mode supplies a positive regen bonus; recovery
    // timers remain independent from the owner in either mode.
    public void Tick(float velocityX=0,float velocityY=0,bool magicUse=false,bool resting=false,bool expert=false,Player manaActor=null,bool foodRecovery=false,Player recoveryOwner=null) {
        if(FoodTime>0)FoodTime--;
        if(FeedCooldown>0)FeedCooldown--;
        LifeSteal=Math.Min(expert?70:80,LifeSteal+(expert?.5f:.6f));
        if(PotionDelay>0)PotionDelay--;
        if(ManaSickness>0)ManaSickness--;
        if(Immunity>0)Immunity--;
        // Match the vanilla player's non-PvP respawn protection (180 ticks).
        RecoveryPerSecond=0;
        if(Recovery>0){
            if(recoveryOwner!=null&&!CompanionNetwork.Client&&CompanionCrossMod.PeacefulRespawnLimit!=null){
                peacefulRecoveryTicks=CompanionRespawn.Safe(recoveryOwner)?peacefulRecoveryTicks+1:0;
                // A full safe second prevents one-frame target gaps from shortening recovery.
                if(peacefulRecoveryTicks>=60){
                    int limit=CompanionCrossMod.PeacefulRespawnTicks(RespawnTicks(expert));
                    if(limit<RespawnTicks(expert))Recovery=Math.Min(Recovery,Math.Max(1,limit-peacefulRecoveryTicks));
                }
            }else peacefulRecoveryTicks=0;
            if(--Recovery==0){Health=MaxHealth;Mana=MaxMana;Immunity=180;QuietTicks=LifeCounter=ManaCounter=ManaDelay=0;}return;}
        peacefulRecoveryTicks=0;
        QuietTicks=Math.Min(QuietTicks+1,3600);
        int steps=Math.Min(QuietTicks/300,6)+(QuietTicks>=2400?1:0)+(QuietTicks>=3000?1:0)+(QuietTicks>=3600?1:0);
        float lifeRate=steps*(velocityX!=0?0.5f:1.25f)*(MaxHealth/400f*0.85f+0.15f);
        if(resting){QuietTicks=Math.Min(QuietTicks+3,3600);lifeRate*=1.3f;}
        if(expert)lifeRate*=0.5f; // Companion has no Well Fed buff of its own.
        if(independentRegen&&manaActor!=null){RecoveryPerSecond=manaActor.lifeRegen/2f*(FoodTime>0&&foodRecovery&&manaActor.lifeRegen>0?1.25f:1);LifeCounter=0;foodRegenRemainder=ownerRegenRemainder=0;}
        else if(manaActor!=null&&(manaActor.lifeRegen<0||manaActor.bleed)){
            RecoveryPerSecond=Math.Min(0,manaActor.lifeRegen)/2f;QuietTicks=LifeCounter=0;foodRegenRemainder=ownerRegenRemainder=0;
        }
        else if(Health<MaxHealth){
            // Vanilla applies these inside UpdateLifeRegen, after the owner's
            // bonus sample. Independent equipment already uses that method.
            bool campfire=manaActor?.HasBuff(BuffID.Campfire)==true;
            int gain=(int)Math.Round(campfire?lifeRate*1.1f:lifeRate);
            if(campfire)gain++;
            if(manaActor?.HasBuff(BuffID.HeartLamp)==true)gain+=2;
            // Apply the server's share after our own recovery delay. Carry
            // fractional units so small bonuses survive percentage scaling.
            int share=independentRegen?100:CompanionBalanceConfig.Current.RegenInheritanceRatio;
            if(QuietTicks>=300&&share>0){ownerRegenRemainder+=ownerLifeRegen*share;gain+=ownerRegenRemainder/100;ownerRegenRemainder%=100;}
            else ownerRegenRemainder=0;
            if(FoodTime>0&&foodRecovery){foodRegenRemainder+=gain;gain+=foodRegenRemainder/4;foodRegenRemainder%=4;}
            else foodRegenRemainder=0;
            RecoveryPerSecond=gain/2f;
            LifeCounter+=gain;Health=Math.Min(MaxHealth,Health+LifeCounter/120);LifeCounter%=120;
        }else {LifeCounter=0;foodRegenRemainder=ownerRegenRemainder=0;}
        if(MaxMana<=0){Mana=ManaCounter=ManaDelay=0;return;}
        if(manaActor==null)return;
        // Reuse the installed game's regeneration on the existing companion
        // actor. The delay setup lives in Player.Update rather than this method.
        manaActor.statMana=Mana;manaActor.statManaMax=manaActor.statManaMax2=MaxMana;
        manaActor.velocity=new Microsoft.Xna.Framework.Vector2(velocityX,velocityY);
        manaActor.maxRegenDelay=(1f-Mana/(float)MaxMana)*168f+31.5f;
        manaActor.manaRegenDelay=ManaDelay;manaActor.manaRegenCount=ManaCounter;
        if(magicUse)manaActor.manaRegenDelay=(int)manaActor.maxRegenDelay;
        // Resource-only update: do not emit a human player's full-mana effect.
        int owner=manaActor.whoAmI;
        try{manaActor.whoAmI=-1;manaActor.UpdateManaRegen();}
        finally{manaActor.whoAmI=owner;}
        Mana=Math.Clamp(manaActor.statMana,0,MaxMana);
        ManaDelay=Math.Max(0,(int)Math.Ceiling(manaActor.manaRegenDelay));
        ManaCounter=Math.Max(0,manaActor.manaRegenCount);
    }
}
