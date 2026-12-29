using System;
using System.Linq;
using Type = Terrain.TerrainType;

internal static class MapTests
{
    public static void Run()
    {
        try
        {
            var buildings = FactionList.GetPlayerFaction().startingBuildings;
            var small = Surface(buildings.Count - 1);
            if (small.FindHabitablePlanet(buildings.Count) != null || small.PlaceStartingBuildings(buildings) ||
                small.Buildings.Count != 0)
            {
                throw new Exception("An undersized planet accepted a partial settlement.");
            }

            var map = Surface(5);
            if (map.FindHabitablePlanet(buildings.Count) != map || !map.PlaceStartingBuildings(buildings) ||
                map.Buildings.Select(b => b.coords).Distinct().Count() != buildings.Count)
            {
                throw new Exception("Starting buildings must occupy distinct land tiles.");
            }

            var sites = Enumerable.Range(0, 5).Where(x => map.GetBuildingAt(x, 0) == null).ToArray();
            var site = map.Tiles[sites[0], 0];
            var sibling = map.Tiles[sites[1], 0];
            var smaller = BuildingTemplateList.Get("Small Mine");
            var larger = BuildingTemplateList.Get("Mine");
            site.internalMap = new MapModel(site);
            sibling.internalMap = new MapModel(sibling);
            if (!site.internalMap.TryPlaceBuildingAt(smaller, (0, 0), ignoreCost: true) ||
                !sibling.internalMap.TryPlaceBuildingAt(smaller, (0, 0), ignoreCost: true))
            {
                throw new Exception("Could not set up nested mines.");
            }

            if (map.TryPlaceBuildingAt(larger, (sites[0], 0)) || site.internalMap.Buildings.Count != 1 ||
                map.TryPlaceBuildingAt(larger, (-1, 0)) || map.TryPlaceBuildingAt(larger, (0, 1)) ||
                map.TryPlaceBuildingAt(smaller, (sites[0], 0), ignoreCost: true))
            {
                throw new Exception("An invalid purchase changed the map.");
            }
            for (int i = 0; i < 10; i++) { TileModel.AdvanceTurn(); }

            if (!map.TryPlaceBuildingAt(larger, (sites[0], 0)) ||
                map.TryPlaceBuildingAt(larger, (sites[0], 0), ignoreCost: true) ||
                site.internalMap.Buildings.Count != 0 || TileModel.activeTiles.Contains(site) ||
                sibling.internalMap.Buildings.Count != 1 || !TileModel.activeTiles.Contains(sibling))
            {
                throw new Exception("A larger building must replace only the buildings under its own site.");
            }

            TileModel.AdvanceTurn();
            // 10 turns of both small mines and one mine, minus 15 for the replacement,
            // then one turn of two mines and the surviving small mine.
            if (map.parent.GetAvailableResources().GetAmount("Metal") != 3.315m)
            {
                throw new Exception("Replacement changed the price or left a hidden producer active.");
            }
        }
        finally
        {
            TileModel.activeTiles.Clear();
            TileModel.RefreshEconomy();
        }
    }

    private static MapModel Surface(int land)
    {
        var planet = new TileModel(new Terrain(Type.TerrestrialPlanet, new()
        {
            [PropKey.PlanetType] = "Terrestrial",
            [PropKey.PlanetIsLifeBearing] = "True",
            [PropKey.PlanetHydrosphereType] = "Liquid"
        }), null, -9, true);
        var tiles = new TileModel[land, 1];
        TerrainGenRule.Fill(planet, tiles, [new TerrainRule(Type.VerdantTerrain, true, props: planet.terrain.props)]);
        return planet.internalMap = new MapModel(planet, tiles);
    }
}
