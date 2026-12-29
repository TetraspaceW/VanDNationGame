using System.Collections.Generic;
using System.Linq;

public partial class MapModel
{
	public TileModel[,] Tiles;
	public TileModel parent;
	public List<Building> Buildings = [];

	public MapModel(TileModel parent) : this(parent, new TerrainGenerator(parent).GenerateTerrain()) { }

	public MapModel(TileModel parent, TileModel[,] tiles)
	{
		this.parent = parent;
		Tiles = tiles;
	}

	public MapModel FindHabitablePlanet(int requiredSites = 1)
	{
		if (parent.terrain.terrainType == Terrain.TerrainType.TerrestrialPlanet)
		{
			return StartingSites().Take(requiredSites).Count() == requiredSites ? this : null;
		}

		foreach (var tile in Tiles.Cast<TileModel>().Where(t => t.zoomable && t.scale >= -9).OrderBy(_ => RND.Next()))
		{
			var terrain = tile.terrain;
			if (terrain.terrainType is Terrain.TerrainType.Star or Terrain.TerrainType.GasGiant) { continue; }
			if (terrain.props.TryGetValue(PropKey.PlanetIsLifeBearing, out var life) && !bool.Parse(life)) { continue; }
			if (terrain.props.TryGetValue(PropKey.PlanetHydrosphereCoverage, out var coverage) &&
				int.Parse(coverage) is < 25 or > 75) { continue; }

			// Only retain newly generated maps on the path to the starting planet.
			// Solar systems already have connected maps that must stay together.
			var candidate = tile.internalMap ?? new MapModel(tile);
			var planet = candidate.FindHabitablePlanet(requiredSites);
			if (planet != null)
			{
				tile.internalMap = candidate;
				return planet;
			}
		}
		return null;
	}

	private IEnumerable<(int, int)> StartingSites()
	{
		for (int x = 0; x < Tiles.GetLength(0); x++)
		{
			for (int y = 0; y < Tiles.GetLength(1); y++)
			{
				if (Tiles[x, y].terrain.terrainType == Terrain.TerrainType.VerdantTerrain && GetBuildingAt(x, y) == null)
				{
					yield return (x, y);
				}
			}
		}
	}

	public bool PlaceStartingBuildings(List<string> buildings)
	{
		var sites = StartingSites().OrderBy(_ => RND.Next()).Take(buildings.Count).ToArray();
		var templates = buildings.Select(BuildingTemplateList.Get).ToArray();
		if (sites.Length < buildings.Count || templates.Any(t => t.size != GetTileScale() ||
			!t.terrainTypes.Contains(Terrain.TerrainType.VerdantTerrain))) { return false; }

		for (int i = 0; i < buildings.Count; i++)
		{
			if (!TryPlaceBuildingAt(templates[i], sites[i], ignoreCost: true)) { return false; }
		}
		return true;
	}

	public bool TryPlaceBuildingAt(BuildingTemplate building, (int x, int y) coords, bool ignoreCost = false)
	{
		var (x, y) = coords;
		if (parent.internalMap != null && parent.internalMap != this) { return false; }
		if (x < 0 || y < 0 || x >= Tiles.GetLength(0) || y >= Tiles.GetLength(1) ||
			building.size != GetTileScale() || GetBuildingAt(x, y) != null) { return false; }

		var site = Tiles[x, y];
		if (!building.terrainTypes.Contains(site.terrain.terrainType)) { return false; }
		if (!ignoreCost && !parent.TrySubtractResource(building.cost.resource, building.cost.amount)) { return false; }

		// A larger site replaces every building beneath it. Keep the terrain
		// intact and leave unrelated branches of the map alone.
		foreach (var nested in TileModel.activeTiles.Where(t => t.GetParentAtScale(site.scale) == site).ToArray())
		{
			nested.internalMap.Buildings.Clear();
			TileModel.activeTiles.Remove(nested);
		}

		parent.internalMap ??= this;
		Buildings.Add(new Building(coords, building));
		TileModel.activeTiles.Add(parent);
		TileModel.RefreshEconomy();
		return true;
	}

	public Building GetBuildingAt(int x, int y)
	{
		return Buildings.FirstOrDefault(building => building.coords == (x, y));
	}

	public int GetTileScale()
	{
		return parent.scale - 1;
	}

	public HashSet<Terrain.TerrainType> GetTerrainTypes()
	{
		return Tiles.Cast<TileModel>().Select(tile => tile.terrain.terrainType).ToHashSet();
	}
}
