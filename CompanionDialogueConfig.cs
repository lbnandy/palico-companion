using System.ComponentModel;
using Terraria.ModLoader.Config;
namespace PalicoCompanion;

public enum CompanionThinkingMode {
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Default")] Default,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Off")] Off,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Minimal")] Minimal,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Low")] Low,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Medium")] Medium,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.High")] High,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.XHigh")] XHigh,
    [LabelKey("$Mods.PalicoCompanion.ThinkingChoices.Max")] Max
}
public sealed class CompanionDialogueConfig : ModConfig {
    public override ConfigScope Mode=>ConfigScope.ClientSide;
    [DefaultValue(false)] public bool Enabled;
    [DefaultValue("http://127.0.0.1:1234/v1/chat/completions")]
    [CustomModConfigItem(typeof(Systems.CompanionDialogueConnectionElement))]
    public string Endpoint="http://127.0.0.1:1234/v1/chat/completions";
    [Newtonsoft.Json.JsonIgnore] public string Model {get=>model;set=>model=value;}
    [Newtonsoft.Json.JsonIgnore] public string ProtectedCredential {get=>credential;set=>credential=value;}
    [Newtonsoft.Json.JsonProperty("Model"),DefaultValue("")] string model="";
    [Newtonsoft.Json.JsonProperty("ProtectedCredential"),DefaultValue("")] string credential="";
    [DefaultValue(CompanionThinkingMode.Default),Dropdown] public CompanionThinkingMode Thinking;
    [DefaultValue(true)] public bool SinglePlayerChat=true;
    [DefaultValue(true)] public bool ChatActions=true;
    [DefaultValue(true)] public bool RememberConversations=true;
    [Newtonsoft.Json.JsonIgnore,ShowDespiteJsonIgnore,CustomModConfigItem(typeof(Systems.CompanionDialogueClearElement))]
    public bool ClearConversations {get;set;}
    [DefaultValue(true)] public bool WikiLookup=true;
    [DefaultValue(false),CustomModConfigItem(typeof(Systems.CompanionWebSearchElement))] public bool WebSearch;
    internal string LegacyPlayerAddress;
    [Newtonsoft.Json.JsonProperty("PlayerAddress")]
    string OldPlayerAddress {set=>LegacyPlayerAddress=value;}
    [DefaultValue(false)] public bool SituationalLines;
    static string environmentOrigin;
    public override void OnLoaded()=>environmentOrigin=Systems.Dialogue.DialogueCredentials.Origin(Endpoint);
    internal string Key=>Systems.Dialogue.DialogueCredentials.Read(Endpoint,ProtectedCredential)??
        (Systems.Dialogue.DialogueCredentials.Origin(Endpoint)==environmentOrigin?System.Environment.GetEnvironmentVariable("PALICO_LLM_API_KEY"):null);
    public override void OnChanged()=>Systems.CompanionLlmDialogue.Reset();
}
