using System;

public partial class Building
{
    public (int, int) coords;
    public BuildingTemplate template;
    public bool active;
    public TileResources storage;
    public TileResources capacity;

    public Building((int, int) coords, BuildingTemplate template)
    {
        this.coords = coords;
        this.template = template;
        active = true;
        storage = new TileResources();
        capacity = new TileResources();
        if (template.transport != null)
        {
            for (int i = 0; i < template.transport.resources.Length; i++)
            {
                capacity.AddAmount(template.transport.resources[i], template.transport.amount);
            }
        }
    }

    public bool TryMaintenance(TileModel tile)
    {
        var maintenance = template.maintenance;

        return maintenance == null || tile.TrySubtractResource(maintenance.resource, maintenance.amount);
    }

    public void SubtractResourceFromStorage(string resource, decimal amount)
    {
        var localChange = Math.Min(amount, storage.GetAmount(resource));
        storage.AddAmount(resource, -localChange);
    }

    public void AddResourceToStorage(string resource, decimal amount)
    {
        var localChange = Math.Min(amount, capacity.GetAmount(resource) - storage.GetAmount(resource));
        storage.AddAmount(resource, localChange);
    }

    public override string ToString()
    {
        return template.name;
    }
}