using FloodGame.Dev.GameState;
using UnityEngine;

[CreateAssetMenu(menuName = "Flood Game/Dev/Runtime Scenario")]
public sealed class Dev_RuntimeScenario : ScriptableObject
{
    [SerializeField] private string scenarioId;
    [SerializeField] private string displayName;
    [SerializeField] private Dev_RuntimeMap mapPrefab;
    [SerializeField] private MapDef map;
    [SerializeField] private ScenarioDef water;
    [SerializeField] private Dev_PreparationScheduleConfig preparation;
    [SerializeField] private Dev_CrisisScheduleConfig crisis;
    [SerializeField] private Dev_LedgerScenarioConfig ledger;

    public string DisplayName => displayName;
    public Dev_RuntimeMap MapPrefab => mapPrefab;
    public MapDef Map => map;
    public Dev_LedgerScenarioConfig Ledger => ledger;

    public Dev_WaterScenarioConfiguration CreateConfiguration() => new Dev_WaterScenarioConfiguration(
        scenarioId, map, water, preparation == null ? null : preparation.CreateSchedule(),
        crisis == null ? null : crisis.CreateSchedule());
}
