using System;
using System.Linq;

static class AtomGenerator
{
    // Use a specific isotope for the nucleus and retain the existing atomic
    // weights for composition calculations in water, stars and gas giants.
    private static (int Protons, int MassNumber, double AtomicWeight) ElementData(Terrain.AtomElement element)
    {
        return element switch
        {
            Terrain.AtomElement.Hydrogen => (1, 1, 1),
            Terrain.AtomElement.Deuterium => (1, 2, 2),
            Terrain.AtomElement.Tritium => (1, 3, 3),
            Terrain.AtomElement.Helium => (2, 4, 4.0026),
            Terrain.AtomElement.Lithium => (3, 7, 6.94),
            Terrain.AtomElement.Beryllium => (4, 9, 9.0122),
            Terrain.AtomElement.Boron => (5, 11, 10.81),
            Terrain.AtomElement.Carbon => (6, 12, 12),
            Terrain.AtomElement.Carbon13 => (6, 13, 13),
            Terrain.AtomElement.Carbon14 => (6, 14, 14),
            Terrain.AtomElement.Nitrogen => (7, 14, 14),
            Terrain.AtomElement.Nitrogen15 => (7, 15, 15),
            Terrain.AtomElement.Oxygen => (8, 16, 16.0),
            Terrain.AtomElement.Fluorine => (9, 19, 18.998),
            Terrain.AtomElement.Neon => (10, 20, 20.18),
            Terrain.AtomElement.Sodium => (11, 23, 22.99),
            Terrain.AtomElement.Magnesium => (12, 24, 24.305),
            Terrain.AtomElement.Aluminium => (13, 27, 26.982),
            Terrain.AtomElement.Silicon => (14, 28, 28.085),
            Terrain.AtomElement.Phosphorus => (15, 31, 30.974),
            Terrain.AtomElement.Sulfur => (16, 32, 32.06),
            Terrain.AtomElement.Chlorine => (17, 35, 35.45),
            Terrain.AtomElement.Argon => (18, 40, 39.95),
            Terrain.AtomElement.Potassium => (19, 39, 39.098),
            Terrain.AtomElement.Calcium => (20, 40, 40.078),
            Terrain.AtomElement.Titanium => (22, 48, 47.87),
            Terrain.AtomElement.Iron => (26, 56, 55.85),
            Terrain.AtomElement.Bromine => (35, 79, 79.904),
            Terrain.AtomElement.Strontium => (38, 88, 87.62),
            _ => throw new ArgumentOutOfRangeException(nameof(element))
        };
    }

    public static double ElementMassNumber(Terrain.AtomElement element) => ElementData(element).AtomicWeight;

    public static void PlaceNucleons(TileModel nucleus, TileModel[,] tiles)
    {
        var element = Enum.Parse<Terrain.AtomElement>(nucleus.terrain.props[PropKey.AtomElement]);
        var (protons, massNumber, _) = ElementData(element);
        var (centerX, centerY) = TerrainGenRule.ArbitraryCenter(tiles);

        // Choose the closest cells, then shuffle them to mix protons and
        // neutrons without changing the isotope's composition.
        var cells = from x in Enumerable.Range(0, tiles.GetLength(0))
                    from y in Enumerable.Range(0, tiles.GetLength(1))
                    let dx = x - centerX
                    let dy = y - centerY
                    orderby dx * dx + dy * dy, RND.Next()
                    select (x, y);

        int placed = 0;
        foreach (var (x, y) in cells.Take(massNumber).OrderBy(_ => RND.Next()))
        {
            var type = placed < protons ? Terrain.TerrainType.Proton : Terrain.TerrainType.Neutron;
            tiles[x, y] = new TileModel(new Terrain(type), nucleus, nucleus.scale - 1, zoomable: true);
            placed++;
        }
    }
}
