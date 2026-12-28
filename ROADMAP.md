# Roadmap

Status: **preview** (`QuestSharp.Adventure 0.1.0-net11-preview.2`). What exists works and is covered by tests; what follows is in
order of priority, not of date.

## Done

- [x] First version: a Blazor Server app with a Microsoft-Decision-1 parser, drawn scenes and a chat overlay.
- [x] **World and story in QBSharp**: rooms, items, characters, scenes and rules are scripts; the engine no longer
  contains the story.
- [x] **Core as a library** (`QuestSharp.Adventure`), shared UI (`QuestSharp.UI`), **Player** as the runtime.
- [x] **Studio**: scene browser, collapsible file tree, Monaco with QBSharp (colours, real completion, live
  diagnostics), scene preview with adjustable state, *Play room* / *Play game* on unsaved buffers, creating a room
  from a template.
- [x] **First episode** in `games/` (*Ghost in the Grid*, 4 rooms, playable to victory).
- [x] **NuGet package** of the engine in the local feed, verified by an external consumer.
- [x] **Decision-1 in Ralf**: `IDecisionClient` + `FoundryDecisionClient` + factory, with tests and a real call.
- [x] Two-level parser (Decision-1 → local rules) with options limited to what exists in the room.
- [x] Everything in English: story, engine messages, UI and documentation.
- [x] **Retro looks**: VGA 256 colours (mode 13, rain by palette cycling) and EGA 16 colours (mode 7) on a Screen9 card,
  selectable in the Player and the Studio.
- [x] **Localisation**: logic in English, texts in any language through `lang/<code>.bas` (gettext-style keys),
  built-in English and Italian packs, language selector in the Studio, missing-translation warnings; `ep01` in Italian.
- [x] **.NET 11 only**: engine, retro renderer and tests moved from `net10.0`; build output outside the repository.

## Playable rooms (0.2)

A room becomes a game of its own kind; the first one is a fixed-screen platform room in the spirit of *Impossible
Mission* (original art), with terminals where the player writes programs. The direction is described in
[docs/DESIGN.md](docs/DESIGN.md).

- [x] **Platform room**: movement and jumping, patrolling robots, furniture to search, running in the browser.
- [x] **Terminal**: a QBSharp program written by the player stops robots and opens doors.
- [x] **Two connected rooms** in a folder-per-room format (`games/station`), with a fluent C# builder for the same model.
- [x] **Platform designer** in the Studio.
- [x] **Final screen**, `Debug(value)` for player programs, line numbers in the terminal and in the designer.
- [x] **One game, two room types**: scene and platform rooms in the same game folder, with common inventory and flags
  (`QuestSharp.Core`, `QuestSharp.Runtime`).
- [x] **One Player**, running the game in the browser, and **one Studio** with an editor per room type.
- [ ] Save and load, sprites and backgrounds from files, sound, elevators.
- [ ] Later: signal analysis with ScienceSharp, programs that keep running in a room, Studio operations for Ralf, MIDI
  music, mini-games nested in devices.

## Engine improvements

- [ ] **Save and load** of the game (`GameState` is already plain data: it needs serialisation, slots, and the room
  flags on restart).
- [ ] **Diagnostics with a precise position** for reference errors (today `CQ0001` points to `story.bas(1,1)`): have
  the builders record the file and line of the declaration.
- [ ] **Translation panel in the Studio**: a table of every translatable text (extracted statically, including `g.Say`
  lines) with its translation per language, and coverage per language.
- [ ] **Plurals, gender and word order** helpers for translations (today one string per source text, `{0}` only).
- [ ] **More built-in languages** (French, German, Spanish): engine messages and parser vocabulary.
- [ ] **Custom verbs**: a story declares its own verbs (with synonyms) that enter Decision-1's questions.
- [ ] **Automated Studio tests** (today verified by driving a browser by hand): bUnit for `StudioSession` and the
  components, a test of the Monaco flow.
- [ ] **Safer saving in the Studio**: confirmation on exit with modified files, recovery from the buffers.
- [ ] **File operations in the Studio**: new game, rename and delete rooms and files (today only "new room").

## Later

- [ ] **Retro polish**: sprites authored for 320×200 (today they are scaled down from large images), palette fades
  between rooms, animated neon by palette cycling (the `pulse` effect is a static tint), sprite bob in the retro looks.
- [ ] **In-canvas text with the IBM VGA font**: the chat as a Sierra-style text box drawn on the card (today it is HTML
  over the canvas, which is better for scrolling and pasting).
- [ ] **Terminal player**: show the retro frames with Screen9's ANSI renderer, to play QuestSharp in a console.
- [ ] **Sound**: PC speaker / AdLib-style music and effects through Screen9's `PCMusic` and `PCSpeaker`.

- [ ] **More episodes / chapters**: state carried from one story to another, `Import` of libraries shared between
  stories (a shared folder).
- [ ] **Visual scene editor** in the Studio: drag sprites on the preview and write the coordinates into the `.bas`.
- [ ] **Artwork generation from the Studio** (via Ralf): from a room's prompt to the image in `assets/`.
- [ ] **Audio**: ambient music per room and effects per hook (`Game.Play("...")`).
- [ ] **Effects**: more renderer effects (fog, glitch, flickering neon) and frame-by-frame sprite animations.
- [ ] **Studio as a tool**: a `dotnet tool` (`questsharp-studio`) and a Player that can be published as a single
  executable.
- [ ] **Observable game state** in the Studio: edit flags and inventory during Play, step through the hooks.
- [ ] **Publishing** the package to a non-local feed, (`QBSharp.Core` and `RalfAI.*` are on the public feed).
- [ ] **Multi-user hosting** of the Player (persistent sessions, cost limits for the calls to Decision-1).

## Out of scope (for now)

- A sandbox for scripts: stories are trusted code (see ARCHITECTURE).
- 3D or real-time graphics beyond the 2D canvas.
- A scripting language other than QBSharp.
