/// <summary>Compatibility component for scenes and callers using the old overlay name.</summary>
public class HighRiskManager : BaselineRiskOverlayManager
{
    protected override bool UsesLegacyStartupSettings => true;
}
