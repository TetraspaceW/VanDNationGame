using System;
using System.Collections.Generic;
using System.Linq;

public partial class TileModel(Terrain terrain, TileModel parent, int scale, bool zoomable = false)
{
    public Terrain terrain = terrain;
    public MapModel internalMap;
    public TileModel parent = parent;
    public bool zoomable = zoomable;
    public int scale = scale;
    public string image = terrain.filenameForTileType();
    public TileResources localResources = GetResources(terrain, scale);

    public static HashSet<TileModel> activeTiles = [];
    private static readonly Dictionary<TileModel, List<Building>> storageByRegion = [];

    public void SetTerrainType(Terrain.TerrainType terrainType)
    {
        terrain.terrainType = terrainType;
        image = terrain.filenameForTileType();
    }

    public static TileResources GetResources(Terrain terrain, int scale) { return new TileResources(); }

    public TileModel GetParentAtScale(int scale)
    {
        if (scale < this.scale) { return null; }
        if (scale == this.scale || parent == null) { return this; }
        return parent.GetParentAtScale(scale);
    }

    // Each transport serves exactly the subtree rooted at the limit of its range.
    // Index the building once, so zoom order cannot duplicate or hide its inventory.
    public static void RefreshEconomy()
    {
        storageByRegion.Clear();
        foreach (var tile in activeTiles)
        {
            foreach (var building in tile.internalMap.Buildings)
            {
                var transport = building.template.transport;
                if (!building.active || transport == null) { continue; }

                var region = tile.GetParentAtScale(transport.range);
                if (region == null) { continue; }
                if (!storageByRegion.TryGetValue(region, out var storage))
                {
                    storageByRegion[region] = storage = [];
                }
                storage.Add(building);
            }
        }
    }

    private IEnumerable<Building> StorageBuildings()
    {
        for (var region = this; region != null; region = region.parent)
        {
            if (storageByRegion.TryGetValue(region, out var buildings))
            {
                foreach (var building in buildings) { yield return building; }
            }
        }
    }

    // All maps use the same transport network for a turn. Maintenance determines
    // which buildings (including transports) will operate next turn.
    public static void AdvanceTurn()
    {
        RefreshEconomy();
        foreach (var tile in activeTiles) { tile.ExtractResources(); }
        foreach (var tile in activeTiles) { tile.ProcessResources(); }
        foreach (var tile in activeTiles)
        {
            foreach (var building in tile.internalMap.Buildings)
            {
                building.active = building.TryMaintenance(tile);
            }
        }
        RefreshEconomy();
    }

    private void ExtractResources()
    {
        foreach (var building in internalMap.Buildings)
        {
            var extraction = building.template.extraction;
            if (building.active && extraction != null)
            {
                TransferResource(extraction.resource, extraction.rate, deposit: true);
            }
        }
    }

    private void ProcessResources()
    {
        foreach (var building in internalMap.Buildings)
        {
            var process = building.template.process;
            if (!building.active || process == null) { continue; }

            var output = process.rate * process.amount;
            var capacity = StorageBuildings().Sum(b => b.capacity.GetAmount(process.output) - b.storage.GetAmount(process.output));
            if (capacity >= output && TrySubtractResource(process.input, process.rate))
            {
                TransferResource(process.output, output, deposit: true);
            }
        }
    }

    public TileResources GetAvailableResources()
    {
        var resources = new TileResources();
        foreach (var building in StorageBuildings())
        {
            resources.AddTileResources(building.storage);
        }
        return resources;
    }

    public bool TrySubtractResource(string resource, decimal amount)
    {
        return TransferResource(resource, amount, deposit: false);
    }

    private bool TransferResource(string resource, decimal amount, bool deposit)
    {
        if (amount < 0) { return false; }
        if (amount == 0) { return true; }

        // Work from live balances because multiple maps can share the same storage.
        var stores = new List<(Building building, decimal available)>();
        decimal total = 0;
        foreach (var building in StorageBuildings())
        {
            var stored = building.storage.GetAmount(resource);
            var available = deposit ? building.capacity.GetAmount(resource) - stored : stored;
            if (available <= 0) { continue; }
            stores.Add((building, available));
            total += available;
        }

        if (!deposit && amount > total) { return false; }
        amount = Math.Min(amount, total);
        // Keep at least the four decimal places used by small mines. Unbounded
        // repeating shares can otherwise leave an unspendable fractional balance.
        int precision = Math.Max(4, (int)Math.Max(amount.Scale, total.Scale));
        foreach (var (building, available) in stores)
        {
            // Split proportionally, leaving the exact remainder for the last store.
            var share = available == total ? amount : decimal.Round(amount * available / total, precision);
            if (deposit) { building.AddResourceToStorage(resource, share); }
            else { building.SubtractResourceFromStorage(resource, share); }
            amount -= share;
            total -= available;
        }
        return true;
    }
}
