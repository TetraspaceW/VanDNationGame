using Godot;
using System.Linq;

public partial class MapView : Area2D
{
	private CameraBuddy camera;
	private CollisionShape2D collision;
	private MapModel Model;
	private MapTileset terrainImages;
	private MapTileset buildingImages;
	private TileMapLayer tiles;
	private TileMapLayer grid;
	private TileMapLayer buildingTiles;
	private Sidebar sidebar;

	private int date = 2030;
	private double turns = 0;
	private double localEpoch = 2030;
	private double localYearLength = 1.0; // Default to Earth's year (1 turn per year)

	public override void _Ready()
	{
		TileModel.activeTiles.Clear();
		TileModel.RefreshEconomy();
		var startingBuildings = FactionList.GetPlayerFaction().startingBuildings;
		var startingTile = new TileModel(new Terrain(Terrain.TerrainType.InteruniversalSpace), null, 11, zoomable: true);
		startingTile.internalMap = new MapModel(startingTile);
		// Leave a free land tile so the player can expand the settlement.
		var planet = startingTile.internalMap.FindHabitablePlanet(startingBuildings.Count + 1);
		if (planet == null || !planet.PlaceStartingBuildings(startingBuildings))
		{
			GD.PushError("Could not find a planet with enough land for the starting buildings.");
			SetProcessUnhandledInput(false);
			return;
		}

		if (planet.parent.terrain.props.TryGetValue(PropKey.OrbitalPeriod, out var value) &&
			double.TryParse(value, out double period) && period > 0)
		{
			localYearLength = period;
			localEpoch = RND.Next(1, 10001);
			date = (int)(localEpoch / localYearLength);
		}

		camera = GetNode<CameraBuddy>("CameraBuddy");
		collision = GetNode<CollisionShape2D>("CollisionShape2D");
		terrainImages = new MapTileset("tiles");
		buildingImages = new MapTileset("buildings");
		tiles = new TileMapLayer { TileSet = terrainImages.Tileset };
		buildingTiles = new TileMapLayer { TileSet = buildingImages.Tileset };
		grid = new TileMapLayer { TileSet = CreateGridTileset() };
		AddChild(tiles);
		AddChild(buildingTiles);
		AddChild(grid);

		sidebar = GD.Load<PackedScene>("res://src/Sidebar.tscn").Instantiate<Sidebar>();
		sidebar.mapView = this;
		AddChild(sidebar);
		UpdateWholeMapTo(planet);
		sidebar.SetDateLabelText(date + " CE");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { Pressed: false } click ||
			click.ButtonIndex is not (MouseButton.Left or MouseButton.Right)) { return; }

		var cell = tiles.LocalToMap(tiles.GetGlobalTransformWithCanvas().AffineInverse() * click.Position);
		int x = cell.X, y = cell.Y;
		if (x < 0 || y < 0 || x >= Model.Tiles.GetLength(0) || y >= Model.Tiles.GetLength(1)) { return; }

		if (sidebar.selectedBuilding != null)
		{
			if (click.ButtonIndex == MouseButton.Left && Model.TryPlaceBuildingAt(sidebar.selectedBuilding, (x, y)))
			{
				UpdateTileAtLocation(x, y);
				UpdateSidePanel();
			}
			sidebar.SetSelectedBuilding(null);
		}
		else if (click.ButtonIndex == MouseButton.Right)
		{
			ZoomOutToExternalMap();
		}
		else
		{
			var tile = Model.Tiles[x, y];
			if (tile.zoomable && Model.GetBuildingAt(x, y) == null)
			{
				tile.internalMap ??= new MapModel(tile);
				UpdateWholeMapTo(tile.internalMap);
			}
		}
	}

	private void UpdateTileAtLocation(int x, int y)
	{
		var cell = new Vector2I(x, y);
		tiles.SetCell(cell, terrainImages.GetSourceId(Model.Tiles[x, y].image), Vector2I.Zero);
		var building = Model.GetBuildingAt(x, y);
		if (building != null)
		{
			buildingTiles.SetCell(cell, buildingImages.GetSourceId(building.template.image), Vector2I.Zero);
		}
		else
		{
			buildingTiles.EraseCell(cell);
		}
		grid.SetCell(cell, 0, Vector2I.Zero);
	}

	private void UpdateWholeMapTo(MapModel newModel)
	{
		Model = newModel;
		int width = Model.Tiles.GetLength(0), height = Model.Tiles.GetLength(1);
		tiles.Clear();
		buildingTiles.Clear();
		grid.Clear();

		for (int x = 0; x < width; x++)
		{
			for (int y = 0; y < height; y++)
			{
				UpdateTileAtLocation(x, y);
			}
		}

		sidebar.SetScaleLabelText(DistanceScale.TextForScale(Model.parent.scale));
		UpdateSidePanel();
		camera.SetMapSize(width, height);
		((RectangleShape2D)collision.Shape).Size = new Vector2(width * 64, height * 64);
		collision.Position = new Vector2(width * 32, height * 32);
	}

	private void UpdateSidePanel()
	{
		var resources = Model.parent.GetAvailableResources();
		var terrain = Model.parent.terrain;
		sidebar.SetSidePanelLabelText(resources.GetResourcesList() + "\nCurrently inside tile of type ", terrain.terrainType, (", " + terrain._debugProps()).TrimEnd(',', ' '));

		var terrainTypes = Model.GetTerrainTypes();
		var knownTechs = FactionList.GetPlayerFaction().techsKnown;
		var available = BuildingTemplateList.buildingTemplates
			.Where(template => template.size == Model.GetTileScale() &&
				knownTechs.Contains(template.technology) && template.terrainTypes.Overlaps(terrainTypes))
			.Select(template => (template, resources.GetAmount(template.cost.resource) >= template.cost.amount))
			.ToList();
		sidebar.SetAvailableBuildingsList(available);
	}

	static TileSet CreateGridTileset()
	{
		var tileset = new TileSet();
		var s = new TileSetAtlasSource
		{
			Texture = GD.Load<Texture2D>("res://assets/border.png"),
			TextureRegionSize = new Vector2I(64, 64)
		};
		s.CreateTile(Vector2I.Zero);
		tileset.AddSource(s, 0);
		tileset.TileSize = new Vector2I(64, 64);
		return tileset;
	}

	private void ZoomOutToExternalMap()
	{
		var current = Model.parent;
		if (current.parent == null)
		{
			current.parent = new TileModel(new Terrain(Terrain.TerrainType.InteruniversalSpace), null, current.scale + 1, zoomable: true);
			current.parent.internalMap = new MapModel(current.parent);
			var siblings = current.parent.internalMap.Tiles;
			siblings[RND.Next(0, siblings.GetLength(0)), RND.Next(0, siblings.GetLength(1))] = current;
			TileModel.RefreshEconomy();
		}
		UpdateWholeMapTo(current.parent.internalMap);
	}

	public void NextTurn()
	{
		TileModel.AdvanceTurn();
		turns += 1.0;
		date = (int)((localEpoch + turns) / localYearLength);
		UpdateSidePanel();
		sidebar.SetDateLabelText(date + " CE");
	}
}
