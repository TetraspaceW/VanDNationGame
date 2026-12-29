# VanDNationGame
Zoom in, zoom out.

![image](https://user-images.githubusercontent.com/2828594/197421022-8de871b9-5833-4b4d-9f52-850b43d94888.png)

This game is a universe generator. Each map is 10×10 tiles, and clicking on a tile expands it into a full map of its own representing a region of space ten times smaller. The scale of the game ranges from a 10 billion light year universe map to a 1 attometer quark map.

## Installation

Install the .NET build of [Godot 4.7.2](https://godotengine.org/download/archive/4.7.2-stable/) and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Import `project.godot` in Godot, build the C# project and press F5 to play.

## Tests

Run these commands from the project root. The smoke test uses the Godot .NET executable on your PATH.

```sh
dotnet build
dotnet run --project tests/GameTests.csproj
godot --headless --import
godot --headless --script tests/SmokeTest.gd
```

The C# tests cover world generation, nuclei, building placement and resource accounting. The Godot test starts a new game, advances turns, checks map navigation and buys a building.

See the [GitHub issues](https://github.com/TetraspaceW/VanDNationGame/issues) for proposed features.
