using System.IO;
using Newtonsoft.Json;

internal static class GameData
{
    // Embedded data is available both in the editor and in exported games,
    // independently of the process working directory.
    public static T Load<T>(string name)
    {
        using var stream = typeof(GameData).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException("Game data is missing", name);
        using var reader = new StreamReader(stream);
        return JsonConvert.DeserializeObject<T>(reader.ReadToEnd());
    }
}
