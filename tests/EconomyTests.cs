using System;

internal static class EconomyTests
{
    public static void Run()
    {
        try
        {
            SharedProductionBeforeMaintenance(consumerFirst: true);
            SharedProductionBeforeMaintenance(consumerFirst: false);
            OrbitalMaintenance("Spaceport");
            OrbitalMaintenance("Space Elevator");
            StorageRangeAndPayments();
            InactiveStorage();
            FullOutputStorage();
        }
        finally { Reset(); }
    }

    private static void SharedProductionBeforeMaintenance(bool consumerFirst)
    {
        Reset();
        var orbit = Map(-8);
        var factory = Map(-9, orbit);
        var mine = Map(-9, orbit);
        if (consumerFirst) { TileModel.activeTiles.UnionWith([orbit, factory, mine]); }
        else { TileModel.activeTiles.UnionWith([mine, factory, orbit]); }

        var satellite = Add(orbit, "Satellite");
        Add(factory, "Electronics Factory");
        Add(mine, "Spaceport");
        Add(mine, "Mine");
        Add(mine, "Fission Power Plant");

        TileModel.AdvanceTurn();
        if (!satellite.active) { throw new Exception("Satellite missed this turn's electronics"); }
        Expect(orbit, "Electronics", 0.9m);
        Expect(factory, "Metal", 0.5m);
        Expect(mine, "Energy", 1.2m);
    }

    private static void OrbitalMaintenance(string transport)
    {
        Reset();
        var orbit = Map(-8);
        var surface = Map(-9, orbit);
        var station = Add(orbit, "Space Station");
        var telescope = Add(orbit, "Space Telescope");
        Add(surface, transport);
        Add(surface, "Fission Power Plant");

        for (int turn = 1; turn <= 3; turn++)
        {
            TileModel.AdvanceTurn();
            if (!station.active || !telescope.active)
            {
                throw new Exception($"{transport} did not deliver energy to orbit");
            }
            Expect(surface, "Energy", 1.2m * turn);
        }
    }

    private static void StorageRangeAndPayments()
    {
        Reset();
        var orbit = Map(-8);
        var surface = Map(-9, orbit);
        var left = Map(-10, surface);
        var right = Map(-10, surface);
        Add(surface, "Airport").storage.SetAmount("Metal", 1);
        Add(surface, "Airport").storage.SetAmount("Metal", 1);
        Add(surface, "Airport").storage.SetAmount("Metal", 9);
        TileModel.RefreshEconomy();
        Expect(orbit, "Metal", 0);
        Expect(left, "Metal", 11);
        for (int i = 0; i < 3; i++)
        {
            if (!left.TrySubtractResource("Metal", 0.0015m)) { throw new Exception("Valid purchase denied"); }
        }
        if (right.TrySubtractResource("Metal", 11)) { throw new Exception("Shared resources spent twice"); }
        Expect(right, "Metal", 10.9955m);
        if (!right.TrySubtractResource("Metal", 10.9955m)) { throw new Exception("Unable to spend the remaining balance"); }
        Expect(left, "Metal", 0);
    }

    private static void InactiveStorage()
    {
        Reset();
        var surface = Map(-9);
        var airport = Add(surface, "Airport");
        airport.storage.SetAmount("Metal", 10);
        TileModel.AdvanceTurn();
        Expect(surface, "Metal", 0);
        Add(surface, "Fission Power Plant");
        TileModel.AdvanceTurn();
        Expect(surface, "Metal", 10);
        Expect(surface, "Energy", 2.85m);
    }

    private static void FullOutputStorage()
    {
        Reset();
        var surface = Map(-9);
        var airport = Add(surface, "Airport");
        airport.storage.SetAmount("Metal", 2);
        airport.storage.SetAmount("Electronics", 100);
        Add(surface, "Electronics Factory");
        Add(surface, "Fission Power Plant");
        TileModel.AdvanceTurn();
        Expect(surface, "Metal", 2);
        Expect(surface, "Electronics", 100);
    }

    private static void Reset()
    {
        TileModel.activeTiles.Clear();
        TileModel.RefreshEconomy();
    }

    private static TileModel Map(int scale, TileModel parent = null)
    {
        var owner = new TileModel(new Terrain(Terrain.TerrainType.VerdantTerrain), parent, scale);
        owner.internalMap = new MapModel(owner, new TileModel[4, 1]);
        return owner;
    }

    private static Building Add(TileModel tile, string name)
    {
        var buildings = tile.internalMap.Buildings;
        var building = new Building((buildings.Count, 0), BuildingTemplateList.Get(name));
        buildings.Add(building);
        TileModel.activeTiles.Add(tile);
        return building;
    }

    private static void Expect(TileModel tile, string resource, decimal expected)
    {
        var amount = tile.GetAvailableResources().GetAmount(resource);
        if (amount != expected)
        {
            throw new Exception($"Expected {expected} {resource} at scale {tile.scale}, got {amount}");
        }
    }
}
