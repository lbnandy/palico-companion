using PalicoCompanion.Systems.Dialogue;

namespace PalicoCompanion.Systems;

// Both UI and conversation edit the same native client config. No parallel
// naming store, regex command language or extra classification request.
internal static class CompanionDialoguePreferences {
    internal static bool Apply(DialogueAddressChange change)=>CompanionAddress.Save(change.Value,false);
}
