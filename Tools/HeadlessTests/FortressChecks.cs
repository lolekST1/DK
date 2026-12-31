// A castle to take, and who keeps it.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static RobotPlayer AtTheCastle(string way = "passive", Difficulty difficulty = Difficulty.Keeper, int seed = 101, Action<MapPlan> change = null)
    {
        var plan = MapCatalog.Make(MapKind.Fortress, difficulty, seed);
        change?.Invoke(plan);
        return new RobotPlayer(Way(way), new GameState(plan));
    }

    static List<HeroAI> GuardsOf(Dungeon game)
    {
        var guards = new List<HeroAI>();
        foreach (var hero in game.Heroes.Heroes) if (hero.IsGuard && hero.IsAlive) guards.Add(hero);
        return guards;
    }

    static bool AllAtPost(Dungeon game) => GuardsOf(game).TrueForAll(g => g.CurrentCell == g.Post && !g.IsCalled);

    /// <summary>Whole sieges take long, so every way in is a process of its own: run.ps1 -Siege gate</summary>
    public static int Siege(string way)
    {
        if (way == "idle")
        {
            IdleChecks();
            return _failures == 0 ? 0 : 1;
        }

        const int Maps = 3;
        int won = 0;
        for (int seed = 1; seed <= Maps; seed++)
        {
            var robot = new RobotPlayer(Way(way), seed * 101, MapKind.Fortress);
            robot.Play(60f);
            if (robot.Result == Outcome.Won) won++;
        }

        if (way == "rush") Check(won == 0, $"everybody through the gate at once loses the castle (won {won} of {Maps})");
        else Check(won >= 2, $"the castle can be taken by {way} (won {won} of {Maps})");
        return _failures == 0 ? 0 : 1;
    }

    static void FortressChecks()
    {
        FortressMapChecks();
        GarrisonChecks();
        FugitiveChecks();
    }

    static void IdleChecks()
    {
        var idle = AtTheCastle();
        idle.Play(45f);
        Check(idle.Result == Outcome.Lost, "whoever only waits gets a visit from the castle");
        var gentle = AtTheCastle("gate", Difficulty.Gentle);
        gentle.Play(45f);
        Check(gentle.Result == Outcome.Won, $"on the easiest level the castle falls ({gentle.Describe()})");
    }

    static void FortressMapChecks()
    {
        Check(NewDungeon().Fortress == null && NewDungeon().Spells.CostOf(Spell.Rally) > 0, "elsewhere there is no castle, and calling everybody together costs");

        var sides = new HashSet<int>();
        for (int seed = 1; seed <= 20; seed++)
        {
            var game = NewDungeon(MapKind.Fortress, seed);
            var data = game.State.Fortress;
            var grid = game.Grid;
            sides.Add(data.Ahead.x * 2 + data.Ahead.y);

            int gate = 0, weak = 0, wet = 0, granite = 0;
            for (int a = -Fortress.Wall; a <= Fortress.Wall; a++)
            for (int c = -Fortress.Wall; c <= Fortress.Wall; c++)
            {
                if (Math.Abs(a) != Fortress.Wall && Math.Abs(c) != Fortress.Wall) continue;
                var cell = data.At(a, c);
                var state = grid.GetTileState(cell.x, cell.y);
                if (state == TileState.Granite) granite++;
                if (state == TileState.Dug) gate++;
                if (state == TileState.Rock) weak++;
                if (state == TileState.Water) wet++;
            }

            Check(gate == 3 && weak == 2 && wet == 2 && granite == Fortress.Wall * 8 - 7, $"seed {seed}: a wall with a gate, two weak spots and a flooded hall ({gate}, {weak}, {wet})");
            Check(!grid.IsConnectedToBase(game.Fortress.Bell.Cell) && grid.Joined(game.Fortress.Bell.Cell, game.Fortress.Gate), $"seed {seed}: nobody is in there yet, and from the gate there is a way to the bell");
            Check(GuardsOf(game).Count == game.Plan.Guards && GuardsOf(game).TrueForAll(g => grid.IsWalkable(g.Post) && game.Fortress.Within(g.Post, Fortress.Wall - 1)), $"seed {seed}: everybody has a post inside");
        }

        Check(sides.Count == 4, "a castle can stand on any side");
        Check(Fortress.MostGuards >= MapCatalog.Make(MapKind.Fortress, Difficulty.Overlord, 1).Guards, "there are posts enough");
    }

    static void GarrisonChecks()
    {
        // --- they stay where they are ----------------------------------------
        var robot = AtTheCastle();
        var game = robot.Dungeon;
        var castle = game.Fortress;
        Check(game.Heroes.HeroCount == 0, "a garrison is not a raid");
        Check(game.Spells.CostOf(Spell.Rally) == 0, "calling everybody together is free here");
        RunFor(robot, 30f);
        Check(AllAtPost(game) && robot.Result == Outcome.Playing, "they keep to their posts");

        var yard = game.State.Fortress.At(-4, 3);
        Check(!game.Rooms.CanBuild(yard.x, yard.y, RoomType.Lair, out _) && game.Hand.Barred(yard), "nothing is built or dropped in the castle");

        // --- what they hear ---------------------------------------------------
        int heard = 0;
        castle.Heard += _ => heard++;
        void Dig(int from, int count, float pause)
        {
            for (int i = 0; i < count; i++)
            {
                var cell = game.State.Fortress.At(from + i, -Fortress.Wall - 2);
                game.Grid.Reshape(cell, TileState.Rock);
                game.Grid.MarkForDigging(cell.x, cell.y);
                game.Grid.DigOut(cell.x, cell.y);
                RunFor(robot, pause);
            }
        }

        Dig(-5, 6, 11f);
        Check(heard == 0, "a patient digger is not heard");
        Dig(-5, 6, 0.5f);
        Check(heard == 1 && GuardsOf(game).FindAll(g => g.IsCalled).Count == 2, $"a hasty one brings two of them out to look ({heard})");
        RunFor(robot, 40f);
        Check(AllAtPost(game), "who then go back");

        // --- the bell ---------------------------------------------------------
        castle.Bell.TakeDamage(1, null);
        Check(GuardsOf(game).TrueForAll(g => g.IsCalled), "a blow on the bell calls all of them");
        RunFor(robot, 10f);
        Check(GuardsOf(game).TrueForAll(g => Battlefield.InReach(g, castle.Bell, 4)), "and they come");

        // --- kept in a save ---------------------------------------------------
        var again = Reloaded(robot);
        Check(again.Dungeon.Fortress.Bell.Health == castle.Bell.Health && GuardsOf(again.Dungeon).Count == GuardsOf(game).Count &&
              GuardsOf(again.Dungeon).TrueForAll(g => g.IsCalled), "a siege goes on where it was saved");
        RunFor(again, 40f);
        Check(AllAtPost(again.Dungeon), "and they remember where they belong");

        // --- somebody new -----------------------------------------------------
        var fallen = GuardsOf(game)[0];
        fallen.TakeDamage(100000, null);
        RunFor(robot, 2f);
        int left = GuardsOf(game).Count;
        RunFor(robot, Fortress.SecondsToRelieve + 40f);
        Check(left == game.Plan.Guards - 1 && GuardsOf(game).Count == game.Plan.Guards, "an empty post is taken in time");

        Check(game.State.Annals.Exists(e => e.What == Deed.GuardSlain) && !game.State.Annals.Exists(e => e.What == Deed.FirstBlood),
              "who falls at a post is not told of as a raider");

        // --- in the hand is not inside ----------------------------------------
        var guest = game.Creatures.Welcome(CreatureKind.Troll, game.State.Fortress.At(0, 0));
        bool inside = castle.IsStormed();
        Check(game.Hand.TryGrab(guest) && inside && !castle.IsStormed(), "whoever is held in the hand does not keep the castle from filling up");

        // --- a council meets here as well -------------------------------------
        var called = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Fortress, Difficulty.Keeper, 101, false, new[] { Burden.Council })));
        int commanders = 0;
        for (int raid = 0; raid < 6; raid++)
        {
            called.Heroes.Raid();
            foreach (var hero in called.Heroes.Heroes)
            {
                if (hero.IsGuard) continue;
                if (HeroCatalog.Commands(hero.Kind)) commanders++;
                hero.TakeDamage(99999, null);
            }

            RunFor(called, 0.1f);
        }

        Check(commanders == 3, $"a council sends its commanders to the castle too ({commanders})");

        castle.Bell.TakeDamage(100000, null);
        RunFor(robot, 0.5f);
        Check(robot.Result == Outcome.Won, "without a bell there is no castle");
    }

    static void FugitiveChecks()
    {
        HeroRecord Who(string name, HeroKind kind, int level) => new HeroRecord { Name = name, Kind = kind, Level = level };

        var state = new GameState(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 1));
        state.Heroes.Chronicle.Waiting.AddRange(new[] { Who("Edda", HeroKind.Knight, 1), Who("Sten", HeroKind.Knight, 0), Who("Falk", HeroKind.Thief, 2), Who("Boss", HeroKind.Lord, 1) });
        state.Heroes.HasNextWave = true;
        state.Heroes.NextWave.Members.Add(Who("Petra", HeroKind.Archer, 2));
        var book = new Fugitives();
        book.Settle(state);
        book.Settle(state);
        Check(book.Data.Known.Count == 2 && book.Data.Known.Exists(k => k.Name == "Edda") && book.Data.Known.Exists(k => k.Name == "Petra"), "those who got away and can hold a gate are remembered, once each");

        for (int i = 0; i < 20; i++) state.Heroes.Chronicle.Waiting.Add(Who("Hale " + i, HeroKind.Knight, 1));
        var full = new Fugitives();
        full.Settle(state);
        Check(full.Data.Known.Count == Fugitives.Remembered, "but not all of them for ever");

        // --- in the castle ----------------------------------------------------
        var hollow = MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 1);
        full.Man(hollow);
        Check(hollow.Defenders.Count == 0, "nobody waits for them elsewhere");

        GameState Besieged(Difficulty difficulty)
        {
            var robot = AtTheCastle("passive", difficulty, 101, book.Man);
            var guards = GuardsOf(robot.Dungeon);
            Check(guards.Count == robot.Dungeon.Plan.Guards && guards.Exists(g => g.Record.Name == "Edda") && guards.Exists(g => g.Record.Name == "Petra"), $"{difficulty}: they keep the castle, with strangers for the rest");
            Check(Reloaded(robot).Dungeon.Plan.Defenders.Count == 2, "and are in the save");
            guards.Find(g => g.Record.Name == "Edda").TakeDamage(100000, null);
            RunFor(robot, 1f);
            return robot.Dungeon.Store();
        }

        book.Settle(Besieged(Difficulty.Gentle));
        Check(book.Data.Known.Count == 2, "whoever was only put to bed is there again next time");
        book.Settle(Besieged(Difficulty.Keeper));
        Check(book.Data.Known.Count == 1 && book.Data.Known[0].Name == "Petra", "whoever fell there is not, and whoever did not fall is");

        // --- keeping it -------------------------------------------------------
        Check(book.Save() && Fugitives.Write(Fugitives.Load().Data) == Fugitives.Write(book.Data), "the book is there next time");
        Check(Fugitives.Read("{ torn").Data.Known.Count == 0 && Fugitives.Read(Fugitives.Write(book.Data).Replace("\"Kind\":", "\"Kind\":9")).Data.Known.Count == 0, "nobody comes out of a torn one");
    }
}
