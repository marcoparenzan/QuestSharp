# Usage

## Installation

1. Install the **.NET 11 SDK** (every project targets `net11.0`).
2. Clone the repository and build it. The packages that are not on nuget.org (`QBSharp.Core`, `RalfAI.*`, `Screen9`)
   come from `https://nuget.marcoparenzan.com/v3/index.json`, already set in [nuget.config](nuget.config).

```powershell
git clone https://github.com/marcoparenzan/QuestSharp
cd QuestSharp
dotnet test QuestSharp.slnx
```

Node.js is needed **only** to regenerate Tailwind's CSS (the generated file is in the repository). The **Studio** needs
a network connection: Monaco is loaded from the jsDelivr CDN.

## Running

```powershell
dotnet run --project src/QuestSharp.Player    # http://localhost:5100
dotnet run --project src/QuestSharp.Studio    # http://localhost:5200
```

`dotnet run` uses the `launchSettings.json` files (**Development** environment). If you start a binary by hand, set
`ASPNETCORE_ENVIRONMENT=Development`: outside Development the libraries' assets (`_content/...`) are not served and the
page appears unstyled.

| Player address | What you get |
|---|---|
| `/` | the list of games, each also in Italian |
| `/play/<game>` | that game; `?lang=it` and `?gfx=vga` (or `ega`, `hd`) change language and look |
| `/platform`, `/platform/<game>` | older addresses of the same page |

## Configuration

Section `QuestSharp` (appsettings or user-secrets):

| Key | Meaning | Default |
|---|---|---|
| `GamesRoot` | folder that contains the games (one sub-folder each, with `game.yaml`) | the first `games` folder found going up from the app |
| `Game` | the game served at `/platform` | the first one found |
| `RalfConfigFile` | path of a Ralf `config.json`: **only** its `AzureAIFoundry` group is read | — |
| `Graphics` | look of the scenes: `hd`, `vga` (256 colours, mode 13) or `ega` (16 colours, mode 7) | `hd` |
| `Language` | language of the texts and of what the player types: `en`, `it`, or any code the game translates | `en` |

There are two ways to use Microsoft-Decision-1:

```powershell
cd src/QuestSharp.Player
# 1) point to Ralf's config.json (recommended: no key is copied)
dotnet user-secrets set "QuestSharp:RalfConfigFile" "D:\Configurations\RalfAI\config.json"
# 2) or set the three keys directly
dotnet user-secrets set "AzureAIFoundry:Endpoint" "https://<resource>.services.ai.azure.com/api/projects/<project>"
dotnet user-secrets set "AzureAIFoundry:ApiKey" "..."
dotnet user-secrets set "AzureAIFoundry:DecisionModelId" "Decision-1"     # optional
```

Player and Studio share the same `UserSecretsId`. With none of the above the game works with the **local parser**.
The key stays on the server: the browser asks the Player, which asks the model (`POST /decide`, **without
authentication**: run the Player only for yourself).

## Playing

In every room you can type commands; the inventory and the flags follow you from room to room.

**Scene rooms.** Type as you would speak; the parser understands free-form English (and, through Decision-1, other
languages):

```text
take a look at the jacket            grab the computer from the table       take the chip
go through the door                  talk to the guy who sells stuff        buy the program that breaks ICE
```

Canonical verbs: `look`, `examine`, `go`, `take`, `drop`, `use`, `talk`, `give`, `buy`, `jack_in`, `jack_out`,
`inventory`, `help`, `unknown`. The local parser knows English plus the vocabulary of the game language.

**Platform rooms.**

| Input | Effect |
|---|---|
| ← → (or A, D) | walk |
| Space, ↑ (or W) | jump; platforms can be jumped through from below |
| E | use what is within reach: search furniture, use a device, go through a door |
| Click | walk along the same surface, or act on a thing; a verb button chooses the action first |
| Typed commands | `examine`, `search`, `use`, `open`, `walk` + a name or id; `inventory`, `help` (in Italian: `esamina`, `cerca`, `usa`, `apri`...) |

Examining works from anywhere. Anything else needs the player to be there: on the same surface they walk to it,
otherwise "You are too far".

The end of a game shows the final screen, with the time played, the moves, how many times a robot caught you and
*Play again*.

### Programming a terminal

A terminal opens a console with line numbers. Write QBSharp and press Ctrl+Enter (Esc closes). The game is reached
through `Room`, which sees only the robots and doors the terminal controls. There is no `Print`: to look at a value
use `Debug(value)`, which shows `> value` under the editor; errors give the line number.

```vb
Room.Robot("sentry1").Stop()          ' also Start(), X, Direction, Running
Dim total = 0
Dim i = 0                             ' declare the loop variable
For i = 1 To 10
    total = total + i * i
Next
Room.Door("vault").Unlock(total)      ' also Open(), Close(), IsOpen
Debug(total)                          ' shows > 385
Room.Say("Done: " & total)            ' Room.Has("item") tests the inventory
```

A program has a limit of 200,000 steps, so an endless loop ends with an error.

---

### Saving and loading

The Player saves by itself: reload the page, or come back later, and the game goes on where it was. **Save / Load**, at
the top of the screen, opens the slots: the automatic one, three of your own, and **New game** (click twice). A platform
room stands still while the menu is open.

A save holds the room and the player's position, inventory, flags, the items in the scene rooms, what happened in the
platform rooms (robots, searched furniture, doors), the last 200 lines of the log, the time played and the programs
written on the terminals. It does not hold a search in progress, a walk ordered by a click or an open console.

- Saves stay **in the browser** (local storage), one set per game folder and per address of the Player. Clearing the
  site's data removes them; they do not follow you to another browser.
- The log comes back in the language it was told in, even if you change language.
- After editing a game, a save still loads as long as its title and the rooms it refers to are there. One that does not
  is refused; an automatic save that is refused is replaced by the new game.
- Script variables are not saved: keep what must survive in flags and items.
- The Studio's **Play** does not save.

## Writing a game

### The folder

```text
games/my-game/
  game.yaml                title, intro, start (id of the first room)
  story.bas                needed when there are scene rooms
  rooms/<id>/room.yaml     type: scene | platform (platform when omitted)
  rooms/<id>/room.bas      a scene room, or the hooks of a platform room
  lang/it.yaml, it.bas     translations
  assets/scenes/*.png      16:10 backgrounds
  assets/sprites/*.png     sprites with a transparent background
```

The folder name is the game's name (it shows up in the Studio's selector and in the Player's URL).

`game.yaml`:

```yaml
title: The Crossing
intro: A way up to the roof.
start: hall
```

### Exits from one type to the other

An exit names a room id, whatever its type: in a scene room `r.Exit("east", "shaft")`, in a platform room a door with
`to: roof`. An item taken in a scene room can be what a terminal `requires`; a flag set with `g.SetFlag` is read with
`Room.Flag`. `games/crossing` is the smallest example.

In a program, `Room.Door`, `Room.Robot` and `Room.Has` accept both the id written in the files (`"hatch"`) and the name
the player reads in their language (`"botola"`).

### Scene rooms

`rooms/<id>/room.yaml` contains `type: scene`; everything else is QBSharp. `story.bas` imports each scene room, and
declares the items and the characters.

### `story.bas`

```vb
Story.Title = "Ghost in the Grid"
Story.Intro = "YEAR 2087. You are Kai, a street netrunner..."
Story.Start = "apartment"                       ' id of the start room
Story.PlayerSprite = "sprites/kai.png"          ' path relative to assets/

Import "items" As Items                         ' runs items.bas
Import "rooms/apartment/room" As apartment          ' the alias MUST be the room id
Import "rooms/street/room" As street

' rules valid everywhere (optional)
Function OnVerb(g, verb, obj, target) As Boolean
    Return False
End Function
```

### Items, scenery, characters

```vb
Dim deck = Story.Item("deck", "cyberdeck", "A worn Ono-Sendai.")
deck.Aliases("deck, cyberdeck, computer, console")   ' words the player can use (also for the local parser)
deck.Icon = "sprites/deck.png"                        ' drawn on the floor if left there

Dim window = Story.Item("window", "window", "Down in the alley a drone scans the passers-by.")
window.Aliases("window, glass").Fixed()               ' scenery: you can look at it, not take it

Dim rattler = Story.Npc("rattler", "Rattler", "Plastic coat, chrome arm.")
rattler.Aliases("rattler, vendor, peddler")
```

**Ids** are identifiers (letters, digits, `_`). The **descriptions** also serve the parser: the clearer they are, the
better Decision-1 recognises the object.

### A room

```vb
Dim r = Story.Room("street")
r.Title = "Neon Alley"
r.Description = "Holographic signs bleed light onto the puddles."
r.Exit("west", "apartment")                   ' direction → room id
r.Exit("east", "club")
r.Contains("rattler")                          ' what is there at the start

r.Background("scenes/street.png")
r.Background("scenes/street_night.png").When("flag:night")        ' variant: the last one that holds wins
r.NpcSprite("rattler", "sprites/rattler.png", 41, 80, 52).Bob(1.2)   ' x%, y% (base), h%
r.ItemSprite("deck", "sprites/deck.png", 46, 57, 11)                 ' appears while the deck is in this room
r.Sprite("sprites/ice.png", 50, 73, 40).When("!flag:ice_broken").Alpha(0.9)
r.Effect("rain").Set("density", 110).Set("alpha", 0.3)
r.Effect("pulse").Color("255,45,149").Set("alpha", 0.06).Set("speed", 350).Region(0, 60, 100, 40)
r.Player(62, 96, 40)                           ' where the player stands: x%, y% (base), h%
```

- **Coordinates**: percentages of the scene. `x` is the centre, `y` the base of the sprite, `h` the height (the width
  follows from the proportions).
- **Conditions** (`When`, repeatable: all must hold): `item:x` (x is in this room), `has:x` (in the inventory),
  `flag:x`, with `!` to negate.
- **Available effects**: `rain` (`density`, `alpha`, optional `Region`), `pulse` (`Color` "r,g,b", `alpha`, `speed` in
  ms, `Region`). `windowRain` is an alias of `rain`, usually with a `Region`.
- If a room has no background, the check reports it.

### The rules: hooks

```vb
Function OnVerb(g, verb, obj, target) As Boolean
    If verb = "examine" And obj = "jacket" And Not g.Flag("chip_found") Then
        g.SetFlag("chip_found")
        g.Spawn("chip")                         ' puts the item in the room
        g.Say("Searching the inside pocket you find a credit chip!")
        Return True                             ' handled: the default command does not run
    End If
    Return False                                ' not handled: it is up to the next hook / the default
End Function

Function OnEnter(g, from)                       ' on entering the room
    g.Say("You smell ozone.")
End Function

Function OnDescribe(g)                          ' lines added to the description
    If Not g.Flag("ice_broken") Then
        g.Say("The ICE blocks your way.")
    End If
End Function
```

`verb` is one of the canonical verbs; `obj` and `target` are entity **ids** (or `""`); for `go`, `obj` is the
direction. For `give`, the object and the recipient may arrive swapped, so check both (see `rooms/club/room.bas` in Ghost in the Grid).

**`Game`** (the `g` parameter): `Say(text)`, `Room`, `Previous`, `Moves`, `Has(id)` (inventory), `InRoom(id)`,
`Flag(n)`, `SetFlag(n)`, `ClearFlag(n)`, `Give(id)` (into the inventory, from anywhere), `Remove(id)` (out of the
game), `Spawn(id)`, `SpawnIn(room, id)`, `GoTo(room)` (executed after the hook), `Win(text)`, `Lose(text)`.

### QBSharp tricks you meet right away

QBSharp has VB syntax but is not VB.NET (full specification: `docs/qbsharp/SPEC.md` in the Screen9 repo):

- One statement per line; **strings stay on one line** and have no escapes: `""` is a quote mark, no `\n`.
  For a long text with several paragraphs call `g.Say` several times.
- `If ... Then` is always multi-line, with no `ElseIf`: nest the `If`s.
- `And`/`Or` evaluate both sides; use `AndAlso`/`OrElse` for short-circuiting.
- `If`/`While` do **not** create a scope: two `Dim`s with the same name in the same function are an error, use
  different names or declare once.
- An imported `.bas` has an isolated scope: it sees `Story` and `Game`, not the variables of the other files.
- Variable and function names are case-insensitive, but **strings are not**: the engine passes the hooks the id *as you
  declared it*, so `obj = "Rattler"` does not match the id `rattler`. Always write ids the same way.

### The three looks

`hd` draws the story's images as they are. `vga` and `ega` are computed on the server from the same scene:

- the scene is scaled to **320×200**, its best palette is chosen (VGA: 256 colours, with the rain animated by palette
  cycling; EGA: 16 of the 64 hardware colours, no animation) and it is dithered;
- the first render of a story takes about a second (the images are decoded once), later scene changes a few hundred ms;
- nothing changes in the story: the same `.bas` files and images are used. Art that quantises well has clear shapes,
  strong contrast and few subtle gradients; check it in both looks in the Studio's selector.

---

### Platform rooms

`rooms/<id>/room.yaml` describes the room: `name`, `description`, `spawn`, `platforms`, `robots`, `furniture`,
`devices`, `doors`, and optionally `backdrop` (`station-lab`, `station-server`); a robot may set `kind: cleaner` or
`drone`. The screen is 960 x 600; `x`, `y` are where a thing stands (bottom centre). A jump reaches about
100 pixels, so put platforms about 90 apart. A door leads to a room id or to `exit` (the game is won); `code` makes it
need `Unlock(code)`. A device of kind `terminal` opens the console (`controls`, `pausesWorld`, `program`, `requires`);
any other kind calls `OnUse`. The optional `room.bas` can declare `Function OnEnter(room)` and
`Function OnUse(room, id)`. The same model can be built in C# with `PlatformRoomBuilder`.

---

## Translating a game

The file name is the language code. The **logic stays English** (ids, verbs, flags, hooks, and the text you write in the scripts); a language only changes
what the player reads and types. Texts are keyed by their **English source text**, gettext style, so scripts are
written once and never change per language.

```text
games/my-game/lang/it.bas    texts of the scene rooms, plus the words the player types
games/my-game/lang/it.yaml   "English text": "translation" (platform rooms, game.yaml; scenes read it too)
```

```vb
' lang/it.bas: the global Lang object is the only thing this file needs
Lang.Add("Neon Alley", "Vicolo Neon")                          ' a room title
Lang.Add("A worn Ono-Sendai Cyberspace 7.", "Un Ono-Sendai Cyberspace 7 consumato.")   ' a description
Lang.Add("cyberdeck", "cyberdeck")                              ' an entity name
Lang.Add("Rattler: «Looking for 'Mantis v2'?»", "Rattler: «Cerchi 'Mantis v2'?»")        ' a g.Say line
Lang.Add("You found {0} credits.", "Hai trovato {0} crediti.")  ' keep the {0} placeholders
Lang.Aliases("deck", "terminale, computer")                     ' Italian words for the entity with id "deck"
Lang.Verb("take", "pigliare, arraffa")                          ' extra local-parser verbs (take, go, use...)
Lang.Stop("il, lo, la")                                         ' filler words the local parser ignores
Lang.Preposition("su, contro")                                  ' words that introduce a second noun
```

- **What is translated**: the story intro, room titles and descriptions, entity names and descriptions, everything a
  hook says with `g.Say` / `g.Win` / `g.Lose`, and the engine's own messages ("You don't see anything like that.",
  "Exits:", direction words...). English and Italian engine messages are built in; a game can override any of them
  with a `Lang.Add` of the same English text.
- **Placeholders**: `g.Say("You found {0} credits.", 500)` fills `{0}` *after* translating, so each language orders
  the sentence as it needs. Texts without arguments are never formatted, so a literal `{` is safe.
- **What the player types**: the translated entity name and the `Lang.Aliases` words are matched by the local parser;
  with Decision-1 the model receives the English description *and* the translated one, so it understands the player's
  own words. Exits are English words (`east`); the parser also maps `est`, `ovest`... and the engine shows them
  translated in "Exits:".
- **Checking**: the Studio's **Check** (and `StoryRuntime.CheckAsync`) loads every `lang/<code>.bas`, reports script
  errors in that file, and gives a **warning `CQ0100`** for each declared text with no translation (intro, titles,
  descriptions, names). Texts spoken by hooks are only known at run time: `GameSession.Loc.Missing` lists the ones
  seen without a translation.
- **Unknown codes**: a language with no file (and no built-in pack) plays with the English texts and the English parser.

---

## The Studio

One editor for every game. It works on a copy of the game's text files: nothing is written until **Save all**, and the
**Play** buttons use the copy, saved or not.

1. Pick the **game** at the top, then the **language** and the **look** used by the preview and by Play.
2. On the left, the **rooms** with their type. Click one to edit it. To add a room, type an id, choose `platform` or
   `scene` and press **+**: a platform room gets a floor and a door back, a scene room gets a template and its `Import`
   in `story.bas`. Below, the **files** of the game (● marks unsaved ones).
3. **Design** depends on the type of the room.
   - *Scene room*: the preview, with checkboxes for the items in the room, the inventory and the flags the room uses.
   - *Platform room*: the designer. Add platforms, robots, furniture, terminals, gadgets and doors, drag them, edit
     them in the right panel. Things snap to a 10-pixel grid and stand on the platform below; a platform carries what
     is on it. A room file rewritten by the designer loses its comments.
4. **Code**: Monaco with QBSharp colours, completion and diagnostics. `Ctrl+S` saves. **Check** verifies the whole game;
   click a problem to go to its line.
5. **Play room** starts from the selected room, with the items the game could have given by then; **Play game** starts
   from the beginning. Play is disabled while the game has errors.

The game cannot be changed while there are unsaved files. Creating a game and deleting a room are done by hand in the
folder.

---

## Using the scene engine as a NuGet package

```powershell
.\ops\pack.ps1            # runs the tests and packs QuestSharp.Core and QuestSharp.Adventure into the local feed
```

In another project (with `D:\Dev\NuGetLocalFeed` among the NuGet sources):

```xml
<PackageReference Include="QuestSharp.Adventure" Version="0.1.0-net11-preview.2" />
```

```csharp
using QuestSharp.Adventure.Parsing;
using QuestSharp.Adventure.Play;
using QuestSharp.Adventure.Story;

var source = new DirectoryStorySource(@"games\ghost-in-the-grid");
await using var game = await GameSession.StartAsync(source, new LocalParser());

foreach (var line in game.StartLines) Console.WriteLine(line);
var turn = await game.SubmitAsync("take the deck");
foreach (var line in turn.Lines) Console.WriteLine(line);
Console.WriteLine(game.Scene.Background);            // what to draw
```

The package plays scene rooms only; `QuestGame` (both room types) is not packaged. With Decision-1:
`new FallbackParser(new DecisionParser(client), new LocalParser())`, where `client` is an `IDecisionClient`
(`RalfAI.Providers`: `DecisionClientFactory.CreateFromConfigFile(...)`). To validate a story without playing it:
`await StoryRuntime.CheckAsync(source)` returns the diagnostics (empty = a sound story).

## Generating the artwork

The prompts for the backgrounds and sprites (style, palette, composition, coordinates) are in
[docs/scene-prompts.md](docs/scene-prompts.md). The images go in the game's `assets/scenes` (16:10) and
`assets/sprites` (transparent PNGs); positions are tuned in the `.bas`, without touching code.

## Troubleshooting

| Symptom | Cause and remedy |
|---|---|
| Unstyled page, an "error" box at the top | The app is not running in Development: use `dotnet run` (or `ASPNETCORE_ENVIRONMENT=Development`). |
| The Player shows "Cannot load the game" or an error on start | The message names the problem; open the game in the Studio and press **Check**. |
| `Parser: local` even with credentials | `QuestSharp:RalfConfigFile` or `AzureAIFoundry:*` were not read, or the model was unsure: check the log. |
| Empty editor in the Studio | Monaco did not load from the CDN (offline): the network is needed. |
| Missing Tailwind styles after adding classes | `cd src/QuestSharp.UI; npm install; npm run build:css` (or a normal build with `node_modules` present). |
| The build does not copy the exe ("in use") | A Player/Studio instance is running: close it. |
