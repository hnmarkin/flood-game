using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>Aligns authored census cells to a Dev scenario and publishes its legacy loader data.</summary>
internal static class Dev_ZoneCensusLoader
{
    internal static void Load(JsonMapLoader loader, MapDef map, TileMapData candidateMap)
    {
        if (loader == null || map == null || candidateMap == null)
            throw new InvalidOperationException("The Zone census loader, scenario map, and candidate tiles are required.");

        int width = map.Width;
        int height = map.Height;
        Dictionary<Vector2Int, JsonMapLoader.TileCell> sourceByAbsoluteCell =
            ReadCensusCellsByAbsoluteCell(loader);

        // Build a complete snapshot before replacing any live loader state.
        int[,] populations = new int[height, width];
        string[,] geoids = new string[height, width];
        string[,] categories = new string[height, width];
        var cellToRC = new Dictionary<Vector3Int, Vector2Int>();
        List<JsonMapLoader.TileCell> mappedTiles = new(width * height);

        for (int y = 0; y < height; y++)
        {
            int row = height - 1 - y;
            for (int x = 0; x < width; x++)
            {
                Vector2Int mapPosition = map.Origin + new Vector2Int(x, y);
                if (!map.TryGetCell(mapPosition, out MapCellDef cell))
                    continue;

                if (!sourceByAbsoluteCell.TryGetValue(mapPosition, out JsonMapLoader.TileCell sourceCell))
                    throw new InvalidOperationException(
                        $"The census loader has no source cell at absolute position {mapPosition}; the selected MapDef cannot be aligned safely.");

                string geoid = sourceCell.GEOID;
                string category = !string.IsNullOrWhiteSpace(sourceCell.category)
                    ? sourceCell.category
                    : cell.IsInitialWaterBody || cell.InitialWaterDepth > 0f
                        ? "water"
                        : cell.Terrain != null ? cell.Terrain.TerrainId : "land";
                int population = Mathf.Max(0, sourceCell.pop_total);
                geoids[row, x] = geoid;
                categories[row, x] = category;
                populations[row, x] = population;
                cellToRC[new Vector3Int(mapPosition.x, mapPosition.y, 0)] = new Vector2Int(row, x);

                mappedTiles.Add(new JsonMapLoader.TileCell
                {
                    r = row,
                    c = x,
                    GEOID = geoid,
                    category = category,
                    pop_total = population,
                    elev_level_1_10 = sourceCell.elev_level_1_10,
                });
            }
        }

        foreach (JsonMapLoader.TileCell tile in mappedTiles)
        {
            Vector2Int normalizedCell = new(tile.c, height - 1 - tile.r);
            TileInstance instance = candidateMap.Get(normalizedCell);
            if (instance == null)
                throw new InvalidOperationException($"Missing candidate tile at {map.Origin + normalizedCell}.");
        }

        foreach (JsonMapLoader.TileCell tile in mappedTiles)
        {
            Vector2Int normalizedCell = new(tile.c, height - 1 - tile.r);
            TileInstance instance = candidateMap.Get(normalizedCell);
            instance.geoid = tile.GEOID;
            instance.category = tile.category;
            instance.population = tile.pop_total;
            candidateMap.Set(normalizedCell, instance);
        }

        loader.payload = new JsonMapLoader.TilemapDoc { rows = height, cols = width, tiles = mappedTiles.ToArray() };
        loader.rows = height;
        loader.cols = width;
        loader.popGrid = populations;
        loader.geoidGrid = geoids;
        loader.catGrid = categories;
        loader.cellToRC = cellToRC;
    }

    private static Dictionary<Vector2Int, JsonMapLoader.TileCell> ReadCensusCellsByAbsoluteCell(
        JsonMapLoader loader)
    {
        JsonMapLoader.TilemapDoc source = loader.payload;
        if (source == null || source.tiles == null || source.tiles.Length == 0)
        {
            string json;
            if (loader.jsonOverride != null)
            {
                json = loader.jsonOverride.text;
            }
            else
            {
                string path = Path.Combine(Application.streamingAssetsPath, loader.fileName);
                if (!File.Exists(path))
                    throw new InvalidOperationException($"The census source JSON was not found at '{path}'.");

                json = File.ReadAllText(path);
            }

            source = JsonConvert.DeserializeObject<JsonMapLoader.TilemapDoc>(json);
        }

        if (source == null || source.rows <= 0 || source.cols <= 0 || source.tiles == null || source.tiles.Length == 0)
            throw new InvalidOperationException("The census source JSON did not contain valid rows, columns, and tile data.");

        Dictionary<Vector2Int, JsonMapLoader.TileCell> cells = new(source.tiles.Length);
        foreach (JsonMapLoader.TileCell tile in source.tiles)
        {
            if (tile == null || tile.r < 0 || tile.r >= source.rows || tile.c < 0 || tile.c >= source.cols)
                continue;

            Vector2Int absoluteCell = new(tile.c, source.rows - 1 - tile.r);
            cells[absoluteCell] = tile;
        }

        return cells;
    }
}
