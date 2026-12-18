using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    internal sealed class Dev_ModifierTracker :
        Dev_LedgerTracker<Dev_ModifierKey, float, Dev_ModifierContribution>
    {
        internal Dictionary<Dev_ModifierKey, Dev_ModifierDefinition> Definitions { get; set; }
        internal Dictionary<Dev_ModifierKey, float> Baseline { get; set; }
    }
}
