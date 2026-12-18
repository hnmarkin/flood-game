using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    internal sealed class Dev_ResourceTracker : Dev_LedgerTracker<Dev_ResourceKey, int, Dev_ResourceDelta>
    {
        internal Dictionary<Dev_ResourceKey, Dev_ResourceDefinition> Definitions { get; set; }
    }
}
