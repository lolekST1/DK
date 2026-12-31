# Grimburrow

A dungeon to run from the other side: mark rock for digging, imps dig it out and haul what they
mine to a vault you had to build. Creatures come through a portal for a bed, a meal, a wage and
the room they like best, and earn it by fighting off the heroes who come for your gold. A library
works out what you cannot build yet, a workshop turns out doors and traps, and after ten raids
the High Marshal comes for the heart itself: kill him and the dungeon is yours, lose the heart
and the run is over. A map takes about half an hour, and a campaign strings seven lands together.

The game is inspired by the dungeon management games of the nineties. It uses none of their
names, texts, pictures or sounds. The longer plan is in `docs/PLAN.md` (in Polish).

The published build is at https://lolekst1.github.io/DK/. It comes from the `gh-pages` branch, so merging to
`main` does not change it. The menu shows the version in the bottom right corner: the day and the commit of the build.

## Running it

1. Open the folder in Unity Hub with **Unity 6.5 (6000.5.x)**. First open resolves
   packages and imports assets, which takes a couple of minutes.
2. Open `Assets/Scenes/Bootstrap.unity`.
3. Press Play.

That is the whole setup — there is nothing to drag into an Inspector. The scene holds a
single `GameBootstrap` GameObject; the grid, camera, lighting, imp, input handler and HUD
are all created and wired at runtime in `GameBootstrap.Awake()`.

The game speaks Polish and English. It starts in Polish when the browser or the system does, and
the button on the title screen switches it; the choice is remembered.

### Controls

The game opens on a title screen with a campaign, six single maps and four difficulties; clicking a difficulty
starts the run, and no two maps come out the same. The row below has today's map, the rules of single
maps, the book of deeds, the language and the look. Every tool has a button at the bottom of the screen — click it, or use the key. A price turns red when
the vault cannot cover it.

| Input | Action |
| --- | --- |
| Click a tool button | Select that tool |
| `1` | Dig tool (default). It is also the Hand of Evil: left click lifts a creature or an imp, right click drops it, or slaps it to make it hurry |
| `2` | Build treasury — 50 gold a tile, holds 250 |
| `3` | Build lair — 100 gold a tile, houses one creature |
| `4` | Build hatchery — 60 gold a tile, grows three grubs |
| `5` | Build training room — 120 gold a tile, plus 40 per level taken |
| `6` | Build library — 90 gold a tile, one creature studies per tile |
| `7` | Build workshop — 100 gold a tile, keeps three crates |
| `8` | Build guard post — 40 gold a tile |
| `N` | Build prison — 80 gold a tile, a cell each, with one tile kept for the guard |
| `F` | Possess — walk about as one of your creatures and fight, or as an imp and dig, for 2 gold a second |
| `B` | Build bridge — 40 gold a tile, over water, starting from the bank. It cannot be sold |
| `9` | Sell tool — tears out a room, a door or a trap for half its cost |
| `T` `Y` | Wooden door, iron door — in a corridor, for gold and crates |
| `G` `H` | Spike trap, fire trap — for gold and crates |
| `Z` | Lightning — burns heroes near the spot |
| `X` | Heal — mends creatures near the spot |
| `C` | Rally — creatures drop everything and gather at a banner |
| `V` | Summon imp — each one costs more than the last |
| Outings, top right | Send up to five creatures to raid the world above, once the hero gate is dug open |
| `O`, or click the shelf above the map | Put down an ornament brought home from an outing, one to a click. Right click takes it back |
| Click a dark button | Have the library study that tool next |
| Rest the cursor on anybody | Who they are, what they are doing and what bothers them |
| Click any text, in the candy look | Have it read aloud by the system voice (in Edge by the more natural Zofia, when the text is Polish and there is internet), while the music and sounds go quiet; volume 0 in the pause menu turns it off |
| `Tab` | Speed: one, two, three |
| Left mouse (hold to paint) | Apply the selected tool |
| Right mouse (hold to paint) | Undo it: unmark while digging, sell while building |
| WASD, arrow keys, or screen edge | Pan the camera |
| Q / E (hold) | Swing the camera round, any angle |
| Scroll wheel | Zoom |
| `Esc` / `P` | Back to the dig tool, then the pause menu (save, load, volume, restart, title) |
| `R` | A new map, once the run has ended |
| `F1` | Render and camera stats, for diagnosing a build |

The cursor turns green where the selected room will go and red where it will not; the HUD
status line says why. It shows one thing at a time, the most urgent first: payroll it cannot
meet, then a full vault, then gold waiting on the floor, then what the portal is waiting for.

### The loop

You start with a 3×3 dungeon heart holding 100 gold and 225 of vault space. Mark rock, the
imps dig it. A gold seam does **not** credit a counter: the gold falls where the seam was and
lies there. Imps keep digging as long as there is anything left in the queue, and only turn
porter once they have no rock left to break — with a crew, whoever runs out of digging first
starts collecting while the others carry on. Gold only counts once it is walked into a vault,
so the heart fills up fast and you have to spend your opening 100 gold on a treasury. Piles you
have nowhere to store just stay on the floor until you build one. Build a lair and the portal can
send another creature to fill it; imps do not sleep and never take one.

Imps are no fighters, but when a hero is breaking the heart and there is no creature near to stop it,
or half the heart is gone, they drop their work and go for that hero with their picks.

The portal does not send whoever is next in a list. Each kind comes for a room, and the more of
it there is the more of them it draws: grubs bring Shellbacks, a training room Brutes, a library
Scribes, a workshop Tinkers, a guard post Boneguards and a big treasury a Drakeling. Wraiths come
for the heroes you have already killed. Gnats need only a bed and fill whatever is left. So the
garrison is something you lay out on the floor. Each kind also has another it cannot sleep next
to, and looks for a quieter lair before it loses its temper.

Every creature has a name, one quirk that pulls both ways, and a memory of what it has fought.

A seam of gems never runs out, but it lies in the far corner of the map.

The portal sits in a sealed cavern three quarters of the way across the map. Dig a route to it
and creatures start arriving — but only while a lair is standing empty, so housing is a real
budget, and a lair is also the only place a wound heals. Every creature then bills the vault on
payday. A dungeon that cannot pay watches its creatures redden, and after three missed paydays they walk
back out through the portal. The HUD says what the portal is waiting for and what payroll costs.

### Sugar Kingdom

The easiest level, made for children. Nobody can lose on it: the heart cannot be broken and mends by itself, creatures want no wages,
take no offence and never die (a beaten one goes home to bed and comes back well), raids are few and small, and there are no little
events. It always comes with the candy look: pastel colours, figures out of the pantry, a music box and texts that do not take
themselves seriously. The look can be had on any other level too, with the last button on the title screen; it changes no rule.

## WebGL build

Menu: **Grimburrow → Build WebGL**, which writes to `Builds/WebGL/`.

Headless equivalent:

```bash
Unity -quit -batchmode -nographics -projectPath . \
      -executeMethod DK.EditorTools.BuildWebGL.Build
```

The build is Brotli-compressed and unpacked by its own loader (`decompressionFallback`), so it
still serves from any static host without `Content-Encoding` configuration — including
`python3 -m http.server` inside `Builds/WebGL/`. Data caching is off for the same class of reason: it keeps the data file in
IndexedDB, and a rebuilt player served from the same URL can come back as the previous build,
which looks exactly like a fix that did not work. The startup log line names the build GUID, so
the browser console can always answer which build is on screen.

`Builds/` is gitignored; the build output is an artifact, not source.

## Layout

```
Assets/Scripts/
  GameBootstrap.cs    Starts a run and puts everything seen and heard on top of it
  GameState.cs        The whole run in one plain object: whatever is not in here is not saved
  Dungeon.cs          Wires every rule over one GameState, a new one or one off a save
  SaveGame.cs         GameState to text and back, checked before anybody trusts it
  MapPlan.cs          What makes a map: size, terrain, goal, raids, forbidden rooms, events
  Lands.cs            The twelve lands: plan, texts, ways between them
  Campaign.cs         What is won, who comes along, upgrades and heroes who got away
  Burdens.cs          What a player can take on before a run, as changes to the plan
  Records.cs          Fame, the best of each map, feats and daily maps; outlives every save
  Annals.cs           What will be told about a run, kept as facts and worded when shown
  PlayLog.cs          How a run was played, and the report made out of it
  MapMaker.cs         Lays a plan out from a seed: lakes, lava, granite, things to find
  Discoveries.cs      Hoards, old rooms, prisoners and tombs, sprung when dug into
  Outings.cs          Who is up in the world, for how long and what comes back with them
  Surroundings.cs     What those places remember, and what a raid is like because of it
  OutingCatalog.cs    The five places up there: guard, time, prize, who is good at it
  Ornaments.cs        What was brought home to look at: the shelf and the floor
  Incidents.cs        Things that come up and want an answer within forty seconds
  GridManager.cs      Terrain: tile states, dig queue, per-tile claims
  RoomManager.cs      Rooms on top of terrain: heart, vault gold, lair ownership
  RoomCatalog.cs      Cost / capacity / colour per room type — the whole economy balance
  LooseGold.cs        Gold dropped on the floor: piles, per-pile claims, pickup
  RoomType.cs         Every room there is; the shaders and the map use the numbers
  DungeonHeart.cs     The thing there is to lose: health and destruction
  GameDirector.cs     Watches for the two endings and stops the world
  Battlefield.cs      Combatant roster and "who is near enough to hit"
  HeroManager.cs      Hero gate: raid clock, roster, loot stolen and recovered
  HeroChronicle.cs    Who got away, what they learned, and who is in the next raid
  HeroOrders.cs       What a hero is here for: the vault, the heart, or a post in the castle
  HeroAI.cs           Advancing → Fighting → Escaping, and robbing a vault tile
  HeroCatalog.cs      Health, damage, loot and intent per hero kind
  CreatureManager.cs  Portal roster: arrivals, payday, departures
  CreatureAI.cs       What a creature needs and when it stops: sleep, food, fights, leaving
  Prison.cs           Captives: who is taken, talked round, sold or let out
  Possession.cs       Being one of the creatures: what it costs and when it ends
  Fortress.cs         The castle: its bell, the posts, what they hear and who relieves whom
  Fugitives.cs        Who got away in any run, to be met again in the castle
  Rival.cs            The other keeper: what it digs, builds and hires, and when it attacks
  RivalDigger.cs      Its digger: walks, digs and carries gold home
  Jobs.cs             What it does otherwise: train, study, build crates, stand watch
  Soul.cs             Name, quirk and memories of one creature
  Larder.cs           Grubs per hatchery tile
  Lang.cs             Polish and English, side by side at every text
  SweetTalk.cs        what the candy look says instead
  Speech.cs           Hands a text to the system voice of the browser (Assets/Plugins/WebGL/Speech.jslib)
  Research.cs         What the library knows, and what is locked behind what
  Defences.cs         Doors and traps: price, placing, what they do to heroes
  CreatureCatalog.cs  Wage, fatigue, patience and healing per creature — the creature balance
  Pathfinder.cs       4-directional A* over the tile array
  Tunnel.cs           Cheapest way through rock and floor, for whoever digs their own
  GridWalker.cs       Path following and turning, shared by everything that walks
  ImpAI.cs            Idle → MoveToTarget → Digging → HaulGold → ReturnToBase, one per imp
  EvilHand.cs         What the player is holding, and what a slap or a drop does
  Exploration.cs      Which tiles have been seen
  Spellbook.cs        Lightning, heal, rally, summon imp: price, cooldown, effect
  GameClock.cs        The one place that sets the timescale: speed, pause, end
  RunSettings.cs      Map, seed, difficulty or loaded save, kept across the reload that starts a run
  PlayerTools.cs      Mouse picking and the tools
  CameraRig.cs        45° rig: pan, zoom, free rotation, clamped to the grid
  ResourceManager.cs  Economy facade over the vaults: spend, bank, lifetime tallies
  GameHud.cs          Runtime-built Canvas: purse, tool bar, map, status line, messages
  TileState.cs        Rock / Dug / GoldSeam / GemSeam / Water / Lava / Granite
Assets/Scripts/View/  Everything seen and heard. Reads the rules above, never the reverse
  RockView.cs         The rock as a few dozen chunk meshes, rebuilt where somebody dug
  DungeonLight.cs     Map, room and torch-light textures every shader reads; moving lights
  DetailTextures.cs   Stone height, cracks and grain, generated once
  Sculpt.cs           Turns balls, limbs and boxes into one smooth mesh
  Models.cs, ModelsRoster.cs, ModelsCommanders.cs  Every creature, prop and icon, described with Sculpt
  ActorView.cs        A body for an imp, creature or hero: walk, swing, die
  RoomView.cs         Torches, room furniture, gold piles, the portal and the gate
  CastleView.cs       Battlements, colours over the gate and the bell
  OrnamentView.cs, ModelsOrnaments.cs  Ornaments on the floor and the light they give
  DefenceView.cs      Doors that sink for those who live here, traps that go off
  Missile.cs          Arrows and fire in flight
  HandView.cs         The Hand itself
  PossessionView.cs   The view from behind a creature's eyes, and its controls
  Stagehand.cs        Turns game events into sparks, sounds, shakes and health bars
  Fx.cs               Pooled particles
  Soundscape.cs       Every sound and the music, synthesised at startup
  ReadAloud.cs        In the candy look, finds the text that was clicked and has it read out
  GameMenu.cs         Title, pause, save and load, end of run
  SavePages.cs        The save slots, to fill and to load from
  ReportPage.cs       The play report, to read and to copy
  PlayLogger.cs       Tells PlayLog about frames and clicks, and keeps the last report
  Mailbox.cs          Sends the play report to the author once the player has agreed (Assets/Plugins/WebGL/Mailbox.jslib)
  Clipboard.cs        Copies a text, or puts it up to be copied by hand (Assets/Plugins/WebGL/Clipboard.jslib)
  CampaignPages.cs    Map of the world and the page of spoils
  RecordsPages.cs     Rules of a run, today's map, the book of deeds, fame and chronicle at the end
  Parchment.cs        The parchment the map of the world is drawn on
  Autosave.cs         Writes the run down every two minutes and when the player looks away
  OutingPages.cs      The window for outings, the word from the road and the shelf of ornaments
  IncidentPanel.cs    The question an event asks, its answers and the clock
  Tutorial.cs         Advice on the first map, one step at a time
  MiniMap.cs, Icons.cs, UiKit.cs
Assets/Resources/     Shaders and the two fonts (SIL Open Font License)
Assets/WebGLTemplates/DK/  The page around the WebGL build
Assets/Editor/
  ProjectAutoSetup.cs Text serialization, URP asset, scene in build settings
  BuildWebGL.cs       WebGL build entry point
Assets/Settings/      URP pipeline and renderer assets, created on first Editor load
Tools/HeadlessTests/  Unity-free checks of the rules, and robots that play whole maps
```

### Training

A creature with a bed, no raid to answer and a training room to stand in will train in it: 20
seconds and 40 gold a level, four levels, each worth 20% more health and damage. A creature at
the cap hits about twice as hard as one that arrived yesterday.

Levels do **not** raise wages. Training is a capital cost, paid once, because a creature that
grew more expensive to keep every time it improved would make the room a trap rather than a
choice — and the payroll balance the dungeon was built around would move under the player's
feet. It is the only thing in the game that turns gold into a stronger garrison rather than a
larger one.

### Raids

A hero gate sits sealed in the opposite corner from the portal. Dig through to it and raids
start after a grace period, alternating between two problems. A **knight** walks in, makes for
the nearest vault tile with gold on it, takes what it can carry and fights whatever meets him.
A **thief** is quicker than anything you can house except a Gnat, carries far more, and will not
turn and fight even when hit — it has to be cut off rather than answered. A dungeon that only
solves one of them loses to the other.

Creatures answer a raid from anywhere in the dungeon, breaking off whatever they were doing and
waking up for it if they were asleep. One Shellback loses to a knight but leaves it under half
health, so the second one there finishes it. Kill a knight before it reaches the gate and the
loot falls on the floor for the imps to carry home; let it out and the gold is gone.

The first two raids teach one of those each. After that they come as companies: archers have to be
reached, a priest has to die first, a wizard punishes a crowd, and a sapper takes traps apart and
walks through doors. The faces over the map show who is next once the scouts have seen them.

Heroes remember. Whoever gets out comes back stronger and armed against the kind of creature that
hurt them most, so a garrison of one kind gets worse at its job with every survivor. Gold carried
home is talked about, and every 200 brings another thief along.

After ten raids comes the **High Marshal** with a bodyguard. He walks past the vault and swings at
the heart. Kill him and you have won; let the heart fall and the run ends there. The HUD counts
his health down while he is on the map.

### Maps

`MapCatalog` describes six, and nothing about a map is written anywhere else:

| Map | Size | What is different |
| --- | --- | --- |
| The Hollow | 32×32 | Plain rock, the place to learn |
| The Drowned Halls | 48×48 | Lakes: a moat until somebody bridges it |
| The Miser's Dig | 40×40 | No workshop or guard post; 3000 gold in the vault also wins, and after six minutes the heroes dig their own way in |
| Cinder Deep | 64×64 | Lava, granite ridges, the longest walks |
| Two Thrones | 60×60 | Another keeper in the opposite corner; the first heart to break loses |
| The Fortress | 64×64 | The heroes are at home in a castle; break its bell |

Water and lava stop everybody but not arrows or fire, so a tower across a lake is a good idea.
Granite cannot be dug. A fire trap beside lava needs no crates. Digging into a hidden chamber
finds a hoard, an old room that is yours from then on, a prisoner who joins you, or a tomb with
gold and guards in it. Before the first raid a tomb has only the gold.

### Reasons to come back

**Without end.** The rules page of the title screen turns off the last raid. Every fifth raid then
has a commander at its head, companies go on growing after the tenth until ten heroes come at once, everybody in them
grows stronger with each raid, and past the tenth every other raid goes for the heart instead of the gold.
There is no winning it; what counts is how many raids the heart outlives. Two Thrones and the Fortress are left out,
because somebody has to fall there.

**Burdens.** Six of them, each a change to the `MapPlan` and nothing else, each worth more fame: no
torches, commanders ahead of their time, greedy creatures, barren rock, raids that come faster, no
library. They work with or without an end, but not in the campaign, whose lands have rules of their own.

**Today's map.** `MapCatalog.Daily` works the map, the seed and two burdens out of the date in UTC, so
everybody digs in the same rock without a server. It can be tried as often as you like and the best
try of the day counts.

**The book of deeds.** `Records` keeps the best run of every map, thirteen feats and the daily maps, in
the browser and apart from the saves. Fame is 40 for a raid lived through, 10 for a hero beaten, 30 for
a chamber opened and 500 for a win, times the difficulty and the burdens. It is entered when a run
ends, so leaving one early leaves no trace.

**The chronicle.** `Annals` listens to the rules and writes down what is worth telling: the first hero
slain, a veteran who came back once too often, a creature lost, a heart that nearly broke. The nine
best lines are shown when the run is over. A commander who falls leaves a banner beside the heart.

**Music.** A lute while nothing is happening, drums when raiders are in the dungeon, horns over them when
it is the heart they are after. Four loops of the same length, started together, so they stay in step.
It can be switched off on its own in the pause menu.

### Play report

For whoever wants to know where a player got lost. `PlayLog` writes down when each tool was first used, the steps of
the guidance, raids and losses, spells of thirty seconds without a click, the gold of every minute, who broke the heart
and how long the frames took. The end screen and the pause menu show it as plain text with a button that copies it, and the
title screen has the one of the last run. Nothing in it is about the player.

The first time the game is opened it asks whether these reports may go to the author. Until somebody says yes nothing is
sent, and the answer can be changed on the page of the report. A report goes out when the run ends, when the tab is hidden or closed
and when another run begins,
under a random number that is new every time a run is started or loaded. Nothing is ever sent from the Sugar Kingdom, neither its level nor its look.
`Tools/n8n/grimburrow-raport.json` is the n8n workflow that takes them in: it checks what came, keeps at most 300 a day
and puts one row for each run in a data table. `node Tools/n8n/check.mjs` tests what it lets in. Served from localhost, the game
posts to `/report` there instead.

`run.ps1 -Robots 1 -Plan balanced -Minutes` prints the same report for a robot.

### Prison

A hero beaten while a cell stands free is taken instead of killed. A creature sent to guard the
cells talks captives round, and one who gives in works for you from then on, as long as a lair is
free. Or the sell tool sends a captive home for gold, and that hero comes back with a later raid.
Commanders cannot be held.

### In a creature's skin

`F` and a click puts you behind a creature's eyes: `WASD` to walk, the mouse to look and strike,
`Esc` to come back. Its blows land half as hard again, it costs gold by the second, and nobody
gives orders in the meantime.

### What you are told

The corner under the menu always says what wins the map and how far it has got. News collects at the
top of the screen: a message about something that happened somewhere stays for a minute, or until you
click it, and the click takes the camera there. It never leads into the dark.

### The other keeper

On Two Thrones a rival starts with the same heart, the same portal distance and the same prices.
`Rival.cs` runs on the very classes the player does, so every coin it spends was dug out and
carried by one of its diggers, and a check counts them. It keeps to its own half until a truce runs
out, then tunnels over, gathers and marches. An attack leaves its own dungeon thinly held, which is
the time to strike back. It knows where your heart is; that is the one thing it is told. Difficulty
changes the length of the truce and the size of its garrison.

### The Fortress

A castle stands on the keeper's map, with a bell for a heart and up to twelve defenders. There are three ways in: the
gate, which is near and where most of them stand, a few weak spots in the granite wall, and a flooded hall
that wants a bridge. Five tiles dug in quick succession near the walls bring a patrol to look, so whoever digs slowly is not
heard, and a bridge never is. Each blow at the bell calls everybody to it. While nobody of yours is inside, an
empty post is taken again every eighty seconds. A rally costs nothing here. Sorties go for your heart, and after ten
minutes they come whether you have dug your way to the castle or not.

The first posts go to heroes who got away from you in earlier runs, campaign included. `Fugitives.cs` keeps their
names in the browser, apart from any save.

### Events

Now and then something wants an answer, and forty seconds later it settles itself with the last,
free option: a merchant with crates or a scroll, a hero who offers to stay at home and may be
lying, a corridor about to come down, a creature looking for work. A cave-in can close a road
behind raiders; those with no way out go for the heart, and the ones outside dig through.

### Outings

Once the hero gate is dug open, creatures can go through it the other way. Three of five places up there
are on offer at a time and change with every raid: a farm, a convoy, a forge, a chapel and a watchtower,
each with its own prize and its own idea of who is good at it. Before anybody sets out the window says
whether it is easy, risky or madness, and it means it: nobody dies on an easy one. Whoever is up there keeps
their lair and their wage but does not defend, work or train, so the price is a thinner garrison. On the
long ones they ask halfway whether to go on. The prize falls on the floor by the gate and imps carry it in.
The watchtower gives the names in the next two raids.

The world remembers being robbed. A place taken for all it had lies in ruins for three raids, which are
different because of it, and stands again with a stronger guard. Without the farm the next raid is one hero short, but somebody
of the family comes with a grudge. Without the convoy heroes carry off half as much. Without the forge they
strike weaker and send sappers. Without the chapel no priest comes, and the next raid goes for the heart. Without
the watchtower they come late, and early once it is rebuilt. The panel of the next raid says what is different and why.

A creature beaten up there may be taken alive instead of killed. Then its cell is one of the places on offer, and if
nobody opens it within three raids the creature comes back with a raid, on the other side.

The first whole trip to each place brings an ornament as well, and later ones do now and then. Ornaments cost nothing, give nothing, and stand on
any floor of yours that has no room on it. On the easiest level every trip is safe and always brings one.
There nothing is ruined and nobody is taken. Two Thrones, the Fortress and today's map have no outings, and in the campaign neither have
The First Dig, The Besieged Hall and The Silent Portal.

### Campaign

Twelve lands on a map of the world, seven of them on any one way through. Every land brings one new
thing, changes one rule and has a goal of its own, so what won the last one does not win the next:
no gold in the rock, no torches, a siege from the first minute, a heart that has to be carried to
another chamber, no portal at all. After most of the raids a land has to give come storms, which
ignore the gold and go for the heart.

Four of the lands are held by a commander. The Siege Master digs his own way and stops at granite
and water, the Pale Huntress leaps away from whoever gets close unless she is hemmed in, the Crown
Paymaster buys creatures that are greedy, angry or unpaid, and the High Marshal walks straight at
the heart. All of them are in the last land.

A land that is won lets one creature come along, with its name, level and memories, and gives one
lasting upgrade out of three. Heroes who got away turn up again further on. A land that is lost can
be tried again from the same place. `Lands.cs` holds the lands and `Campaign.cs` what is carried
between them.

### Saving

A run is saved every two minutes of play, when the window loses focus and on the way to the title
screen, and by hand from the pause menu. There are five slots to save in by hand and two automatic ones, one for single
maps and one for the campaign, in the browser's own storage. That holds one megabyte in all, so saves are packed. The automatic one goes when the run ends. A save made in the middle of a raid loads
into exactly the same state, and `StageTwoChecks` plays both on for ninety seconds to prove it.

### Robots

`Tools/HeadlessTests/run.ps1` runs the checks and then lets a robot play whole maps with several
plans. A dungeon that does nothing has to lose, so does a crowd with nothing behind it, and at
least two of three sensible plans have to win. `-Robots 3 -Plan turtle` plays one plan on three maps
and prints how it went; add `-Merciless` for the hard setting. `-Land GraniteMarch` plays one land,
`-Map Thrones` plays against the other keeper, `-War` runs only the checks of that keeper,
`-Siege gate`, `tunnel`, `water`, `rush` or `idle` only one way of dealing with the castle, `-Outings` only those of the outings, `-Balance` only what outings are worth,
and `-Campaign 0` and `-Campaign 1` play the whole campaign, one side of every fork each, with `-Trips` going on outings.
`-Plan Farm` (or any other place) plays somebody who robs that one place and nothing else.
`-Endless` takes the last raid away and `-Under "Dark,Greed"` adds burdens.

Wounds only close in a lair. A creature that comes out of a fight badly hurt goes to bed
unprompted and sleeps itself whole, which is what the quiet between raids is for — and a
dungeon with no lairs keeps every scratch it takes until the High Marshal arrives to collect.

## Design notes

**Everything procedural.** No prefabs, no Inspector references, and nothing serialized on the
component either. Grid size, seed, gold density, wave timings and the rest live in `MapPlan` and
the catalogues, so the code is the only copy. They used to be
ordinary public fields, which Unity writes into the scene asset the first time it is saved —
after which the scene silently wins, and changing a default in code leaves a clone running the
old number with nothing on screen to explain it. Every other balance figure here already lived
in code; these now do too.

**A crew, not a worker.** `GameBootstrap.ImpCount` imps share one dig queue. Each claims a
tile in `GridManager` before walking to it and releases the claim when it finishes or the
player cancels the mark, so imps split the work instead of all converging on whichever tile
happens to be nearest. Each also gets its own home tile, so idle imps stand side by side.

**Rooms are a layer, not a tile state.** `GridManager` owns terrain and `RoomManager` owns
what has been built on top of it. A room only ever exists on a tile that is already `Dug`, and
dug tiles never revert, so the two layers never have to reconcile — no shared state, no
ordering rules between them.

**Gold is a place, not a number.** Mined gold sits on specific vault tiles with a per-tile
ceiling, and an imp has to walk it there. That is what makes the treasury a real decision
rather than a cosmetic room, and it is why `ResourceManager` is a facade over `RoomManager`
instead of holding an int of its own — there is only one copy of the number.

**Digging beats carrying.** Mined gold drops where the seam was and stays there; collecting it
is what an imp does when it has nothing left to dig. An imp that broke off mid-queue to run each
nugget to the vault spent most of its time walking, and clearing rock is what the player
actually asked for. It also gives a crew a natural division of labour for free: the imp that
runs out of reachable dig work becomes the porter while the rest keep breaking rock. Piles are
claimed one imp at a time, the same way dig targets are, so one spill does not drag the whole
crew across the map.

**Dropped is not destroyed.** Gold you have nowhere to store is not deleted, it is left on the
floor where you can see it, and it goes into the vault the moment you build one. Deleting it
would have made a full vault a silent, permanent tax on a mistake the player can already see
and fix.

**A full vault must not look like a bug.** An imp that cannot bank its load drifts home and
keeps asking, then dumps the gold and goes back to work. Freezing the crew until the player
notices would be the more "correct" simulation and the worse game: a stalled imp is
indistinguishable from a broken one, while spilled gold is a cost you can see in the HUD and
fix. How long it asks depends on why it failed — eight seconds when the vault has space it
could not reach, since that can change, but only a second and a half when every tile is
genuinely full, because nothing will change by standing still. Half a crew parked holding gold
is the exact thing this note is trying to avoid.

**Land you dug is land you own.** The original game makes imps claim floor tile by tile before
you can build on it. Here every dug tile is immediately yours. That drops a whole AI state and
a second ownership overlay for something the prototype does not yet use — worth revisiting if
enemy keepers ever turn up, because contested ground is the only thing claiming is really for.

**Creatures cost first and pay later.** Each wants a bed, a meal and a wage before it does
anything, and what it does depends on the rooms: with no library a Scribe is a mouth to feed.
Arrivals are gated on a dug route to the portal and on a free lair, so every creature is something
the dungeon earned and then has to keep affording.

**Work is not a state of the creature.** `CreatureAI` knows how to walk to a room, stand in it and
stop for heroes, food and sleep. What happens there is a `Job`. A new kind of work is a new one of
those, and the creature never hears about it.

**Everything has somebody it does not work on.** A thief picks a wooden lock, a sapper takes traps
apart, a wizard makes a crowd the wrong answer. There is one library and a list longer than a map
has time for, so what to read first is a real question.

**Lairs are for creatures only.** They used to be shared with the imps, on the theory that
housing should be a budget spent between faster digging and more tenants. In practice a crew of
six silently ate the first six lairs a player built, the portal reported "no free lair" with
nine of them standing there, and nothing on screen connected the two. A lair now means one more
creature, which is what building one looks like it should do.

**Being outnumbered has to be bad for whoever is in the middle.** Taking a hit re-engages
whoever landed it, so that a creature jumped from behind turns round. That used to restart the
attacker's swing clock too, which handed the one in the middle a free swing for every blow
taken: a Lord with five creatures on him swung six times his catalogued rate, and the more
defenders a keeper housed, the faster he killed them. Switching targets inside a fight now
carries the clock over; only stepping into a fight restarts it. Dead creatures also kept
swinging until the manager cleared the body a frame later — long enough not to matter in play,
but every last-stand figure in the test harness had been measured against defenders that fought
on after they died, which is why the first Lord read as unbeatable and tested as trivial.

**Wounds close in a lair, and nowhere else.** Nothing healed before, so damage was permanent
and a garrison was ground down over the raids with no way back — the last stand was
fought by whatever was left rather than by what the player had paid for. A creature below half
health now goes to bed unprompted and sleeps until it is whole. It is the lair's second job,
and it gives the gap between raids something to be for.

**Anger is slow on purpose.** Homelessness takes two minutes to drive a creature out, and
payroll takes three missed paydays. Both are long enough to notice the HUD warning and dig
your way out of trouble — a creature that vanished the moment the vault ran dry would read as
a bug rather than as a consequence.

**The heart is a structure, not a fighter.** It sits on the battlefield like anything else, but
it never moves and never swings back, and enemy searches skip structures unless asked. That is
what keeps a knight from stopping to hack at the masonry while the vault stands open, and it
means the Lord is a different problem rather than a knight with more health — one line of
intent in the catalog, no special case in the AI.

**Digging is what invites the raids in.** The hero gate has to be dug through to before
anything comes out of it, exactly like the portal. That makes expanding a decision rather than
a chore: the map is not a safe box you empty at your own pace, and the two things worth digging
towards pull in opposite directions.

**Every creature answers every raid.** There is no way for the player to order a creature into
battle, so a defender that ignores a hero on the far side of the dungeon simply does not
defend. The alert range is wider than any prototype map, and looking for a fight happens ahead
of the pacing that keeps idle creatures from re-planning every frame — a second of "I will get
to it" reads as creatures standing about while the vault is robbed. The per-kind range stays in
the catalog for the day a lazier creature wants one.

**Heroes steal instead of destroying.** A raid that reached the heart could have ended the run,
which for a prototype means writing a game-over screen and a restart before the combat itself
is worth playing. Loot is a loss you read straight off the gold counter, it is recoverable if
you kill the thief in time, and it needs no new UI at all.

**The run ends by stopping the clock.** `GameDirector` sets the timescale to zero and puts the
result in the status line. Disabling every AI in the scene would have been the tidier-sounding
option and would silently miss whatever gets added next; a frozen dungeon behind the verdict is
also the right picture of what just happened.

**Restarting is a scene reload.** Everything — managers, rooms, creatures, materials — is built
in `GameBootstrap.Awake`, so there is no state to unwind by hand and nothing to keep in step
with what gets added later. `R` puts the timescale back and reloads. The HUD runs on unscaled
time so it keeps refreshing while the world is stopped.

**Neither side knows the other exists.** `CreatureAI` and `HeroAI` never reference each other —
they ask `Battlefield` for the nearest enemy and get an `ICombatant` back. One place decides
who can see and reach whom, and adding a third faction would not touch either class. Imps are
deliberately not on the roster: a workforce that could be killed needs a replacement policy the
prototype does not have.

**No NavMesh.** Tiles appear and vanish at runtime, which NavMesh handles poorly. A
hand-rolled A* over the array we already own is simpler, faster and predictable. It reuses
its scratch buffers, so pathfinding does not allocate per search.

**The tool bar is buttons, not a legend.** It used to be a line of text naming the hotkeys,
which meant that building — the half of the game the dig loop pays for — was invisible to
anyone who had not read this file. The buttons carry their own cost and dim when you cannot
afford them, so the economy is legible without a manual. `PlayerTools` asks the HUD whether the
pointer is over one before it picks or paints, so a click on a button never also paints the
tile behind it, and every HUD text line is `raycastTarget = false` so the full-width labels do
not swallow clicks aimed at the map.

**The build has to be told what the Editor assumes.** A URP asset is created with
multisampling off and fifty metres of shadow distance. The Game view hides both — it is usually
looking at part of the dungeon from close up — and a build does not: block edges crawl, and
everything past the shadow distance lights differently from everything inside it. Both are set
explicitly, and across *every* quality level rather than the active one, because
`QualitySettings` writes to whichever level is current and a player build uses the level
configured for its platform, not the one the Editor happens to be sitting on. The camera's
framing scales with the grid too, and starts far enough out to hold all of it.

**No colliders.** Mouse picking is two maths-plane raycasts — one at the top of the blocks,
one at floor level — so there is not a single collider in the scene.

**The rock is one surface.** A thousand cubes became a few dozen chunk meshes with bevelled,
uneven walls. Digging rebuilds only the chunks around the tile.

**Torch light is baked, by the game, as it runs.** `DungeonLight` floods light out from every
torch across the tile grid into a small texture, and the shaders read brightness from it and
direction from its slope. Any number of torches costs the same single texture read, which is
what makes them affordable in a browser. Only a handful of lights that move or flash are real.

**One shadow-casting light, one cascade.** An earlier version dropped cast shadows because the
far half of the map came out dark in builds. The shadow distance now covers everything the
camera can see and the shaders carry no cascade variants, so there is no edge to fall off.

**The view knows the rules; the rules do not know the view.** Rule classes raise events and
`View/` listens. That is also what lets the headless checks run without stubbing any graphics.

`GameBootstrap` logs the seed, difficulty, graphics API and canvas size at startup, and `F1`
shows size, frame rate, camera distance, standing blocks, bodies and seed on screen, where they
travel in a screenshot.

**URP only, shaders from Resources.** `ProjectAutoSetup` creates and tunes the URP asset on
first load. Materials are made at runtime, so nothing references a shader and a build would strip
them; `Assets/Resources/Shaders` is always included, and loading from there means the build
carries these four and not every variant of `URP/Lit`.

**TextMeshPro only.** Its Essential Resources are committed, so there is no fallback.

## Headless smoke test

Unity is not needed to check the game logic:

```bash
pwsh -NoProfile -File Tools/HeadlessTests/run.ps1
```

PowerShell 7 carries the C# compiler, so nothing else has to be installed.
`Tools/HeadlessTests/run.sh` calls the same script.

Every run is meant to be identical: the simulation takes its randomness from the map seed and
from spawn order, never from object hash codes, so a timing assertion is a measurement rather
than a coin toss.

It compiles the rule classes against stub Unity types (the view is left to Unity itself), then runs the real `GridManager`,
`RoomManager`, `Pathfinder` and `ImpAI` through the whole loop:

- **Terrain and pathing** — generation determinism, marking rules, A* shortest paths and
  failure cases, and an unreachable mark not wedging the state machine.
- **Rooms** — the heart's 3×3 footprint and starting capital, every placement rule and its
  refusal message, building charging the player, treasuries draining before the heart reserve,
  per-tile deposit ceilings, and selling returning both the stored gold and half the cost.
- **The haul** — a corridor dug to a gold seam and the load carried back into a vault, with
  the banked total checked to the gold piece.
- **Spilled gold** — a mined seam leaves exactly one pile of the right size on the tile it came
  out of, nobody fetches it while there is nowhere to put it, and once the vault has room an imp
  carries it in. Claims are checked directly: two imps cannot hold the same pile, releasing
  hands it over, and an empty tile cannot be claimed at all.
- **Payroll balance** — the one balance figure that can be checked rather than eyeballed. A
  crew of six digs for two simulated minutes, and what they bank has to beat the wage bill for
  a full house over the same stretch with room to spare. Priced on the portal's rotation, since
  that is what decides the bill. It caught the troll's first wage, which a full roster could
  not have paid.
- **Training** — a creature arrives at exactly its catalog numbers, goes and trains, the level
  is charged to the vault, the numbers go up, it stops at the cap and stays there, and a
  dungeon with no gold trains nobody and does not leave a creature standing in the room
  waiting. The first version of this test was simply underfunded — the heart holds 225 and the
  room plus four levels does not fit in that — which the game refused correctly.
- **Rosters** — every catalog entry is complete, a fly and a troll are genuinely different
  things rather than two of the same, the portal sends every kind before repeating one, and a
  thief neither seeks a fight nor turns for one when hit.
- **The last stand** — the fight the whole economy pays for, measured rather than reasoned
  about. Four to nine defenders, bunched at the heart or ringed twelve tiles out, with and
  without three knights still inside, plus what a single beetle is worth fed to him alone. Four
  have to lose the heart and seven have to hold it, which is the threshold the Lord's health is
  set to.
- **Swarms** — five creatures on one hero, arriving out of step so each is a separate attacker.
  His swing rate has to stay inside his catalogued interval however many are hitting him, and
  the crowd has to be winning the exchange.
- **Mending** — a creature down to its last few points goes to its lair without waiting to get
  tired, sleeps itself whole, and gets up again; one with nowhere to sleep stays hurt.
- **The endings** — a knight robs the place and leaves the heart untouched, while the Lord
  walks past the vault, takes nothing, and brings the heart down in about forty seconds, which
  loses the run. Kill him instead and it is won. The structure rule is checked directly: a
  knight looking for a fight does not find a building, but whoever asks for one does.
- **Defending** — a creature answers a raid from right across the map, and one already walking
  to its lair turns round for it.
- **Duels** — one creature against one hero, which is what a raid really looks like. Checks the
  swing cadence as well as the outcome: three seconds of fighting is three swings each, a
  one-on-one takes seconds rather than frames, and two beetles arriving one after the other
  kill a knight.
- **Raids** — nothing comes through a gate still sealed in rock, digging through opens it, and
  a hero walks in on the clock. Then the three ways a raid can end: robbed and killed while
  carrying, so the loot lands on the floor and is counted as recovered; met by four defenders
  and put down; or unopposed, out through the gate, with the vault lighter by exactly what it
  carried.
- **Digging first** — with a whole map queued and vault space to spare, no imp spends a single
  frame carrying gold while there is still rock queued to break. Once the queue is empty the
  same crew collects the floor, and stops only when the vault is full rather than giving up.
- **Solid ground** — a crew of four clears a fully marked map while every imp is checked, on
  every simulated frame, to be standing on dug-out floor. Paths are only ever walked from the
  cell the imp is standing in, and this is what proves it. It also times the run against a
  full vault, so an imp that sits out its patience instead of digging shows up as a regression.
- **The portal** — nothing arrives through a portal still sealed in rock, nothing arrives with
  no free lair, and a creature walks in once a corridor and a lair both exist. It then moves
  into that lair unprompted.
- **Payroll** — a paid creature holds no grudge and the vault is lighter by its wage; three
  missed paydays send it back out through the portal, off the roster, and free its lair for
  whoever comes next.
- **A full vault** — digging continues, the load is dumped after the patience window, the
  spill is recorded, and banking resumes normally once a treasury exists.
- **Lairs** — imps moving in unprompted, never sharing a tile, being evicted when their lair
  is sold, and clearing the same run of rock faster than an imp with nowhere to sleep.
- **A crew** — claims never shared, every queued tile still dug, three imps beating one, and
  the crew's banked gold matching what it mined.

This covers logic only. Rendering, input, and the WebGL build still need the Editor.

`StageFiveChecks` covers runs without end, burdens, the daily map, the chronicle and the records: that
every burden changes something, that thirty raids do not end a run and a good player still loses it, that
a date always gives the same map, and that a torn book of records is replaced rather than trusted.

`OutingChecks` covers outings and ornaments: that a save made on the road plays on into the same state, that
nobody dies where the forecast said it was easy, and that a robot who goes out with some sense wins as often as one who stays at
home, while one who sends everybody all the time loses several times more creatures and, on the hardest level, the heart too.
`SurroundingChecks` robs every place in turn and looks at the raid that follows, leaves a creature in its cell and gets one out.

`FortressChecks` covers the castle: that every way in is there on every seed, that noise brings a patrol, that a siege goes on
where it was saved, and that robots win by each of the three ways on at least two maps of three, while one who
sends everybody through the gate at once loses, and so does one who only waits.

## Out of scope for this prototype

Stacked floors, network play and a map editor. `docs/PLAN.md` says why.
