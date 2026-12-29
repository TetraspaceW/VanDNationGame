using System.Collections.Generic;
using System.Linq;

static class FactionList
{
    public static readonly List<Faction> factions = GameData.Load<List<Faction>>("faction.json");

    public static Faction GetPlayerFaction()
    {
        return factions.First(faction => faction.player);
    }
}
