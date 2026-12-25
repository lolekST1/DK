// The rules that came with the long game: jobs, food, research, parts, doors, traps, companies of
// heroes, and everybody's memory of everybody else.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void StageOneChecks()
    {
        GemChecks();
        FoodChecks();
        ResearchChecks();
        WorkshopChecks();
        JobChecks();
        FeudChecks();
        DoorChecks();
        TrapChecks();
        CompanyChecks();
        MemoryChecks();
        ClockChecks();
        LanguageChecks();
    }

    static void LanguageChecks()
    {
        string Raids(int n) => Lang.Plural(n, "najazd", "najazdy", "najazdów");
        Check(Raids(1) == "najazd" && Raids(3) == "najazdy" && Raids(5) == "najazdów" && Raids(12) == "najazdów" &&
              Raids(21) == "najazdów" && Raids(22) == "najazdy", "Polish nouns follow their number");

        var english = new HeroChronicle(7);
        var names = new List<string>();
        for (int i = 0; i < 60; i++) names.Add(english.Recruit(HeroKind.Knight).Name);

        Lang.Polish = true;
        try
        {
            var polish = new HeroChronicle(7);
            bool women = false, men = false, same = true;
            for (int i = 0; i < 60; i++)
            {
                var hero = polish.Recruit(HeroKind.Knight);
                women |= hero.Female;
                men |= !hero.Female;
                // Berta is Berta in both, so she shows whether the two lists run side by side.
                same &= names[i].StartsWith("Berta") == hero.Name.StartsWith("Berta");
            }
            Check(same, "a seed sends the same company in both languages");
            Check(women && men, "Polish heroes are men and women");
            Check(CreatureCatalog.NameOf(CreatureKind.Scribe) == "Skryba" && HeroCatalog.NameOf(HeroKind.Knight) == "Rycerz" &&
                  RoomCatalog.NameOf(RoomType.Lair) == "Legowisko", "names are read in the language chosen, not kept");
            var foe = new HeroRecord { Name = "Berta z Młyna", Grudge = CreatureKind.Scribe };
            Check(foe.Epithet == "Berta z Młyna, postrach skrybów", $"a grudge reads as Polish (got: {foe.Epithet})");
        }
        finally { Lang.Polish = false; }
    }

    /// <summary>Tiles of a room wherever there is floor for them, whatever they cost.</summary>
    static List<Vector2Int> Furnish(World world, RoomType type, int tiles)
    {
        var built = new List<Vector2Int>();
        for (int x = 0; x < world.Grid.Width && built.Count < tiles; x++)
        for (int z = 0; z < world.Grid.Depth && built.Count < tiles; z++)
        {
            world.Rooms.DepositAnywhere(100000);
            if (world.Rooms.Build(x, z, type)) built.Add(new Vector2Int(x, z));
        }

        Check(built.Count == tiles, $"{tiles} tiles of {type} go up");
        return built;
    }

    static World OpenWorld(string name)
    {
        var world = NewWorld(name, 1337);
        for (int x = 0; x < world.Grid.Width; x++)
        for (int z = 0; z < world.Grid.Depth; z++)
            world.Grid.CarveChamber(new Vector2Int(x, z), 0);
        return world;
    }

    static CreatureAI NewCreature(World world, Battlefield field, CreatureKind kind, Vector2Int cell, JobBoard jobs = null,
                                  Larder larder = null, Defences defences = null, Soul soul = null)
    {
        var creature = new GameObject(kind.ToString()).AddComponent<CreatureAI>();
        creature.Configure(world.Grid, world.Rooms, field, kind, cell, jobs, larder, defences, soul);
        return creature;
    }

    static HeroAI NewHero(World world, Battlefield field, HeroKind kind, Vector2Int cell, Defences defences = null,
                          HeroRecord record = null)
    {
        var hero = new GameObject(kind.ToString()).AddComponent<HeroAI>();
        hero.Configure(world.Grid, world.Rooms, world.Economy, world.Spillage, field, null, kind, cell);
        hero.Enlist(record ?? new HeroRecord { Name = "Nobody", Kind = kind, Stubborn = true }, defences, cell, float.MaxValue, 0f);
        return hero;
    }

    static bool RunAll(float seconds, Func<bool> done, params MonoBehaviour[] who)
    {
        for (float t = 0f; t < seconds; t += 1f / 60f)
        {
            foreach (var one in who) Tick(one, 1f / 60f);
            if (done()) return true;
        }

        return false;
    }

    static void GemChecks()
    {
        var world = NewWorld("Gems", 77);
        var seam = new Vector2Int(13, 10);
        world.Grid.PlaceGems(seam);
        Check(world.Grid.GetTileState(13, 10) == TileState.GemSeam, "a gem seam sits in the rock");
        Check(world.Grid.MarkForDigging(13, 10), "and can be marked like any other");

        var imp = AddImp(world, "GemImp", world.Grid.BaseCell);
        for (int i = 0; i < 60 * 60; i++) Tick(imp, 1f / 60f);

        int dug = world.Spillage.Total + world.Economy.TotalBanked;
        Check(dug >= 60 && dug <= 160, $"an imp takes a steady trickle out of it ({dug} in a minute)");
        Check(world.Grid.GetTileState(13, 10) == TileState.GemSeam, "and it is still there");
    }

    static void FoodChecks()
    {
        var world = OpenWorld("Food");
        var field = new GameObject("FoodField").AddComponent<Battlefield>();
        var larder = new GameObject("Larder").AddComponent<Larder>();
        larder.Configure(world.Rooms);

        var hatchery = Furnish(world, RoomType.Hatchery, 1)[0];
        Furnish(world, RoomType.Lair, 1);
        Check(larder.Grubs == 1, "a hatchery opens with something in it");
        for (int i = 0; i < 600; i++) Tick(larder, 0.1f);
        Check(larder.StockAt(hatchery) == Larder.GrubsPerTile, "and fills up to what a tile holds");

        var beetle = NewCreature(world, field, CreatureKind.Beetle, world.Grid.BaseCell, null, larder);
        Check(RunAll(150f, () => larder.StockAt(hatchery) < Larder.GrubsPerTile, beetle), "a hungry creature finds it");
        Check(beetle.Hunger < 0.1f, "and is fed");

        world.Rooms.Sell(hatchery.x, hatchery.y);
        Check(larder.Grubs == 0, "selling the room takes the food with it");
        RunAll(130f, () => false, beetle);
        Check(beetle.Complaint == "nothing to eat" && beetle.Anger > 0f, "a starving creature says so and gets angry");
        Check(RunAll(300f, () => beetle.State == CreatureState.Leaving, beetle) && beetle.LeaveReason == "nothing to eat",
            "and leaves over it");

        var bones = NewCreature(world, field, CreatureKind.Bones, world.Grid.BaseCell, null, larder);
        RunAll(130f, () => false, bones);
        Check(bones.Hunger == 0f, "the dead do not eat");
    }

    static void ResearchChecks()
    {
        var world = OpenWorld("Research");
        var research = new Research();
        world.Rooms.Vetoes.Add(research.Veto);
        world.Rooms.DepositAnywhere(1000);

        Check(!world.Rooms.CanBuild(3, 3, RoomType.Workshop, out string why) && why.Contains("library"),
            "a workshop has to be worked out first");
        Check(world.Rooms.CanBuild(3, 3, RoomType.Library, out _), "a library does not");

        research.Study(20f);
        Check(research.Choose(Topic.Workshop), "the player can change the subject");
        research.Study(Research.CostOf(Topic.Workshop));
        Check(research.Knows(Topic.Workshop) && world.Rooms.CanBuild(3, 3, RoomType.Workshop, out _), "and then it can be built");
        Check(research.Current == Topic.TrainingRoom && research.Progress(Topic.TrainingRoom) > 0.3f,
            "what was read before is not lost");

        for (int i = 0; i < 100; i++) research.Study(10f);
        Check(research.Complete, "left alone, a library gets through everything");
    }

    static void WorkshopChecks()
    {
        var world = OpenWorld("Workshop");
        var workshop = new Workshop(world.Rooms);
        workshop.Craft(1000f);
        Check(workshop.Parts == 0, "no workshop, no parts");

        Furnish(world, RoomType.Workshop, 1);
        for (int i = 0; i < 100; i++) workshop.Craft(Workshop.SecondsPerPart);
        Check(workshop.Parts == Workshop.PartsPerTile && workshop.IsFull, "it stops when there is no floor left for crates");
        Check(workshop.TryUse(2) && !workshop.TryUse(2) && workshop.Parts == 1, "crates are used up");

        var floor = world.Rooms.TilesOf(RoomType.Workshop)[0];
        world.Rooms.Sell(floor.x, floor.y, out _);
        Check(workshop.Parts == 0, "and go with the room when it is sold");
    }

    static void JobChecks()
    {
        var world = OpenWorld("Jobs");
        var field = new GameObject("JobField").AddComponent<Battlefield>();
        var research = new Research();
        var jobs = new JobBoard(world.Rooms, world.Economy, research, new Workshop(world.Rooms));

        var post = Furnish(world, RoomType.GuardPost, 1)[0];
        Furnish(world, RoomType.Library, 1);
        Furnish(world, RoomType.TrainingRoom, 1);
        world.Rooms.DepositAnywhere(1000);

        var scribe = NewCreature(world, field, CreatureKind.Scribe, world.Grid.BaseCell, jobs);
        Check(RunAll(30f, () => scribe.CurrentJob == JobKind.Research, scribe), "a scribe goes to the library");
        RunAll(10f, () => false, scribe);
        Check(research.Progress(research.Current) > 0.1f, "and the research moves");

        var second = NewCreature(world, field, CreatureKind.Scribe, world.Grid.BaseCell, jobs);
        RunAll(20f, () => false, second);
        Check(second.CurrentJob != JobKind.Research, "one tile seats one reader");

        var bones = NewCreature(world, field, CreatureKind.Bones, world.Grid.BaseCell, jobs);
        Check(RunAll(30f, () => bones.CurrentJob == JobKind.Guard && bones.CurrentCell == post, bones), "a boneguard stands guard");

        var far = NewHero(world, field, HeroKind.Knight, new Vector2Int(19, 19));
        RunAll(1f, () => false, bones);
        Check(bones.CurrentJob == JobKind.Guard, "and does not leave the post for a hero across the map");
        far.transform.position = world.Grid.CellToWorld(new Vector2Int(post.x + 4, post.y + 2));
        RunAll(0.2f, () => false, bones);
        Check(bones.State == CreatureState.Fighting, "but goes for one who comes near");

        var other = NewCreature(world, field, CreatureKind.Fly, world.Grid.BaseCell, jobs);
        field.Unregister(far);
        other.Rally(new Vector2Int(15, 15));
        Check(RunAll(20f, () => other.CurrentCell == new Vector2Int(15, 15), other) && other.State == CreatureState.Rallying,
            "a rallied creature comes and stays");
        Check(RunAll(CreatureAI.RallySeconds + 2f, () => other.State != CreatureState.Rallying, other), "for a while");

        RunAll(20f, () => bones.CurrentJob == JobKind.Guard, bones);
        Check(!bones.HasLair, "the boneguard has nowhere to sleep");
        var bed = Furnish(world, RoomType.Lair, 1)[0];
        RunAll(3f, () => false, bones);
        Check(bones.HasLair && bones.HomeCell == bed && bones.CurrentJob == JobKind.Guard, "and takes a new lair without leaving the post");

        // Enough for one level on top of the wages and not for two.
        var gym = OpenWorld("Gym");
        var ring = new GameObject("GymField").AddComponent<Battlefield>();
        var board = new JobBoard(gym.Rooms, gym.Economy, new Research(), new Workshop(gym.Rooms));
        Furnish(gym, RoomType.TrainingRoom, 1);
        gym.Economy.TrySpend(gym.Economy.Gold);
        board.WageBill = 60;
        gym.Rooms.DepositAnywhere(60 + CreatureCatalog.GoldPerLevel + 10);
        var brute = NewCreature(gym, ring, CreatureKind.Troll, gym.Grid.BaseCell, board);
        RunAll(90f, () => false, brute);
        Check(brute.Level == 1 && gym.Economy.Gold == 70, $"training leaves the wages alone (level {brute.Level}, {gym.Economy.Gold} gold)");
    }

    static void FeudChecks()
    {
        var world = OpenWorld("Feud");
        var field = new GameObject("FeudField").AddComponent<Battlefield>();
        Furnish(world, RoomType.Lair, 2);

        var scribe = NewCreature(world, field, CreatureKind.Scribe, world.Grid.BaseCell);
        RunAll(3f, () => false, scribe);
        Check(scribe.Complaint == null, "a housed creature is content");

        var gnat = NewCreature(world, field, CreatureKind.Fly, world.Grid.BaseCell);
        RunAll(5f, () => false, scribe, gnat);
        Check(scribe.Complaint != null && scribe.Anger > 0f, $"until somebody it cannot stand moves in next door ({scribe.Complaint})");

        world.Rooms.DepositAnywhere(1000);
        world.Rooms.Build(18, 18, RoomType.Lair);
        RunAll(5f, () => false, scribe);
        Check(scribe.Complaint == null && scribe.HomeCell == new Vector2Int(18, 18), "and it moves to a lair further off as soon as there is one");
    }

    static Defences NewDefences(World world, Battlefield field, out Workshop workshop)
    {
        workshop = new Workshop(world.Rooms);
        var defences = new GameObject("Defences").AddComponent<Defences>();
        defences.Configure(world.Grid, world.Rooms, world.Economy, field, workshop, null);
        return defences;
    }

    /// <summary>A corridor going west out of the starting chamber, with parts to furnish it.</summary>
    static World CorridorWorld(string name, out Battlefield field, out Defences defences)
    {
        var world = NewWorld(name, 1337);
        for (int x = 0; x <= 7; x++) world.Grid.CarveChamber(new Vector2Int(x, 10), 0);

        field = new GameObject(name + "Field").AddComponent<Battlefield>();
        defences = NewDefences(world, field, out var workshop);
        world.Rooms.DepositAnywhere(1000);
        world.Rooms.Build(8, 8, RoomType.Workshop);
        for (int i = 0; i < 10; i++) workshop.Craft(Workshop.SecondsPerPart);
        world.Rooms.DepositAnywhere(1000);
        return world;
    }

    static void DoorChecks()
    {
        var world = CorridorWorld("Door", out var field, out var defences);
        var cell = new Vector2Int(4, 10);
        Check(!defences.CanPlace(DefenceKind.WoodDoor, new Vector2Int(9, 12), out string why) && why.Contains("both sides"),
            "a door does not stand in the open");
        Check(defences.Place(DefenceKind.WoodDoor, cell), "it stands in a corridor");
        Check(!world.Rooms.CanBuild(4, 10, RoomType.Lair, out _), "and no room can be built under it");

        var knight = NewHero(world, field, HeroKind.Knight, new Vector2Int(0, 10), defences);
        RunAll(6f, () => false, knight);
        Check(knight.CurrentCell == new Vector2Int(3, 10) && defences.At(cell).Health < defences.At(cell).MaxHealth,
            "a knight stops at a door and starts on it");
        Check(!Defences.ClearShot(world.Grid, defences, new Vector2Int(2, 10), new Vector2Int(6, 10)), "nothing is thrown through it");
        Check(RunAll(30f, () => defences.At(cell) == null, knight), "it does not last for ever");
        Check(RunAll(30f, () => knight.CarriedGold > 0, knight), "and then the vault is next");

        world = CorridorWorld("Lock", out field, out defences);
        defences.Place(DefenceKind.WoodDoor, cell);
        var thief = NewHero(world, field, HeroKind.Thief, new Vector2Int(0, 10), defences);
        Check(RunAll(10f, () => thief.CarriedGold > 0, thief) && defences.At(cell) != null, "a thief picks a wooden lock");

        world = CorridorWorld("Iron", out field, out defences);
        defences.Place(DefenceKind.IronDoor, cell);
        thief = NewHero(world, field, HeroKind.Thief, new Vector2Int(0, 10), defences);
        RunAll(10f, () => false, thief);
        Check(thief.CarriedGold == 0, "but not an iron one");
        var gnat = NewCreature(world, field, CreatureKind.Fly, new Vector2Int(9, 10), null, null, defences);
        Check(RunAll(10f, () => thief.Health < thief.MaxHealth, gnat), "and creatures walk straight through to him");
    }

    static void TrapChecks()
    {
        var world = CorridorWorld("Trap", out var field, out var defences);
        var cell = new Vector2Int(4, 10);
        Check(defences.Place(DefenceKind.SpikeTrap, cell), "a trap goes on the floor");

        var knight = NewHero(world, field, HeroKind.Knight, new Vector2Int(0, 10), defences);
        RunAll(5f, () => false, knight, defences);
        Check(knight.Health == knight.MaxHealth - Defences.Get(DefenceKind.SpikeTrap).Damage, "a hero who steps on it is hurt once");
        Check(defences.At(cell).Charges == Defences.Get(DefenceKind.SpikeTrap).Charges - 1, "and it is one use nearer to empty");

        world = CorridorWorld("Sapper", out field, out defences);
        defences.Place(DefenceKind.SpikeTrap, cell);
        var sapper = NewHero(world, field, HeroKind.Sapper, new Vector2Int(0, 10), defences);
        RunAll(5f, () => false, sapper, defences);
        Check(sapper.Health == sapper.MaxHealth && defences.At(cell) == null, "a sapper takes it apart instead");
    }

    static void CompanyChecks()
    {
        var world = OpenWorld("Company");
        var field = new GameObject("CompanyField").AddComponent<Battlefield>();

        var archer = NewHero(world, field, HeroKind.Archer, new Vector2Int(5, 5));
        var victim = NewCreature(world, field, CreatureKind.Beetle, new Vector2Int(9, 5));
        RunAll(0.2f, () => false, archer);
        Check(victim.Health < victim.MaxHealth && archer.CurrentCell == new Vector2Int(5, 5), "an archer hits from where he stands");
        field.Unregister(archer);

        var wizard = NewHero(world, field, HeroKind.Wizard, new Vector2Int(5, 5));
        var beside = NewCreature(world, field, CreatureKind.Beetle, new Vector2Int(9, 6));
        RunAll(0.2f, () => false, wizard);
        Check(beside.Health < beside.MaxHealth, "a wizard hits whoever stands next to them too");
        field.Unregister(wizard);

        var priest = NewHero(world, field, HeroKind.Priest, new Vector2Int(2, 2));
        var knight = NewHero(world, field, HeroKind.Knight, new Vector2Int(2, 3));
        knight.TakeDamage(60, null);
        RunAll(0.1f, () => false, priest);
        Check(knight.Health == knight.MaxHealth - 60 + HeroCatalog.Get(HeroKind.Priest).Healing, "a priest closes a comrade's wounds");

        var planner = new WavePlanner(5, new HeroChronicle(5));
        int previous = 0;
        for (int wave = 0; wave < 10; wave++) previous = Math.Max(previous, planner.Plan(wave, false).Members.Count);
        Check(planner.Plan(0, false).Members.Count == 1 && previous >= 4, $"raids grow from one hero to {previous}");
        Check(planner.Plan(10, true).Members[0].Kind == HeroKind.Lord, "and end with the Marshal");
    }

    static void MemoryChecks()
    {
        var chronicle = new HeroChronicle(3);
        var world = OpenWorld("Memory");
        var field = new GameObject("MemoryField").AddComponent<Battlefield>();

        var record = new HeroRecord { Name = "Sir Test", Kind = HeroKind.Knight };
        var knight = NewHero(world, field, HeroKind.Knight, new Vector2Int(5, 5), null, record);
        var troll = NewCreature(world, field, CreatureKind.Troll, new Vector2Int(15, 15), null, null, null, new Soul(new System.Random(1)));

        knight.TakeDamage(100, troll);
        Check(knight.IsFleeing && knight.State == HeroState.Escaping, "a hero hurt badly enough runs for it");
        chronicle.OnEscaped(record, knight.Tormentor, 450);
        Check(record.Level == 1 && record.Grudge == CreatureKind.Troll, "gets out, and remembers what hurt him");
        Check(chronicle.Rumours == 2, "stolen gold is talked about");

        var plan = new WavePlanner(3, chronicle).Plan(0, false);
        Check(plan.Members.Count == 2 && plan.Members[0] == record, "he comes back in a stranger's place, with a thief behind him");

        var back = NewHero(world, field, HeroKind.Knight, new Vector2Int(5, 5), null, record);
        Check(back.MaxHealth > knight.MaxHealth, "stronger than he left");
        var target = NewCreature(world, field, CreatureKind.Troll, new Vector2Int(5, 6));
        RunAll(0.05f, () => false, back);
        int blow = target.MaxHealth - target.Health;
        Check(blow > HeroCatalog.Get(HeroKind.Knight).Damage * 1.6f, $"and armed for trolls ({blow} a blow)");

        troll.Soul.Met(record);
        Check(troll.Soul.Knows(record) && troll.Soul.Memories.Count == 1, "the troll remembers him as well");
    }

    static void ClockChecks()
    {
        GameClock.SetSpeed(3);
        Check(Time.timeScale == 3f, "the clock runs at three times the speed");
        GameClock.Stopped = true;
        Check(Time.timeScale == 0f, "a menu stops it");
        GameClock.Stopped = false;
        Check(Time.timeScale == 3f, "and closing it goes back to the speed there was");
        GameClock.NextSpeed();
        Check(Time.timeScale == 1f, "one key goes round");
    }
}
