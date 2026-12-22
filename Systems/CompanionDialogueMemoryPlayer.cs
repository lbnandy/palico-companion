using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Saved with this character, partitioned by the server-provided world UUID.
// No SyncPlayer/CopyClientState/packets: private dialogue never enters gameplay
// networking. Existing CompanionMemories remains the source of shared victories.
public sealed class CompanionDialogueMemoryPlayer : ModPlayer {
    readonly Dictionary<Guid,DialogueMemory> worlds=new();
    CompanionDialogueMemoryPlayer partner;
    internal CompanionDialogueMemoryPlayer For(CompanionPlayer state) =>
        state.Slot==0 ? this : partner??=new CompanionDialogueMemoryPlayer();
    DialogueMemory transient=new();Guid transientWorld;
    internal DialogueMemory ForWorld(Guid world,bool persistent){
        if(!persistent||world==Guid.Empty){
            if(transientWorld!=world){transient=new();transientWorld=world;}return transient;
        }
        if(!worlds.TryGetValue(world,out var memory)){
            // Bounded save size; oldest inserted world is retired only when a
            // character has accumulated dialogue in more than 32 worlds.
            if(worlds.Count>=32)worlds.Remove(worlds.Keys.First());
            worlds[world]=memory=new();
        }
        return memory;
    }
    internal DialogueMemory Current=>ForWorld(Main.ActiveWorldFileData.UniqueId,ModContent.GetInstance<CompanionDialogueConfig>().RememberConversations);
    internal void Forget(Guid world){if(worlds.TryGetValue(world,out var memory))memory.Clear();if(transientWorld==world)transient.Clear();}
    public override void SaveData(TagCompound tag){
        if(partner!=null){
            var second=new TagCompound();
            partner.SaveData(second);
            if(second.Count!=0)tag["partner"]=second;
        }
        if(worlds.Count==0)return;
        tag["worlds"]=worlds.Select(pair=>new TagCompound{{"id",pair.Key.ToString("D")},{"data",DialogueClient.Data(pair.Value.Export())}}).ToList();
    }
    public override void LoadData(TagCompound tag){
        partner=null;
        if(tag.ContainsKey("partner")){
            partner=new CompanionDialogueMemoryPlayer();
            partner.LoadWorlds(tag.GetCompound("partner"));
        }
        LoadWorlds(tag);
    }
    void LoadWorlds(TagCompound tag){
        worlds.Clear();transient=new();transientWorld=Guid.Empty;
        if(!tag.ContainsKey("worlds"))return;
        foreach(var row in tag.GetList<TagCompound>("worlds").Take(32)){
            if(!Guid.TryParse(row.GetString("id"),out var id)||id==Guid.Empty)continue;
            string json=row.GetString("data");if(json.Length>160000)continue;
            try{var memory=new DialogueMemory();memory.Import(JsonSerializer.Deserialize<DialogueMemoryData>(json));worlds[id]=memory;}
            catch(JsonException){/* Keep the character usable if only this optional record is damaged. */}
        }
    }
}
