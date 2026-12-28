# QuestSharp

An **engine for quest games**, with an editor. A game is a set of rooms, and each room is one of two types:
an illustrated **scene** played with typed commands (in the Sierra style of Space Quest and King's Quest) or a playable
**platform** room with robots, furniture and programmable terminals. Inventory and flags are common, and an exit can
lead from one type to the other. Behaviour is written in **QBSharp**, the parser of the scenes is
**Microsoft-Decision-1** (through RalfAI), and everything is drawn on a canvas in the browser.

<p align="center">
  <img src="docs/images/player.png" alt="The Player: a full-screen scene with the chat overlaid" width="48%">
  <img src="docs/images/studio-editor.png" alt="The Studio: the list of rooms, the files and the code editor" width="48%">
</p>

Read the [usage guide](USAGE.md), the [architecture](ARCHITECTURE.md), the [roadmap](ROADMAP.md) and the
[open points](OPENPOINTS.md). The direction is in the [design notes](docs/DESIGN.md).

## Quick start

You need the .NET 11 SDK. `QBSharp.Core`, `RalfAI.*` and `Screen9` are restored from the public feed
`https://nuget.marcoparenzan.com/v3/index.json` (already set in [nuget.config](nuget.config)).

```powershell
dotnet test QuestSharp.slnx
dotnet run --project src/QuestSharp.Player    # http://localhost:5100  the list of games
dotnet run --project src/QuestSharp.Studio    # http://localhost:5200  the editor
```

Without credentials the scenes use the local rule-based parser. For Microsoft-Decision-1:

```powershell
cd src/QuestSharp.Player
dotnet user-secrets set "QuestSharp:RalfConfigFile" "D:\Configurations\RalfAI\config.json"
```

(Player and Studio share the same secrets.) Details in [USAGE.md](USAGE.md).

## The games in the repository

| Folder | Rooms | What it is |
|---|---|---|
| `games/ghost-in-the-grid` | 4 scenes | A cyberpunk text adventure, with an Italian translation. |
| `games/station` | 2 platform rooms | A space station: avoid the robots, program the terminals. |
| `games/crossing` | 2 scenes, 1 platform room | A short example that goes from one type to the other. |

## The parts

| Project | What it does |
|---|---|
| `src/QuestSharp.Core` | What every room type shares: the game folder, `game.yaml`, inventory and flags. |
| `src/QuestSharp.Adventure` | Scene rooms: loads the QBSharp story, plays the commands, computes the scenes, holds the parsers. |
| `src/QuestSharp.Platform` | Platform rooms: model (YAML and fluent API), simulation, commands, QBSharp terminals, designer operations. |
| `src/QuestSharp.Runtime` | `QuestGame`: one play-through of a whole game, across both room types. |
| `src/QuestSharp.Web` | The Blazor views of a running game and the JavaScript renderers. |
| `src/QuestSharp.Retro` | The VGA 256 colours and EGA 16 colours looks of the scenes, on [Screen9](https://github.com/marcoparenzan/Screen9). |
| `src/QuestSharp.UI` | What the two applications share on the server: services, game endpoints, Tailwind CSS. |
| `src/QuestSharp.Player`, `src/QuestSharp.Player.Client` | The Player: the game runs in the browser (WebAssembly). |
| `src/QuestSharp.Studio` | The editor: rooms, scene preview, platform designer, code with diagnostics, Play. |
| `tests/` | The games played to the end, parsers, translations, diagnostics, retro renderers, designer operations. |

## A game in brief

```text
games/my-game/
  game.yaml                    title, intro, first room
  story.bas                    needed when there are scene rooms: items, characters, global rules, Imports
  rooms/<id>/room.yaml         the type of the room; the layout of a platform room
  rooms/<id>/room.bas          a scene room; optional hooks of a platform room
  lang/it.yaml  lang/it.bas    translations
  assets/                      images of the scenes
```

A scene room is declared in QBSharp:

```vb
Dim r = Story.Room("street")
r.Title = "Neon Alley"
r.Exit("east", "club")
r.Background("scenes/street.png")

Function OnVerb(g, verb, obj, target) As Boolean
    If verb = "buy" And g.Has("chip") Then
        g.Remove("chip")
        g.Give("icebreaker")
        g.Say("Rattler hands you a data cube.")
        Return True
    End If
    Return False
End Function
```

A platform room is YAML, and the player programs its terminals in QBSharp:

```vb
Room.Robot("sentry1").Stop()
Room.Door("vault").Unlock(385)
```

## Three looks

A scene can be shown in **HD** (the images of the game), **VGA 256 colours** or **EGA 16 colours**. The retro looks are
drawn on the server by a Screen9 card (320×200) and sent to the browser as indexed frames; on VGA the rain animates by
palette cycling.

<p align="center">
  <img src="docs/images/player-vga-256.png" alt="VGA 256 colours" width="48%">
  <img src="docs/images/player-ega-16.png" alt="EGA 16 colours" width="48%">
</p>

Pick it with `QuestSharp:Graphics` (`hd`, `vga`, `ega`), `?gfx=vga` in the Player URL, or the selector in the Studio.

## Languages

Ids, verbs, flags and the texts in the game files are English. A translation maps each English text to another
language; see [USAGE.md](USAGE.md#translating-a-game). Play in Italian with the link in the Player's list, `?lang=it`,
or the language selector in the Studio.

## How it came about

QuestSharp started as CyberQuest, a Blazor Server app with the world written in C#. Then the world and the story moved
into QBSharp, the core became a library, and the Player and the Studio were born. Platform rooms were added as a second
kind of game, and then the two became room types of the same game. The artwork is generated with image models from the
prompts in [docs/scene-prompts.md](docs/scene-prompts.md).

## Dependencies outside this repository

| What | Where |
|---|---|
| **QBSharp.Core** `0.7.0-net11-preview.3`, **Screen9** `1.0.0.1` | `Screen9` repo, public feed |
| **RalfAI.Abstractions** `1.0.2-net11-preview.1.1`, **RalfAI.Providers** `1.0.6-net11-preview.1.1` | `RalfAI` repo, public feed |
| **YamlDotNet** `18.1.2`, **StbImageSharp** `2.30.15` | nuget.org |
| **Monaco** `0.52.2` | jsDelivr CDN (Studio only, needs the network) |
