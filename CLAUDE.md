# Dungeon Keeper–style Prototype — Claude Code Kickoff Brief

## Goal
A minimal, playable 3D prototype proving the core "dig a dungeon" loop from
Dungeon Keeper: the player marks rock tiles for digging, an imp creature
autonomously paths to them, digs them out, and gold tiles yield a resource.
No combat, no room-building, no multiple creatures yet — this is a vertical
slice of the single most important loop.

## Tech stack
- Unity 6.5 (6000.5.x) — install via Unity Hub if not already present
- URP (Universal Render Pipeline), 3D template
- C#, no external packages beyond what ships with Unity 6 (no NavMesh package needed — see below)
- Build target: WebGL, for fast iteration and easy sharing (Vercel/itch.io)

## Core architectural rule
**Build the scene procedurally from code, not by hand in the Editor.**
Grid, tiles, and the imp should be instantiated and wired entirely at
runtime from a single bootstrap script (e.g. `GameBootstrap.cs`) in an
otherwise-empty scene. Avoid hand-placed prefabs with Inspector-wired
references wherever possible — anything that requires clicking in the
Editor Inspector is a manual step a human has to do later, and it's the
main source of friction in AI-assisted Unity development. If a prefab is
genuinely needed (e.g. for the tile mesh), keep its Inspector surface
minimal and set everything else from code.

## Version control
This project lives in a GitHub repo from the start (not a local-only
folder) — needed so changes are diffable/revertable while Claude Code is
working independently. Set up at project init:
1. `.gitignore` — use Unity's official template (ignore `Library/`, `Temp/`,
   `obj/`, `Build/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`)
2. In `Edit → Project Settings → Editor`: set Asset Serialization to
   *Force Text* and Version Control mode to *Visible Meta Files*. Without
   this, scenes/prefabs serialize as binary and are effectively
   unreviewable in diffs/PRs.
3. Git LFS is not needed yet (prototype uses primitives, no real art
   assets) — add it later if/when actual models or textures are imported.
4. Commit in small, reviewable steps rather than one giant commit at the end.

## Scope for this prototype
1. **GridManager**
   - 3D array of tiles, e.g. 20×1×20 (single Y-layer to start — no verticality yet)
   - Tile states: `Rock`, `Dug`, `GoldSeam`
   - Generates the grid at startup from a simple seeded pattern (a few gold
     seam tiles scattered in, rest rock)
   - Exposes `MarkForDigging(x, z)` and `GetTileState(x, z)`

2. **TileDigger**
   - Mouse raycast against the grid plane → highlight hovered tile
   - Click on a `Rock` or `GoldSeam` tile → mark it queued for digging
     (visual: outline or color tint)
   - When an imp finishes digging a tile, flip its state to `Dug` and
     (if it was `GoldSeam`) award gold via a simple `ResourceManager.AddGold(int)`

3. **ImpAI**
   - Simple explicit state machine: `Idle → MoveToTarget → Digging → ReturnToBase → Idle`
   - Custom A* pathfinding over the grid array (4-directional is fine to
     start). Do **not** use Unity's NavMesh — it doesn't handle tiles
     being removed/added at runtime well, and a hand-rolled A* over a
     known grid is simpler and more predictable here anyway.
   - Picks the nearest queued tile, walks to an adjacent walkable tile,
     "digs" for N seconds (simple timer, no animation needed yet), then
     returns to an idle/base point

4. **CameraRig**
   - Fixed ~45° angled camera looking down at the grid
   - WASD or edge-pan to move, scroll wheel to zoom, clamped to grid bounds

5. **ResourceManager**
   - Just an int gold counter + a basic on-screen UI text (Canvas + TextMeshPro)

## Explicitly out of scope (do not build yet)
- Room building, walls, dungeon heart
- Combat, enemies, hero incursions
- Save/load
- Any hand-placed scene content beyond the bootstrap script

## Acceptance criteria
- Press Play in Unity Editor (or open the WebGL build) → grid renders →
  clicking a rock/gold tile queues it → the imp paths to it, digs it out,
  gold tiles increment the counter → imp returns and picks the next queued tile.
- No manual Inspector wiring required to run the scene from a fresh clone
  (aside from opening the one bootstrap scene).
- Produces a working WebGL build in `Builds/WebGL/`.

## Beyond the prototype
The vertical slice above is built, verified in-Editor and as a WebGL build, and merged.
The scope list above is the original brief and is kept as written; what actually shipped has
moved past it in places, recorded here.

Landed since:
- Camera rotation (Q/E) with the sun following the rig.
- Multiple imps sharing one dig queue via per-tile claims in `GridManager`.
- **Rooms and the gold economy.** A `RoomManager` layer on top of terrain: a 3×3 dungeon
  heart placed at bootstrap, player-built treasuries and lairs painted with the mouse and
  paid for out of stored gold, and selling for half back. `RoomCatalog` holds every cost and
  capacity, so balancing is one file.
- **Gold is hauled, not credited.** Mined gold is carried by the imp to a vault tile with
  free space; `ImpAI` gained a `HaulGold` state. An imp with nowhere to bank waits, then
  spills. `ResourceManager` is now a facade over the vaults rather than an int of its own,
  so `AddGold(int)` from the brief no longer exists — use `Bank(cell, amount)`.
- **Lairs.** Creatures claim a lair tile unprompted. Imps do not sleep and never take one:
  sharing the pool meant a crew of six swallowed the first six lairs a player built, and the
  portal then reported no free lair with nine of them on the map.
- **Mined gold falls on the floor, as in the original.** `LooseGold` owns the piles, with
  per-pile claims; `ImpAI` gained a `FetchGold` state that runs *after* digging, so imps clear
  rock first and collect only when they have no dig work left. `AddGold`-style crediting and
  mid-dig hauling are both gone.
- **The portal and its creatures.** A `Portal` room the map places in a sealed cavern, plus
  `CreatureManager` (arrivals, payday, departures) and `CreatureAI` (sleep and wage needs).
  Arrivals are gated on a dug route to the portal and a free lair; unpaid creatures redden
  and walk back out. `CreatureCatalog` holds the balance, mirroring `RoomCatalog`.
- Two renames as their jobs widened: `TileDigger` → `PlayerTools` (dig, build and sell
  tools), `GoldHud` → `GameHud` (gold, tool bar, status line).

Deliberately still simplified: dug floor is owned immediately, with no per-tile claiming
step for the imps — see the design notes in `README.md`.

`GridWalker` owns path following and turning for everything that walks the grid.
`CreatureAI` uses it; `ImpAI` deliberately does not, because its route selection commits a
tile claim in the same step and is easier to read as one piece.

- **Combat and hero raids.** A `HeroGate` room sealed in rock like the portal, `HeroManager`
  (raid clock, roster, loot stolen and recovered) and `HeroAI` (advance, rob a vault tile,
  fight, escape). `Battlefield` + `ICombatant` keep creatures and heroes from referencing each
  other. Heroes steal rather than destroy, so there is still no game-over state.

- **A run you can win or lose.** `DungeonHeart` is an `ICombatant` structure with health;
  `ICombatant.IsStructure` keeps ordinary raiders from attacking buildings. `HeroKind.Lord`
  ignores the vault and besieges the heart, and `HeroManager` sends him after
  `WavesBeforeLord` ordinary raids. `GameDirector` watches for either ending and stops the
  clock.

- **A last stand that scales with the garrison.** Being hit re-engages the attacker, and that
  used to restart the swing clock, so whoever was outnumbered got a free swing per blow taken —
  the Lord's damage output grew with the size of the crowd fighting him and he could clear a
  full roster alone. Dead creatures also went on swinging for the frame before the manager
  cleared them, which is what made the harness's last-stand matrix agree with the old numbers.
  With both fixed, the Lord is tuned against the crowd that actually arrives (1100 health):
  four or five defenders lose the heart, six or seven hold it with losses, ten walk away clean.
- **Wounds close in a lair.** `CreatureCatalog.HealPerSecond`, spent in `CreatureState.Sleeping`
  and nowhere else. A creature under half health goes to bed unprompted. Before this, damage was
  permanent and the garrison was worn down over the knight waves with no way back.

Balance figures worth knowing: a full roster's wages have to stay under what a crew of imps
can mine, and `PayrollBalanceChecks` in the harness asserts it. Keep tunables in the
catalogs and in `MapPlan`, never in a public field of `GameBootstrap`: it would be copied into
`Bootstrap.unity` and the scene would then silently outrank the code.

- **More kinds.** `CreatureKind` gained `Fly` and `Troll`, `HeroKind` gained `Thief`. The
  portal rotates through `CreatureCatalog.All`; ordinary raids alternate knight and thief.
  `HeroCatalog.Entry.FightsBack` is the whole of what makes a thief a different problem.

- **The training room.** `RoomType.TrainingRoom`, `CreatureState.Training`, and levels that
  add 20% health and damage each for 40 gold and 20 seconds, capped at four. Deliberately not
  a wage increase: training is a capital cost, so the payroll balance stays where it was.

Verticality was considered and dropped: doing it properly means `Vector2Int` becoming
`Vector3Int` across every file, and the terrain-elevation version that keeps 2D coordinates
buys visual depth rather than the stacked floors the original has. Not worth either price yet.

- **A face, a hand and a menu.** Everything drawn or heard moved to `Assets/Scripts/View/`, which
  listens to events from the rule classes and is never called by them. `GameBootstrap` builds
  rules first, view second. New rules: `EvilHand` (lift, drop, slap), `Exploration` (fog),
  `Spellbook` (lightning, heal, summon imp), `RunSettings` (seed and difficulty; static, because
  a new run reloads the scene). Portal and gate positions now come from the seed.

- **Stage one of `docs/PLAN.md`** (the game is now called **Grimburrow**; never use the old trademark
  in anything a player sees). New rules: `Jobs` (what a creature does in a room, out of `CreatureAI`),
  `HeroChronicle` + `WavePlanner` (who comes, out of `HeroManager`), `Soul`, `Larder`, `Research`,
  `Workshop`, `Defences`, `GameClock` (the only place that may touch `Time.timeScale`). Eight creature
  kinds, each drawn by a room; seven hero kinds; ten raids and then the High Marshal (`HeroKind.Lord`).
  Older bullets above that mention rotation through the portal's roster, five waves or a 60 s payday
  describe earlier versions.
- **Stage two of `docs/PLAN.md`: saves, maps, events.** The whole run lives in one `GameState`; rule
  classes keep a reference to their part of it and hold nothing of their own that matters. A new field
  that changes play goes there, or it is lost on loading. `Dungeon` wires the rules (game, robots and
  tests all use it), `MapPlan`/`MapCatalog` describe a map, `MapMaker` lays it out, `SaveGame` checks
  what it reads. "Save/load" in the original scope list above is therefore done.
- **Stage three of `docs/PLAN.md`: the campaign.** `Lands` describes twelve lands as `MapPlan`s and
  `Campaign` carries things between them (own PlayerPrefs key, own automatic save slot). A rule that
  differs in one land is a field of `MapPlan`, never a check on `LandId` in a rule class. The commanders
  (`Breaker`, `Huntress`, `Paymaster`, `Lord`) are `HeroKind`s; `HeroCatalog.Commands` tells them apart.
- **Stage four of `docs/PLAN.md`: prison, possession, rival.** `Prison` keeps beaten heroes, `Possession`
  puts the player in a creature, `Rival` is a second keeper on `MapKind.Thrones`. The rival uses the same
  `RoomManager`, `ResourceManager`, `CreatureManager` and `DungeonHeart` as the player, with `RivalData` in
  `GameState`. So there can be two of each: never reach for "the" vault or heart, take the one you are given.
  `Dungeon.Rival` is null on every other map.
- **Stage five of `docs/PLAN.md`: reasons to come back.** `Burdens` change a `MapPlan` before a run,
  `MapPlan.Endless` takes the last raid away, `MapCatalog.Daily` makes a map out of a date, `Records` (own
  PlayerPrefs key) outlives every run, `Annals` listens and never decides anything. A new `Feat` goes at the
  end of the enum: its number is in what players have kept. Changing anything `Daily` or `MapMaker` draws
  from the dice gives everybody a different map that day.
- **Balance is checked by robots.** `RobotPlayer` plays whole maps in the harness. After changing any
  number run `Tools/HeadlessTests/run.ps1`, and `-Robots 3 -Plan <name>` for a closer look.

- **Stage one of `docs/WYPRAWY.md`: outings and ornaments.** `Outings` sends creatures out through the hero gate
  (`CreatureState.SettingOut`, then `Away`), `OutingCatalog` holds every number, `Ornaments` is the shelf and the floor. Allowed only where
  `MapPlan.Outings` says so. A creature that is `IsAway` is still on the roster with its lair and wage, but not on the
  `Battlefield`, not to be grabbed and not to be seen: ask `IsAway` before doing anything to "every creature". Outings have dice of their own, so
  raids and maps stay as they were. `PlayerTool.PlaceOrnament` is not on the tool bar, which has no room left; the shelf in `OutingPages` stands in for it.
- **Stage two of `docs/WYPRAWY.md`: the world answers.** `Surroundings` keeps what robbed places remember (`OutingData.Sites`) and bends a
  finished `WavePlan`; whatever it changes goes into `WavePlan.Twists`, which is also what the panel explains. Change a raid that has been shown only
  through `WavePlan.Copy`, because the HUD compares references. `Errand.Rescue` is not a place: use `OutingCatalog.All` for the five. A `HeroRecord` with
  `HasPast` was a creature of ours, so ask `Models.Of(record)` and not `Models.Of(kind)`. Nothing is ruined and nobody taken where `MapPlan.Gentle`.
- **Stage three of `docs/WYPRAWY.md`: the Fortress.** What a hero is here for is a `HeroOrder` (`HeroOrders.cs`), so a new intention is a
  new order and not another flag in `HeroAI`. `Fortress` runs the castle on `MapKind.Fortress`; its bell is a `DungeonHeart` with `Side.Hero`, and
  `Dungeon.Fortress` is null on every other map. `HeroManager.Heroes` includes the garrison but `HeroCount` does not: raids are counted
  without `IsGuard`. Guards are hidden under fog by `Stagehand.HideUnseen`. `Fugitives` has a PlayerPrefs key of its own.
- **Play report (stage one of `docs/PROBA.md`).** `PlayLog` listens like `Annals` and must never change a run; a check plays one with it and one
  without. `GameBootstrap` makes it, not `Dungeon`, so `Log` and `Logger` are null behind the title. A new tool or room wants a `Mark` and a line in
  `Unused`. Nothing about the player goes in.
- **Sending reports.** `Mailbox` is the only thing that sends, only after a yes, and never from `MapPlan.Gentle` or `Lang.Sweet`, because children
  play there. Whatever the report gains must stay true to the words of `GameMenu.AskToSend`; if it cannot, ask again under a new key. The other end is `Tools/n8n`.
- **Two languages.** Every text a player sees is written `T("English", "polski")` (`Lang.cs`) where it is
  used. Add both at once, and never keep such a text in a `static readonly` field: the language is loaded
  after those are made. Harness checks read the English one.

- **Imps as a last resort.** `DungeonHeart.Besieger` names the hero worth dropping all work for; `ImpAI` then
  goes to `ImpState.Defending`. Imps are still not on the `Battlefield` and cannot be hurt, so keep `Blow` low.
- **Messages.** `GameHud.Say` takes the cell or the body an event is about. Pass it for anything that happens
  somewhere: that is what makes the message stay and lead there.

- **Sugar Kingdom.** `Difficulty.Gentle` is the level without losing: every rule of it hangs on `MapPlan.Gentle`
  (`Challenge.Soften` sets it). `Lang.Sweet` is only the look, and must never decide a rule. A text reworded in English loses its
  entry in `SweetTalk`, which goes by the English words; a check says so. Texts without an entry get their grim words swapped there.
  Candy figures are in `ModelsSweet.cs`; a model without one is recoloured by `Sculpt.Paint`. Use `Sculpt.Ice` for a colour to be left alone.
  Meshes, icons and panels are kept between runs, so whatever caches one needs a `Forget`.

Watch out for:
- `Side.Rival` is hostile to the player and to heroes. Ask `Battlefield` or compare sides; "not a hero" is not "ours".
- What the rival does under fog must not be seen, heard or hovered: check `Exploration` before any effect for it.
- A save of a land only counts while `RunSettings.Counts` says so. Offer no save to the player without it.
- A trait has to be seen in play, not only in its own check: the Siege Master once passed his and still
  never dug in a real run, because the floor was always the cheaper way.
- `ModelKind` lists creatures and heroes in the order of `CreatureKind` and `HeroKind`; `Models.Of` relies
  on it. `RoomType` numbers are used by `DKFloor.shader`. `PlayerTools.Keys` follows `PlayerTool`.
- A thin `Box` in `Sculpt` comes out full of holes when it is thinner than the cell size given to `P`/`Prop`.
- Materials are created at runtime, so nothing references a shader and a build strips any that is
  not in `Assets/Resources`. Load ours from there; never `Shader.Find` a URP one.
- A `Limb` in `Sculpt` is a capsule: a short fat one is a ball. Use a thin `Box` for bands.
- A renderer asset made from code has no `postProcessData`, and post processing then does nothing
  without a word. `ProjectAutoSetup.EnsureLook` assigns it.
- `IsWalkable` is not "not rock": water and lava are open (`IsOpen`), seen and shot over, never walked on.
  Rock can also come back (`Collapse`), so views listen to `TileChanged`, not only to `TileDug`.
- `DungeonLight.Ground` sends terrain to the shaders as room numbers 20 to 22; real rooms stay below that.
- `PlayerTool.BuildBridge` is last in the enum on purpose, after the spells; the tool bar shows it with the rooms.
- Kinds that lack `HealPerSecond` in `CreatureCatalog` go to bed wounded and never get up.

## Workflow
Follow the usual approach: work independently, self-fix compile/runtime
errors, and deliver a version ready to test in-Editor and as a WebGL build.
Flag any Unity-API assumptions that turned out to be wrong along the way.
