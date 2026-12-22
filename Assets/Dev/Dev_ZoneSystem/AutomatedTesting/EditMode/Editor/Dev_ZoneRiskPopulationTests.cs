using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

public sealed class Dev_ZoneRiskPopulationTests
{
    private GameObject host;
    private TileMapData mapData;
    private Tilemap terrain;
    private TileBase tile;
    private JsonMapLoader loader;
    private ZoneController zones;
    private ZoneBaselineRiskController risk;

    [TearDown]
    public void TearDown()
    {
        if (host != null)
            Object.DestroyImmediate(host);
        if (mapData != null)
            Object.DestroyImmediate(mapData);
        if (tile != null)
            Object.DestroyImmediate(tile);
    }

    [Test]
    public void CommittedPopulationSupportsZeroOrdinaryAndAllAggregationModes()
    {
        CreateFixture(
            new[] { "1001", "1001", "1001", "1001" },
            new[] { 0, 5, 9, 0 });

        Assert.That(zones.TryGetCommittedPopulation("1001", out _), Is.False);
        AssertPopulation(PopulationAggregationMode.SumPerTile, 14);
        SetField(risk, "populationAggregationMode", PopulationAggregationMode.MaxPerZone);
        Assert.That(zones.TryGetCommittedPopulation("1001", out int previous), Is.True);
        Assert.That(previous, Is.EqualTo(14), "Changing settings must not alter the committed snapshot.");
        AssertPopulation(PopulationAggregationMode.MaxPerZone, 9);
        AssertPopulation(PopulationAggregationMode.FirstNonZero, 5);
    }

    [Test]
    public void RiskCalculationSaturatesOverflowAndPublishesFiniteResultsBeforeCompletion()
    {
        CreateFixture(
            new[] { "1001", "1001", "1002", "1002" },
            new[] { int.MaxValue, 1, int.MaxValue, 1 });
        SetField(risk, "populationAggregationMode", PopulationAggregationMode.SumPerTile);
        SetField(risk, "distanceWeight", float.PositiveInfinity);
        SetField(risk, "elevationWeight", float.NaN);
        SetField(risk, "populationWeight", -1f);
        SetField(risk, "maxRiskDistanceCells", float.NaN);
        SetField(risk, "mediumRiskThreshold", float.NaN);
        SetField(risk, "highRiskThreshold", float.PositiveInfinity);
        SetField(risk, "criticalRiskThreshold", float.NegativeInfinity);

        bool callbackSawCommittedResults = false;
        void OnRiskCalculated()
        {
            callbackSawCommittedResults = zones.TryGetCommittedBaselineRiskResults(out var results) &&
                results.Count == 2 &&
                zones.TryGetCommittedBaselineRisk("1001", out ZoneBaselineRiskData zoneOne) &&
                zoneOne.rawPopulation == int.MaxValue &&
                zones.TryGetCommittedPopulation("1001", out int committedPopulation) &&
                committedPopulation == int.MaxValue;
        }

        zones.BaselineRiskCommitted += OnRiskCalculated;
        try
        {
            for (int calculation = 0; calculation < 2; calculation++)
            {
                LogAssert.Expect(LogType.Warning,
                    "[ZoneBaselineRiskController] Population for zone 1001 exceeded Int32.MaxValue and was saturated.");
                LogAssert.Expect(LogType.Warning,
                    "[ZoneBaselineRiskController] Population for zone 1002 exceeded Int32.MaxValue and was saturated.");

                Assert.That(calculation == 0 ? zones.InitializeScenarioZones() : risk.RecalculateBaselineRiskNow(), Is.True);
                Assert.That(callbackSawCommittedResults, Is.True,
                    "The completion callback must see the committed lookup and ranking from this calculation.");
                Assert.That(zones.TryGetCommittedBaselineRiskResults(out var results), Is.True);
                Assert.That(results, Has.Count.EqualTo(2));

                for (int i = 0; i < results.Count; i++)
                {
                    Assert.That(results[i].rawPopulation, Is.EqualTo(int.MaxValue));
                    Assert.That(float.IsNaN(results[i].baselineRiskScore), Is.False);
                    Assert.That(float.IsInfinity(results[i].baselineRiskScore), Is.False);
                    Assert.That(float.IsNaN(results[i].adjustedBaselineRiskScore), Is.False);
                    Assert.That(float.IsInfinity(results[i].adjustedBaselineRiskScore), Is.False);
                }
            }
        }
        finally
        {
            zones.BaselineRiskCommitted -= OnRiskCalculated;
        }
    }

    [Test]
    public void ExactMaximumPopulationIsCommittedWithoutOverflow()
    {
        CreateFixture(new[] { "1001", "1001", "1001", "1001" },
            new[] { int.MaxValue, 0, 0, 0 });
        SetField(risk, "populationAggregationMode", PopulationAggregationMode.SumPerTile);
        Assert.That(risk.RecalculateBaselineRiskNow(), Is.True);
        Assert.That(zones.TryGetCommittedPopulation("1001", out int population), Is.True);
        Assert.That(population, Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void ShelterMitigationChangesAdjustedRiskWithoutChangingBaselineOrPopulation()
    {
        CreateFixture(new[] { "1001", "1001", "1001", "1001" }, new[] { 100, 100, 100, 100 });
        Assert.That(risk.RecalculateBaselineRiskNow(), Is.True);
        Assert.That(zones.TryGetCommittedBaselineRisk("1001", out ZoneBaselineRiskData before), Is.True);

        ShelterController shelter = host.AddComponent<ShelterController>();
        FieldInfo stateField = typeof(ShelterController).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic);
        ShelterState state = (ShelterState)stateField.GetValue(shelter);
        state.CacheZonePopulations(new[] { "1001" }, new Dictionary<string, int> { ["1001"] = 100 });
        state.TryAddShelter(new PlacedShelterData
        {
            isActive = true,
            associatedZoneGeoids = new List<string> { "1001" },
            shelterMitigationScore = 0.5f,
        });
        state.RebuildZoneMetrics();
        SetField(risk, "shelterController", shelter);
        risk.RefreshShelterAdjustedRisk();

        Assert.That(zones.TryGetCommittedBaselineRisk("1001", out ZoneBaselineRiskData after), Is.True);
        Assert.That(after.rawPopulation, Is.EqualTo(before.rawPopulation));
        Assert.That(after.baselineRiskScore, Is.EqualTo(before.baselineRiskScore));
        Assert.That(after.adjustedBaselineRiskScore, Is.LessThan(before.adjustedBaselineRiskScore));
        Assert.That(after.estimatedPeopleProtected, Is.EqualTo(50));
        Assert.That(zones.TryGetCommittedPopulation("1001", out int population), Is.True);
        Assert.That(population, Is.EqualTo(before.rawPopulation));
    }

    private void AssertPopulation(PopulationAggregationMode mode, int expected)
    {
        SetField(risk, "populationAggregationMode", mode);
        Assert.That(risk.RecalculateBaselineRiskNow(), Is.True);
        Assert.That(zones.TryGetCommittedPopulation("1001", out int population), Is.True);
        Assert.That(population, Is.EqualTo(expected));
    }

    private void CreateFixture(string[] geoids, int[] populations)
    {
        host = new GameObject("Zone Risk Population Fixture");
        Grid grid = host.AddComponent<Grid>();

        GameObject terrainObject = new GameObject("Terrain", typeof(Tilemap), typeof(TilemapRenderer));
        terrainObject.transform.SetParent(grid.transform, false);
        terrain = terrainObject.GetComponent<Tilemap>();
        tile = ScriptableObject.CreateInstance<Tile>();

        mapData = ScriptableObject.CreateInstance<TileMapData>();
        mapData.N = 2;
        GameObject loaderObject = new GameObject("Inactive Census Loader");
        loaderObject.transform.SetParent(host.transform, false);
        loaderObject.SetActive(false);
        loader = loaderObject.AddComponent<JsonMapLoader>();
        loader.payload = new JsonMapLoader.TilemapDoc
        {
            rows = 2,
            cols = 2,
            tiles = new JsonMapLoader.TileCell[4],
        };
        loader.popGrid = new int[2, 2];
        loader.geoidGrid = new string[2, 2];
        loader.catGrid = new string[2, 2];
        loader.cellToRC = new Dictionary<Vector3Int, Vector2Int>();

        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 2; x++)
            {
                int index = y * 2 + x;
                var cell = new Vector3Int(x, y, 0);
                var normalized = new Vector2Int(x, y);
                string category = index == 0 ? "water" : "land";

                loader.payload.tiles[index] = new JsonMapLoader.TileCell
                {
                    r = y,
                    c = x,
                    GEOID = geoids[index],
                    category = category,
                    pop_total = populations[index],
                    elev_level_1_10 = 2,
                };
                loader.popGrid[y, x] = populations[index];
                loader.geoidGrid[y, x] = geoids[index];
                loader.catGrid[y, x] = category;
                loader.cellToRC[cell] = new Vector2Int(y, x);
                terrain.SetTile(cell, tile);
                mapData.Set(normalized, new TileInstance
                {
                    x = x,
                    y = y,
                    elevation = 2,
                    population = populations[index],
                    geoid = geoids[index],
                    category = category,
                });
            }
        }

        zones = host.AddComponent<ZoneController>();
        zones.Configure(mapData, terrain, loader, false);
        risk = host.AddComponent<ZoneBaselineRiskController>();
        risk.ConfigureScenarioSources(zones, loader, mapData, terrain);
        Assert.That(zones.RebuildZoneIndex(), Is.True);
    }

    private static void SetField<T>(object target, string name, T value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Expected private field '{name}' to exist.");
        field.SetValue(target, value);
    }
}
