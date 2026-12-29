# Open points

Known things, limits and questions still unanswered. Each one says what happens today and what is proposed.

## To decide

| # | Question | Today | Proposal |
|---|---|---|---|
| D1 | **Where the Decision client lives** | In RalfAI (`IDecisionClient` in Abstractions, `FoundryDecisionClient` and `DecisionClientFactory` in Providers), committed there; packages on the public feed. | Possibly also expose a `Decide(...)` function to QBSharp scripts (not done). |
| D2 | **How QBSharp arrives** | `QBSharp.Core 0.7.0-net11-preview.3` from the public feed. | Have the Screen9 repo publish the package with its own `ops`, so the version has a single origin. |
| D3 | **Engine version** | `0.1.0-net11-preview.2`, a prerelease because it depends on prereleases. | Move to `0.1.0` when QBSharp is stable. |
| D4 | **Localisation model** | Logic is English; texts are keyed by their English source text (gettext style) in `lang/<code>.bas`. Changing the English wording of a text breaks its translations (they show as missing). | Keep English texts stable, or move to explicit keys (`Say("rattler.pitch")`) if stories grow large; the Studio's translation panel (roadmap) would make either safe. |
| D7 | **Programs written by the player** | In the Player they run in the browser; QBSharp is not a sandbox (L1), and in the Studio's Play they run on the server. | Fine for local use; restrict reflection in QBSharp before hosting the Studio for others. |
| D8 | **Publishing the Player** | `POST /decide` and the render endpoint have no authentication. | Add authentication and rate limits before exposing the Player on a network. |
| D9 | **Two translation formats** | `lang/<code>.bas` for scene texts and typed words, `lang/<code>.yaml` for `game.yaml` and platform rooms. | One YAML format for all texts, with the words to type as a separate section. |

## Known limits

| # | Limit | Effect | Note |
|---|---|---|---|
| L1 | **QBSharp is not a sandbox** | A malicious story can do whatever the surface and reflection allow. | Treat stories as trusted code. |
| L2 | **Position of reference errors** | `CQ0001` (e.g. an exit to a room that does not exist) points to `story.bas(1,1)`, not to the line that caused it. Syntax and runtime errors do have the correct file and line. | Roadmap 0.2. |
| L3 | **Hook discovery through an error** | The bare name (`street.OnVerb`) is evaluated and the error is read as "does not exist". It works, but an error of a completely different kind at the same point would be mistaken for a missing hook. | QBSharp exposes no "does this member exist?" API; ask Screen9 for one. |
| L4 | **One evaluation at a time** | Hooks cannot call other script in a nested way: that is why `GoTo` is queued. A long hook blocks the turn (limit of 1M steps per evaluation). | See ARCHITECTURE. |
| L5 | **Decision-1 and non-visible objects** | The options are only what is in the room and in the inventory: `buy icebreaker` works because `buy` may have an empty object and the script handles it, but a *non-visible* object cannot be named to the model. | For stories with shops: declare the goods as "visible" entities of the vendor, or a per-room `Wares` list. |
| L6 | **Confidence and latency** | A verb below 0.55 confidence is discarded. Every command costs a network call (a few hundred ms) and tokens. | Configurable threshold; cache for identical commands; an explicit "local only" mode. |
| L7 | **The local parser is simple** | Verb + nouns, English plus the game language's vocabulary, no sentence analysis: "take the deck and look at the window" is a single command. | See custom verbs; multiple commands ("and", "then") are not supported. |
| L8 | **Monaco from the CDN** | The Studio does not work offline; the version is pinned (`0.52.2`) but external. | Embed Monaco in `wwwroot` (npm) if offline use is needed. |
| L9 | **Generated Tailwind CSS is committed** | `src/QuestSharp.UI/wwwroot/questsharp.css` is regenerated with `npm run build:css` (the build does it by itself if `node_modules` exists). Forgetting to regenerate it after adding classes leaves them unstyled. | Switch to Tailwind's standalone CLI (no Node), as in Screen9. |
| L10 | **One QBSharp instance per game** | Every `GameSession` reloads the story (parse + running `story.bas`): negligible for Ghost in the Grid, to be measured for large games. | Cache the `StoryDefinition` for read-only games. |
| L11 | **Studio without automated tests** | The flow (open story, live diagnostics, preview, Play) is verified by driving a browser; the automated tests cover the engine (55) and the retro renderer (8). | Roadmap 0.2. |
| L12 | **Accessibility** | The canvas has no text equivalent besides the chat; no keyboard navigation in the Studio beyond the native one. | Alternative scene descriptions (`Room.Description` is already available). |
| L13 | **Feed in `nuget.config`** | Solved on 2026-12-13: the repository restores from the public feed. A package packed only locally needs `--source` or a local `nuget.config`. | — |

| L14 | **Missing translations of hook texts are found only at run time** | `CheckAsync` warns for the texts the story declares (intro, titles, descriptions, names); `g.Say` lines are reported by `Localizer.Missing` while playing (`Localizer.Missing`). | Static extraction of `g.Say("...")` literals (roadmap: translation panel). |
| L15 | **One string per source text** | No plurals, gender or per-language word order beyond `{0}` placeholders; dynamic text built with `&` is not translatable (use `g.Say("... {0} ...", value)`). | Roadmap. |
| L16 | **Only English and Italian are built in** | Another language works (Decision-1 understands the player; texts come from `lang/<code>.bas`) but the engine messages ("Exits:", "You can't go that way."...) stay English until the file adds them with `Lang.Add`. | Add built-in packs, or ship a `lang/<code>.bas` template listing the engine messages. |

| L17 | **Retro frames cost CPU on the server** | The first render of a story decodes the images (about a second); after that a scene change takes 125-400 ms (composition, median cut or greedy choice, dithering), off the circuit's thread. Many simultaneous players multiply it. | Cache the `RetroFrame` per (story, scene state); render ahead for the exits of the room. |
| L18 | **The palette changes between scenes** | Each scene gets its own palette, so a fade between rooms recolours the whole picture (the HD look does not). On real VGA this is what games did, but a smarter shared palette per room would be steadier. | Per-room palette in the story, computed once. |
| L19 | **Not every effect exists in the retro looks** | `rain` is palette cycling on VGA and absent on EGA; `pulse` is a static tint; sprite `Bob` and the scanline/vignette overlay do not apply. | Roadmap: retro polish. |
| L20 | **Screen9 is packaged from the Screen9 repository, unmodified** | `Screen9 1.0.0` was packed into the local feed like QBSharp; the repository has no published package. The retro frames use only its public API (`PCCanvas`, `PngFrame`). | Publish it from Screen9's own pipeline. |
| L21 | **Art quantises unevenly** | Fine detail (lit windows, reflections) disappears at 320×200 and EGA flattens dark scenes; characters in dark rooms can nearly vanish. | Author or retouch sprites for the retro looks; check both looks in the Studio. |

## Platform rooms: known limits

| # | Limit | Note |
|---|---|---|
| P1 | Typed commands in platform rooms use a small rule-based parser (English and Italian), not Decision-1. | `/decide` now exists and could be used. |
| P2 | Saves live only in the browser's local storage: no export, nothing shared between browsers or computers. The menu and the automatic save are not covered by automated tests (engine save/restore is). | Export and import of a save as a file. |
| P3 | Characters and objects are drawn by `room-painter.js`; only two built-in backdrops are images. A game cannot bring its own images, sounds or video. | Load backdrops from the game's `assets`. |
| P4 | The designer canvas is a fixed 960 pixels and scrolls in a narrow window. | |
| P5 | Rewriting a YAML file from the designer loses its comments (untouched files keep them). | |
| P6 | The client is not trimmed, so the first load downloads more than needed. `dotnet publish` has not been tried. | |
| P7 | No touch controls for movement. | Tap walks on the same surface only. |

## Studio: known limits

| # | Limit | Note |
|---|---|---|
| S1 | A game cannot be created and a room cannot be deleted or renamed from the Studio. | Done by hand in the folder. |
| S2 | Code completion offers the scene API (`Story`, `g`) also in the scripts and programs of platform rooms (`Room`). | |
| S3 | No list of missing translations (the old Studio had one in its Play panel). | See the translation panel in the roadmap. |
| S4 | Missing translations are reported only for languages that have a `.bas` file. | A game translated only in YAML gets no warning. |

## Cleanup to do

- The old secrets (`Foundry:ConnectionString`) were removed from user-secrets; the new setup uses
  `QuestSharp:RalfConfigFile`. The API key had appeared in a chat: if you want, **regenerate it** in the Foundry portal.
- **Lost: Ralf's character reference sheets.** Ralf generated eight sheets (`src/QuestSharp/wwwroot/img/reference/*.png`)
  and a legend in `USAGE.md` at about 11:00; the old app folder (including `wwwroot`) was deleted when it became
  `src/QuestSharp.Player`, and `USAGE.md` was then rewritten. The PNGs cannot be recovered; the legend is partly
  recovered in [docs/reference-sheets.md](docs/reference-sheets.md). Regenerate the sheets with Ralf from
  `games/ghost-in-the-grid/assets/sprites/`.
- The sprites `kai_front.png` and `core_open.png` are in the story but unused.
