using System;
using System.Linq;

namespace PalicoCompanion.Systems.Dialogue;

// Guide headings belong to the site adapter, not to a natural-language matcher.
internal static class WikiStages {
    internal static string[] For(WikiSite site)=>site switch {
        WikiSite.Terraria=>new[]{"Pre-Bosses","Pre-Skeletron","Pre-Wall of Flesh","Pre-mechanical bosses","Pre-Plantera","Pre-Golem","Pre-Lunatic Cultist","Pre-Moon Lord","Endgame"},
        WikiSite.Calamity=>new[]{"Pre-Boss","Pre-Eater of Worlds/Brain of Cthulhu","Pre-The Hive Mind/The Perforators","Pre-Skeletron","Pre-Wall of Flesh","Pre-Mechanical Bosses","Post-Mechanical Boss 1","Post-Mechanical Boss 2","Pre-Plantera","Pre-Golem","Post-Golem","Pre-Lunar Events","Pre-Moon Lord","Pre-Providence","Pre-Polterghast","Pre-Devourer of Gods","Pre-Yharon","Pre-Exo Mechs/Supreme Witch, Calamitas","Endgame"},
        WikiSite.Thorium=>new[]{"Pre-Boss","Pre-Eater of Worlds / Brain of Cthulhu","Pre-Skeletron","Pre-Wall of Flesh","Pre-Mechanical Bosses","Post-Mechanical Bosses","Pre-Lunar Invasion","Pre-Primordials"},
        _=>new[]{"Pre-Hardmode","Hardmode"}
    };
    internal static string Resolve(WikiSite site,string value)=>For(site).FirstOrDefault(s=>string.Equals(s,value,StringComparison.OrdinalIgnoreCase));
}
