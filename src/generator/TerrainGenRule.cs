using System;
using System.Collections.Generic;
using System.Linq;

class TerrainGenRule
{
    static public (int, int) ArbitraryCenter(TileModel[,] tiles)
    {
        var (width, height) = Shape3D(tiles);

        var centerX = (width % 2 == 0) ? width / 2 - RND.Next(0, 2) : width / 2;
        var centerY = (height % 2 == 0) ? height / 2 - RND.Next(0, 2) : height / 2;

        return (centerX, centerY);
    }
    static public (int, int) AddCenter(TileModel parent, TileModel[,] tiles, TerrainRule[] rules)
    {
        var (centerX, centerY) = TerrainGenRule.ArbitraryCenter(tiles);
        tiles[centerX, centerY] = RandomTileFromRule(parent, rules);
        return (centerX, centerY);
    }

    static public void AddAtDistance(TileModel parent, TileModel[,] tiles, TerrainRule[] rules, (int, int) center, int radius, List<Terrain.TerrainType> mask)
    {
        var (width, height) = Shape3D(tiles);
        var (centerX, centerY) = center;
        List<(int, int)> possibleLocations = [];

        // Search the requested ring and then the nearest available outer ring.
        // A full map (or an orbit beyond its edge) has no such ring.
        double nearestRing = double.PositiveInfinity;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] != null && mask.Contains(tiles[x, y].terrain.terrainType)) { continue; }
                double dx = x - centerX;
                double dy = y - centerY;
                var ring = Math.Ceiling(Math.Sqrt(dx * dx + dy * dy));
                if (ring < radius || ring > nearestRing) { continue; }
                if (ring < nearestRing)
                {
                    nearestRing = ring;
                    possibleLocations.Clear();
                }
                possibleLocations.Add((x, y));
            }
        }

        if (possibleLocations.Count > 0)
        {
            var (newX, newY) = possibleLocations[RND.Next(0, possibleLocations.Count)];
            tiles[newX, newY] = RandomTileFromRule(parent, rules);
        }
    }

    static public void AddOneRandomly(TileModel parent, TileModel[,] tiles, TerrainRule[] rules, List<Terrain.TerrainType> mask)
    {
        var (width, height) = Shape3D(tiles);
        List<(int, int)> possibleLocations = [];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] == null || !mask.Contains(tiles[x, y].terrain.terrainType))
                {
                    possibleLocations.Add((x, y));
                }
            }
        }

        if (possibleLocations.Count == 0) { return; }
        var (newX, newY) = possibleLocations[RND.Next(0, possibleLocations.Count)];
        tiles[newX, newY] = RandomTileFromRule(parent, rules);
    }

    static public void Fill(TileModel parent, TileModel[,] tiles, TerrainRule[] rules)
    {
        var (width, height) = Shape3D(tiles);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                tiles[x, y] = RandomTileFromRule(parent, rules);
            }
        }
    }

    static public void AddCircle(TileModel parent, TileModel[,] tiles, TerrainRule[] rules, (int, int) center, int radius, bool filled, (int, int)? mask = null, bool preserveZoomable = false)
    {
        var (width, height) = Shape3D(tiles);
        var (centerX, centerY) = center;

        for (int x = Math.Max(centerX - radius - 1, 0); x < Math.Min(centerX + radius + 1, width); x++)
        {
            for (int y = Math.Max(centerY - radius - 1, 0); y < Math.Min(centerY + radius + 1, height); y++)
            {
                var distance = Math.Pow((float)x - centerX, 2) + Math.Pow((float)y - centerY, 2);
                if (distance <= Math.Pow(radius, 2) && (filled || (distance > Math.Pow(radius - 1, 2))))
                {
                    if (mask != (x, y) && (!preserveZoomable || tiles[x, y]?.zoomable != true))
                    {
                        tiles[x, y] = RandomTileFromRule(parent, rules);
                    }
                }
            }
        }
    }

    static public TileModel RandomTileFromRule(TileModel parent, TerrainRule[] rules)
    {
        double weightSum = 0;
        foreach (var rule in rules)
        {
            weightSum += rule.weight;
        }

        var rand = RND.NextDouble() * weightSum;
        foreach (var rule in rules)
        {
            rand -= rule.weight;
            if (rand < 0)
            {
                return new TileModel(new Terrain(rule.terrainType, rule.props), parent, parent.scale - 1, rule.zoomable);
            }
        }

        return null;
    }
    static public Structure RandomStructureFromRule(TileModel parent, StructureRule[] rules, double chanceNone)
    {
        double weightSum = 0;
        foreach (var rule in rules)
        {
            weightSum += rule.weight;
        }

        var rand = RND.NextDouble() * weightSum / (1.0 - chanceNone);
        foreach (var rule in rules)
        {
            rand -= rule.weight;
            if (rand < 0)
            {
                return rule.structure;
            }
        }

        return null;
    }

    static public TileModel[,] StructureFill(TileModel parent, TileModel[,] tiles, StructureRule[] rules, double chanceNone, TerrainRule[] baseFill, Terrain.TerrainType[] replace = null)
    {
        var (width, height) = Shape3D(tiles);
        if (replace == null)
        {
            tiles = new TileModel[width, height];
        }
        else
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (tiles[x, y] != null && replace.Contains(tiles[x, y].terrain.terrainType))
                    {
                        tiles[x, y] = null;
                    }
                }
            }
        }
        for (int x = -width / 2; x < width * 3 / 2; x++)
        {
            for (int y = -height / 2; y < height * 3 / 2; y++)
            {
                Structure thing = RandomStructureFromRule(parent, rules, chanceNone);
                if (thing != null)
                {
                    tiles = thing.AttemptPlace(parent, tiles, x - RND.Next(-thing.rules.GetLength(1), 0), y - RND.Next(-thing.rules.GetLength(0), 0));
                }
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] == null)
                {
                    tiles[x, y] = RandomTileFromRule(parent, baseFill);
                }
            }
        }
        return tiles;
    }


    static public TileModel[,] StructureTile(TileModel parent, TileModel[,] tiles, StructureRule[] rules, TerrainRule[] baseFill)
    {
        var (width, height) = Shape3D(tiles);
        tiles = new TileModel[width, height];

        // Structure rules are stored by row, column. Maps are indexed by x, y.
        int tileWidth = rules[0].structure.rules.GetLength(1);
        int tileHeight = rules[0].structure.rules.GetLength(0);
        int tileStartX = -RND.Next(0, tileWidth);
        int tileStartY = -RND.Next(0, tileHeight);

        for (int y = tileStartY; y < height; y += tileHeight)
        {
            for (int x = tileStartX; x < width; x += tileWidth)
            {
                Structure thing = RandomStructureFromRule(parent, rules, 0);
                if (thing != null)
                {
                    if (thing.rules.GetLength(1) != tileWidth || thing.rules.GetLength(0) != tileHeight)
                    {
                        throw new ArgumentException("Rules must be the same dimensions");
                    }
                    else
                    {
                        tiles = thing.AttemptPlace(parent, tiles, x, y);
                    }
                }
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] == null)
                {
                    tiles[x, y] = RandomTileFromRule(parent, baseFill);
                }
            }
        }
        return tiles;
    }
    static public TileModel[,] PlaceStructure(TileModel parent, TileModel[,] tiles, StructureRule[] rules, int initX, int initY, TerrainRule[] baseFill, int rotate, Terrain.TerrainType[] replace)
    {
        var (width, height) = Shape3D(tiles);
        if (replace == null)
        {
            tiles = new TileModel[width, height];
        }
        else
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (tiles[x, y] != null && replace.Contains(tiles[x, y].terrain.terrainType))
                    {
                        tiles[x, y] = null;
                    }
                }
            }
        }
        Structure thing = RandomStructureFromRule(parent, rules, 0);
        if (thing != null)
        {
            tiles = thing.AttemptPlace(parent, tiles, initX, initY, rotate);
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] == null)
                {
                    tiles[x, y] = RandomTileFromRule(parent, baseFill);
                }
            }
        }
        return tiles;
    }
    static private (int, int) Shape3D<T>(T[,] array) => (array.GetLength(0), array.GetLength(1));
}
