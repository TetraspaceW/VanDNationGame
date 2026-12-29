using System.Collections.Generic;
using System.Linq;

static class BuildingTemplateList
{
    public static readonly List<BuildingTemplate> buildingTemplates = GameData.Load<List<BuildingTemplate>>("buildings.json");

    public static BuildingTemplate Get(string name)
    {
        return buildingTemplates.First(template => template.name == name);
    }
}
