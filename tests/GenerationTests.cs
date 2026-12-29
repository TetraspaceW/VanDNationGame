using System;
using System.Linq;
using Type = Terrain.TerrainType;

internal static class GenerationTests
{
    public static void Run()
    {
        CheckInsectSurroundings();
        CheckCrowdedOrbits();
        CheckRectangularTiling();
        foreach (var spectralClass in Enum.GetValues<SolarSystemGenerator.SpectralClass>())
        {
            var star = new TileModel(new Terrain(Type.SolarSystem, new()
            {
                [PropKey.SpectralClass] = spectralClass.ToString()
            }), null, 0, true);
            CheckSystem(new MapModel(star));
        }
    }

    private static void CheckSystem(MapModel system)
    {
        foreach (var tile in system.Tiles)
        {
            if (tile == null || tile.parent != system.parent || tile.scale != system.parent.scale - 1)
            {
                throw new Exception("Missing or disconnected solar system tile.");
            }

            var props = tile.terrain.props;
            if (props.TryGetValue(PropKey.PlanetHydrosphereCoverage, out var coverage) && coverage == "0" &&
                (props[PropKey.PlanetHydrosphereType] is "Liquid" or "IceSheet" || bool.Parse(props[PropKey.PlanetIsLifeBearing])))
            {
                throw new Exception("A dry planet acquired a surface ocean, ice sheet or life.");
            }
            if (tile.internalMap != null) { CheckSystem(tile.internalMap); }
        }
    }

    private static void CheckInsectSurroundings()
    {
        var insect = new TileModel(new Terrain(Type.Insect, new()
        {
            [PropKey.Habitat] = Type.VerdantTerrain.ToString(),
            [PropKey.PlanetIsLifeBearing] = "True"
        }), null, -18, true);
        var tiles = new TerrainGenerator(insect).GenerateTerrain();
        if (tiles[0, 0].terrain.terrainType != Type.Mineral ||
            tiles[0, 0].terrain.props[PropKey.Mineral] != Terrain.Mineral.Silica.ToString() ||
            !tiles.Cast<TileModel>().Any(t => t.terrain.terrainType == Type.Skin))
        {
            throw new Exception("The ground around an insect should reach the mineral layer at scale -19.");
        }
    }

    private static void CheckRectangularTiling()
    {
        var parent = new TileModel(new Terrain(Type.Void), null, -25);
        var tiles = TerrainGenRule.StructureTile(parent, new TileModel[14, 2],
            [new StructureRule(Chem.CARBON_DIOXIDE_ICE, 1)], [new TerrainRule(Type.IntermolecularSpace)]);
        if (tiles.Cast<TileModel>().Any(tile => tile.terrain.terrainType != Type.Atom))
        {
            throw new Exception("A repeating structure must cover the full width of a rectangular map.");
        }
    }

    private static void CheckCrowdedOrbits()
    {
        var parent = new TileModel(new Terrain(Type.SystemOrbit), null, -4);
        var tiles = new TileModel[5, 1];
        TerrainRule[] body = [new TerrainRule(Type.OuterSystemBody, true)];
        TerrainGenRule.Fill(parent, tiles, body);
        TerrainGenRule.AddAtDistance(parent, tiles, [new TerrainRule(Type.Void)], (0, 0), 1, [Type.OuterSystemBody]);
        TerrainGenRule.AddOneRandomly(parent, tiles, [new TerrainRule(Type.Void)], [Type.OuterSystemBody]);
        if (tiles.Cast<TileModel>().Any(t => t.terrain.terrainType != Type.OuterSystemBody))
        {
            throw new Exception("Placement on a full map must leave all protected tiles intact.");
        }

        tiles[2, 0] = null;
        tiles[3, 0] = null;
        TerrainGenRule.AddAtDistance(parent, tiles, body, (0, 0), 1, [Type.OuterSystemBody]);
        TerrainGenRule.AddCircle(parent, tiles, [new TerrainRule(Type.KuiperBeltBodies)],
            (0, 0), 2, false, preserveZoomable: true);
        if (tiles[2, 0]?.terrain.terrainType != Type.OuterSystemBody || tiles[3, 0] != null)
        {
            throw new Exception("A world must keep the nearest free orbit, even when a belt shares its radius.");
        }
    }
}
