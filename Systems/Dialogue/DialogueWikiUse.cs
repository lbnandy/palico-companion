using System.Threading;

namespace PalicoCompanion.Systems.Dialogue;

// One instance per conversation request. Old/cancelled workers cannot mark a
// later reply; provenance comes from retrieval, never from model-written text.
internal sealed class DialogueWikiUse {
    int stale;
    internal bool Stale=>Volatile.Read(ref stale)!=0;
    internal void Include(string status,bool hasEvidence){
        if(hasEvidence&&status=="stale-cache")Interlocked.Exchange(ref stale,1);
    }
    internal static object Reliability(string status,string cachedAt)=>new{
        source="Wiki",status,cachedAt,
        liveCheck=status=="stale-cache"?"failed; current accuracy unverified":status=="cached"?"recent saved response":"see retrieval status"
    };
}
