using System;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace PalicoCompanion.Systems;

// One client preference, used by authored speech, appearance and optional AI.
public sealed class CompanionAddress : ModSystem {
    internal const string Marker="<palico-address>";
    static readonly Action<ModConfig> save=typeof(ConfigManager).GetMethod("Save",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).CreateDelegate<Action<ModConfig>>();
    internal static string Value=>ModContent.GetInstance<CompanionConfig>().PlayerAddress;
    internal static string Default=>Language.GetTextValue("Mods.PalicoCompanion.UI.DefaultAddress");
    internal static string Current=>Value.Length>0?Value:Default;
    internal static string Normalize(string value)=>Dialogue.DialogueClient.PlainText(value,32);
    internal static string Resolve(string text)=>text.Replace(Marker,Current,StringComparison.Ordinal);
    internal static string Text(string key,params object[] args)=>Resolve(Language.GetTextValue(key,args));
    internal static bool Save(string value,bool resetDialogue=true){
        var config=ModContent.GetInstance<CompanionConfig>();
        string previous=config.PlayerAddress;bool had=config.HasPlayerAddress;
        value=Normalize(value);
        if(had&&previous==value)return true;
        config.PlayerAddress=value;
        try{save(config);if(resetDialogue)CompanionLlmDialogue.Reset();return true;}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){config.PlayerAddress=previous;config.HasPlayerAddress=had;return false;}
    }
    public override void PostSetupContent(){
        if(Main.dedServ)return;
        var config=ModContent.GetInstance<CompanionConfig>();
        var old=ModContent.GetInstance<CompanionDialogueConfig>().LegacyPlayerAddress;
        // Presence, including an explicitly empty value, wins over old AI data.
        if(!config.HasPlayerAddress&&old!=null&&!Save(old))
            Mod.Logger.Warn("Could not migrate the local player address setting.");
    }
}
