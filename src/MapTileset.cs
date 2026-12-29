using System;
using System.Collections.Generic;
using Godot;

public partial class MapTileset
{
	public TileSet Tileset { get; } = new() { TileSize = new Vector2I(64, 64) };
	private readonly Dictionary<string, int> sources = new(StringComparer.OrdinalIgnoreCase);

	public MapTileset(string folder)
	{
		LoadImages("res://assets/" + folder + "/", "");
	}

	public int GetSourceId(string image) => sources[image];

	private void LoadImages(string root, string folder)
	{
		// ResourceLoader keeps the original paths even when PNGs are remapped in an export.
		foreach (string file in ResourceLoader.ListDirectory(root + folder))
		{
			string path = folder + file;
			if (file.EndsWith('/'))
			{
				LoadImages(root, path);
			}
			else if (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
			{
				var source = new TileSetAtlasSource
				{
					Texture = GD.Load<Texture2D>(root + path),
					TextureRegionSize = Tileset.TileSize,
					ResourceName = path[..^4]
				};
				source.CreateTile(Vector2I.Zero);
				sources.Add(source.ResourceName, Tileset.AddSource(source));
			}
		}
	}
}
