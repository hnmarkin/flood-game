using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class ZoneGeometryTests
{
    [Test]
    public void ZoneController_ColdCommittedReadsDoNotInitializeOrInventData()
    {
        GameObject host = new GameObject("Cold Zone Controller Fixture");
        try
        {
            ZoneController zones = host.AddComponent<ZoneController>();

            Assert.That(zones.IsInitialized, Is.False);
            Assert.That(zones.TryGetCommittedBaselineRisk("1001", out _), Is.False);
            Assert.That(zones.TryGetCommittedBaselineRiskResults(out var results), Is.False);
            Assert.That(results, Is.Null);
            Assert.That(zones.TryGetCommittedPopulation("1001", out int population), Is.False);
            Assert.That(population, Is.Zero);
            Assert.That(zones.TryGetZoneTiles("1001", out _), Is.False);
            Assert.That(zones.TryGetZoneTilesAtWorld(Vector3.zero, out _, out _), Is.False);
            Assert.That(zones.TryGetGeoidAtNormalizedTile(Vector2Int.zero, out _), Is.False);
            Assert.That(zones.ContainsTile("1001", Vector2Int.zero), Is.False);
            Assert.That(zones.TryGetBoundaryEdges("1001", out _), Is.False);
            Assert.That(zones.IsInitialized, Is.False);
            Assert.That(zones.GetAllZoneTiles(), Is.Null);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void ZoneController_ColdCoordinatesDoNotCompressTilemapBounds()
    {
        GameObject gridObject = new GameObject("Grid", typeof(Grid));
        GameObject terrainObject = new GameObject("Terrain", typeof(Tilemap));
        GameObject host = new GameObject("Zones");
        TileMapData map = ScriptableObject.CreateInstance<TileMapData>();
        try
        {
            terrainObject.transform.SetParent(gridObject.transform);
            Tilemap terrain = terrainObject.GetComponent<Tilemap>();
            terrain.origin = new Vector3Int(-8, 4, 0);
            terrain.size = new Vector3Int(20, 15, 1);
            BoundsInt before = terrain.cellBounds;
            ZoneController zones = host.AddComponent<ZoneController>();
            zones.Configure(map, terrain, null, false);
            Assert.That(zones.TileOrigin, Is.EqualTo(Vector2Int.zero));
            Assert.That(zones.CellToNormalizedTile(new Vector3Int(3, 2, 0)), Is.EqualTo(new Vector2Int(3, 2)));
            Assert.That(zones.TryGetZoneTilesAtWorld(Vector3.zero, out _, out _), Is.False);
            Assert.That(terrain.cellBounds, Is.EqualTo(before));
            Assert.That(zones.IsInitialized, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(gridObject);
            Object.DestroyImmediate(map);
        }
    }

    [Test]
    public void ZoneController_OffsetRectangularMapUsesCommittedBoundsForWorldAndEdges()
    {
        GameObject gridObject = new GameObject("Grid", typeof(Grid));
        GameObject terrainObject = new GameObject("Terrain", typeof(Tilemap));
        GameObject host = new GameObject("Zones");
        GameObject loaderObject = new GameObject("Loader");
        TileMapData map = ScriptableObject.CreateInstance<TileMapData>();
        try
        {
            terrainObject.transform.SetParent(gridObject.transform);
            Tilemap terrain = terrainObject.GetComponent<Tilemap>();
            JsonMapLoader loader = loaderObject.AddComponent<JsonMapLoader>();
            loader.payload = new JsonMapLoader.TilemapDoc();
            loader.geoidGrid = new string[1, 1];
            loader.geoidGrid[0, 0] = "zone";
            Vector3Int cell = new Vector3Int(12, -4, 0);
            loader.cellToRC = new Dictionary<Vector3Int, Vector2Int> { [cell] = Vector2Int.zero };
            ZoneController zones = host.AddComponent<ZoneController>();
            zones.Configure(map, terrain, loader, false, new RectInt(10, -5, 3, 2));
            Assert.That(zones.RebuildZoneIndex(), Is.True);
            Assert.That(zones.TryGetZoneTilesAtWorld(terrain.GetCellCenterWorld(cell), out string geoid, out var tiles), Is.True);
            Assert.That(geoid, Is.EqualTo("zone"));
            Assert.That(tiles, Does.Contain(new Vector2Int(2, 1)));
            Assert.That(zones.TryGetBoundaryEdges("zone", out var edges), Is.True);
            Assert.That(edges, Has.Count.EqualTo(4));
            int exterior = 0;
            foreach (ZoneBoundaryEdge edge in edges)
                if (edge.TouchesMapExterior) exterior++;
            Assert.That(exterior, Is.EqualTo(2));
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(loaderObject);
            Object.DestroyImmediate(gridObject);
            Object.DestroyImmediate(map);
        }
    }

    [Test]
    public void BoundaryTiles_UseFourNeighborAdjacency()
    {
        HashSet<Vector2Int> zoneTiles = new HashSet<Vector2Int>
        {
            new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
            new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
            new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2),
        };

        List<Vector2Int> boundaryTiles = ZoneGeometry.CalculateBoundaryTiles(zoneTiles);

        Assert.That(boundaryTiles, Has.Count.EqualTo(8));
        Assert.That(boundaryTiles.Contains(new Vector2Int(1, 1)), Is.False);
    }

    [Test]
    public void BoundaryEdges_DeduplicateAndUseDeterministicOrder()
    {
        HashSet<Vector2Int> zoneTiles = new HashSet<Vector2Int>
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
        };

        List<ZoneBoundaryEdge> edges =
            ZoneGeometry.CalculateBoundaryEdges(zoneTiles, new Vector2Int(2, 1));

        Assert.That(edges, Has.Count.EqualTo(6));
        Assert.That(edges[0].Orientation, Is.EqualTo(ZoneBoundaryEdgeOrientation.X));
        Assert.That(edges[0].GridLine, Is.EqualTo(new Vector2Int(0, 0)));
        Assert.That(edges[1].Orientation, Is.EqualTo(ZoneBoundaryEdgeOrientation.X));
        Assert.That(edges[1].GridLine, Is.EqualTo(new Vector2Int(2, 0)));
        Assert.That(edges[2].Orientation, Is.EqualTo(ZoneBoundaryEdgeOrientation.Y));
        Assert.That(edges[2].GridLine, Is.EqualTo(new Vector2Int(0, 0)));
        Assert.That(edges[5].GridLine, Is.EqualTo(new Vector2Int(1, 1)));
    }

    [Test]
    public void BoundaryEdges_MarkMapExteriorSeparatelyFromInternalMapEdges()
    {
        HashSet<Vector2Int> zoneTiles = new HashSet<Vector2Int>
        {
            new Vector2Int(1, 1),
        };

        List<ZoneBoundaryEdge> edges =
            ZoneGeometry.CalculateBoundaryEdges(zoneTiles, new Vector2Int(3, 3));

        Assert.That(edges, Has.Count.EqualTo(4));

        foreach (ZoneBoundaryEdge edge in edges)
            Assert.That(edge.TouchesMapExterior, Is.False);
    }

    [Test]
    public void BoundaryEdge_LegacyCoordinate_IsDerivedFromNormalizedGridLine()
    {
        ZoneBoundaryEdge edge = new ZoneBoundaryEdge(
            ZoneBoundaryEdgeOrientation.X,
            new Vector2Int(2, 3),
            new Vector2Int(2, 3),
            new Vector2Int(1, 3),
            false);

        Assert.That(edge.ToLegacyBarrierCoordinate(), Is.EqualTo(new Vector2Int(3, 4)));
    }
}
