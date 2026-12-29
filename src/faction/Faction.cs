using System.Collections.Generic;
class Faction
{
    public bool player { get; set; }
    public HashSet<string> techsKnown { get; set; }
    public List<string> startingBuildings { get; set; }
}