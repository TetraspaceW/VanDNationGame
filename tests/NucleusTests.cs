using System;
using System.Collections.Generic;
using System.Linq;
using Element = Terrain.AtomElement;
using TileType = Terrain.TerrainType;

internal static class NucleusTests
{
    public static void Run()
    {
        (Element element, int protons, int neutrons)[] cases =
        [
            (Element.Hydrogen, 1, 0), (Element.Deuterium, 1, 1), (Element.Tritium, 1, 2),
            (Element.Helium, 2, 2), (Element.Lithium, 3, 4), (Element.Beryllium, 4, 5), (Element.Boron, 5, 6),
            (Element.Carbon, 6, 6), (Element.Carbon13, 6, 7), (Element.Carbon14, 6, 8),
            (Element.Nitrogen, 7, 7), (Element.Nitrogen15, 7, 8), (Element.Oxygen, 8, 8),
            (Element.Fluorine, 9, 10), (Element.Neon, 10, 10), (Element.Sodium, 11, 12),
            (Element.Magnesium, 12, 12), (Element.Aluminium, 13, 14), (Element.Silicon, 14, 14),
            (Element.Phosphorus, 15, 16), (Element.Sulfur, 16, 16), (Element.Chlorine, 17, 18),
            (Element.Argon, 18, 22), (Element.Potassium, 19, 20), (Element.Calcium, 20, 20),
            (Element.Titanium, 22, 26), (Element.Iron, 26, 30),
            (Element.Bromine, 35, 44), (Element.Strontium, 38, 50)
        ];

        foreach (var (element, protons, neutrons) in cases)
        {
            CheckAtom(element, protons, neutrons, ionized: false);
            CheckAtom(element, protons, neutrons, ionized: true);
        }
    }

    private static void CheckAtom(Element element, int protons, int neutrons, bool ionized)
    {
        var props = new Dictionary<PropKey, string> { [PropKey.AtomElement] = element.ToString() };
        if (ionized) { props[PropKey.AtomIsIonized] = "True"; }

        var tile = new TileModel(new Terrain(TileType.Atom, props), null, -26, zoomable: true);
        for (int scale = -27; scale >= -30; scale--)
        {
            var next = new TerrainGenerator(tile).GenerateTerrain().Cast<TileModel>().Single(t => t.zoomable);
            if (next.terrain.terrainType != TileType.Nucleus || next.parent != tile || next.scale != scale)
            {
                throw new Exception($"Lost the {element} nucleus at scale {scale}.");
            }
            tile = next;
        }

        var cells = new TerrainGenerator(tile).GenerateTerrain().Cast<TileModel>().ToArray();
        var background = ionized ? TileType.IntermolecularSpace : TileType.ElectronCloud;
        if (cells.Count(t => t.terrain.terrainType == TileType.Proton) != protons ||
            cells.Count(t => t.terrain.terrainType == TileType.Neutron) != neutrons ||
            cells.Any(t => t.zoomable != (t.terrain.terrainType is TileType.Proton or TileType.Neutron) ||
                           (!t.zoomable && t.terrain.terrainType != background) || t.parent != tile || t.scale != -31))
        {
            throw new Exception($"Invalid {element} nucleus (ionized={ionized}).");
        }
    }
}
