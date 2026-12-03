using System;

namespace PalicoCompanion.Systems.Dialogue;

internal enum WikiSite { Terraria,Calamity,Thorium,Fargo }
internal static class WikiSites {
    internal static WikiSite? ForMod(string mod)=>mod switch {
        null or "Terraria"=>WikiSite.Terraria,"CalamityMod"=>WikiSite.Calamity,"ThoriumMod"=>WikiSite.Thorium,
        "Fargowiltas" or "FargowiltasSouls"=>WikiSite.Fargo,_=>null
    };
    internal static string Host(WikiSite site)=>site switch {
        WikiSite.Terraria=>"terraria.wiki.gg",WikiSite.Calamity=>"calamitymod.wiki.gg",
        WikiSite.Thorium=>"thoriummod.wiki.gg",WikiSite.Fargo=>"fargosmods.wiki.gg",_=>throw new ArgumentOutOfRangeException(nameof(site))
    };
    internal static string Credit(WikiSite site)=>site switch {
        WikiSite.Terraria=>"Terraria Wiki contributors: CC BY-NC-SA 4.0",
        WikiSite.Calamity=>"Calamity Mod Wiki contributors / Class Setups team: CC BY-NC-SA 3.0",
        WikiSite.Thorium=>"Thorium Mod Wiki contributors: CC BY-NC-SA 3.0",_=>"Fargo's Mods Wiki contributors: CC BY-NC-SA 3.0"
    };
}
