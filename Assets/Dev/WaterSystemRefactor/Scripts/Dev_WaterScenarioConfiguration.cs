using FloodGame.Dev.GameState;

/// <summary>Selected scenario data for a Game State run that includes Water.</summary>
public sealed class Dev_WaterScenarioConfiguration : Dev_ScenarioConfiguration
{
    public Dev_WaterScenarioConfiguration(string scenarioId, MapDef map, ScenarioDef waterScenario,
        Dev_PreparationSchedule preparationSchedule, Dev_CrisisSchedule crisisSchedule)
        : base(scenarioId, preparationSchedule, crisisSchedule)
    {
        Map = map;
        WaterScenario = waterScenario;
    }

    public MapDef Map { get; }
    public ScenarioDef WaterScenario { get; }

    public override bool TryValidate(out string error)
    {
        if (!base.TryValidate(out error))
            return false;

        if (Map == null || WaterScenario == null)
        {
            error = "The selected scenario requires a Water map and scenario definition.";
            return false;
        }

        return true;
    }
}
