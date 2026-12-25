// Another keeper on the same map.
using System;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    /// <summary>A map with two keepers on which nobody plays the player, and nothing else happens.</summary>
    static RobotPlayer TwoKeepers(int seed = 101, Action<MapPlan> change = null, string way = "passive")
    {
        var plan = MapCatalog.Make(MapKind.Thrones, Difficulty.Keeper, seed);
        plan.Incidents = false;
        change?.Invoke(plan);
        return new RobotPlayer(Way(way), new GameState(plan));
    }

    /// <summary>Apart from the rest, because it takes as long as all of that: run.ps1 -War</summary>
    public static int War()
    {
        RivalChecks();
        Console.WriteLine(_failures == 0 ? "All checks of the other keeper passed." : $"{_failures} check(s) of the other keeper FAILED.");
        return _failures == 0 ? 0 : 1;
    }

    static void RivalChecks()
    {
        // --- the map --------------------------------------------------------
        for (int seed = 1; seed <= 6; seed++)
        {
            var game = NewDungeon(MapKind.Thrones, seed);
            var grid = game.Grid;
            Check(Tunnel.Route(grid, grid.BaseCell, c => c == game.Rival.Heart.Cell, 1, 1) != null && !grid.IsConnectedToBase(game.Rival.Heart.Cell),
                  $"seed {seed}: there is a way between the hearts, and it is all rock");
            Check(!grid.Joined(game.Rival.Heart.Cell, game.Rival.Rooms.PortalCell) && !game.Rival.Creatures.PortalConnected, $"seed {seed}: the other portal has to be dug to as well");
        }

        Check(NewDungeon().Rival == null, "elsewhere there is nobody");

        // --- it lives on what it digs ----------------------------------------
        void Learned(MapPlan plan) => plan.Known.AddRange(Research.All);
        var robot = TwoKeepers(101, Learned);
        var dungeon = robot.Dungeon;
        var rival = dungeon.Rival;
        int seams = FindGold(dungeon.Grid), start = rival.Economy.Gold, last = start, banked = 0;
        Check(start == robot.Economy.Gold && rival.Crew.Count == robot.Dungeon.Imps.Count, "it starts with what the player has");
        bool honest = true;
        for (int second = 0; second < 300; second++)
        {
            RunFor(robot, 1f);
            honest &= rival.Economy.Gold - last <= rival.Economy.TotalBanked - banked;
            last = rival.Economy.Gold;
            banked = rival.Economy.TotalBanked;
        }

        int carried = 0;
        foreach (var digger in rival.Crew) carried += digger.Gold;
        Check(honest, "its gold never grows by more than its crew brings in");
        Check((seams - FindGold(dungeon.Grid)) * GridManager.GoldPerSeam == rival.Economy.TotalBanked + carried, $"which is what was in the rock ({rival.Economy.TotalBanked} and {carried} on the way)");
        Check(rival.Creatures.CreatureCount >= 5 && rival.Rooms.CountOf(RoomType.Lair) >= rival.Creatures.CreatureCount, "creatures come to it, and each has a bed");
        Check(robot.Creatures.CreatureCount == 0 && robot.Economy.Gold == start, "none of which is the player's");
        Check(rival.Phase == RivalPhase.Settling && !dungeon.Grid.IsConnectedToBase(rival.Heart.Cell), "and it keeps its truce");

        // Lakes cut a corner of this one's rock off, which once kept it from ever looking for gold again.
        // Seven minutes empty its own half, and too large a muster keeps it from a war, which would clear the list.
        robot = TwoKeepers(184, plan => (plan.RivalTruce, plan.RivalGarrison) = (420f, 99));
        RunFor(robot, 420f);
        banked = robot.Dungeon.Rival.Economy.TotalBanked;
        RunFor(robot, 120f);
        Check(robot.Dungeon.Rival.Economy.TotalBanked > banked, $"rock nobody can get at does not stop the digging ({banked} and then {robot.Dungeon.Rival.Economy.TotalBanked})");
        robot = TwoKeepers(101, Learned);
        RunFor(robot, 300f);
        dungeon = robot.Dungeon;
        rival = dungeon.Rival;

        // --- what the player can and cannot do about it ----------------------
        var theirs = rival.Creatures.Creatures[0];
        Check(!dungeon.Hand.TryGrab(theirs) && !dungeon.Possession.CanEnter(theirs), "its creatures are not the player's to pick up or to wear");
        TunnelTo(dungeon, rival.Heart.Cell);
        Check(dungeon.Grid.IsConnectedToBase(rival.Heart.Cell) && !dungeon.Hand.CanDropAt(rival.Heart.Cell + new Vector2Int(0, 2)), "nor can anybody be dropped at its heart");
        var beside = rival.Heart.Cell + new Vector2Int(2, 2);
        Check(!dungeon.Rooms.CanBuild(beside.x, beside.y, RoomType.Lair, out _), "or anything be built there");

        var victim = rival.Crew[0];
        robot.Economy.Bank(dungeon.Grid.BaseCell, 100);
        RunFor(robot, 0.5f);
        int health = rival.Heart.Health;
        Check(dungeon.Spells.Cast(Spell.Lightning, victim.Cell) && !victim.IsAlive && rival.Heart.Health == health, "lightning kills a digger and leaves the heart alone");
        RivalDigger lost = null;
        rival.DiggerLost += digger => lost = digger;
        RunFor(robot, 1.5f);
        Check(lost == victim, "and it is off the crew");

        // --- a door is in its way --------------------------------------------
        robot = TwoKeepers(101, Learned);
        dungeon = robot.Dungeon;
        rival = dungeon.Rival;
        TunnelTo(dungeon, rival.Heart.Cell);
        dungeon.State.Workshop.Parts = 100;
        robot.Economy.Bank(dungeon.Grid.BaseCell, 100);
        var way = Tunnel.Route(dungeon.Grid, rival.Heart.Cell, c => c == dungeon.Grid.BaseCell, 1, 99);
        var spot = way.Find(c => dungeon.Defences.CanPlace(DefenceKind.WoodDoor, c, out _));
        Check(dungeon.Defences.Place(DefenceKind.WoodDoor, spot), "a door goes up in the tunnel between them");
        var brute = rival.Creatures.Welcome(CreatureKind.Troll, rival.Heart.Cell + new Vector2Int(2, 0));
        brute.Rally(dungeon.Grid.BaseCell);
        Check(RunUntil(robot, 30f, () => dungeon.Defences.At(spot) == null || dungeon.Defences.At(spot).Health < dungeon.Defences.At(spot).MaxHealth), "its creature has to break it down");
        Check(RunUntil(robot, 90f, () => dungeon.Defences.At(spot) == null), "and does");

        Check(dungeon.Defences.Place(DefenceKind.WoodDoor, spot), "another door goes up");
        var shutOut = rival.Crew[0];
        shutOut.transform.position = dungeon.Grid.CellToWorld(way[way.Count - 1]);
        Check(RunUntil(robot, 60f, () => dungeon.Defences.At(spot) == null || shutOut.Cell == spot) && dungeon.Defences.At(spot) == null, "and a digger does not walk through it either");

        // --- the end of it ----------------------------------------------------
        rival.Heart.TakeDamage(rival.Heart.MaxHealth / 2, null);
        RunFor(robot, 0.2f);
        Check(dungeon.Director.Progress == 50 && robot.Result == Outcome.Playing, "half a heart is half way");
        rival.Heart.TakeDamage(rival.Heart.MaxHealth, null);
        RunFor(robot, 0.2f);
        Check(robot.Result == Outcome.Won, "and without one the land is the player's");

        // --- an attack, saved in the middle ------------------------------------
        robot = TwoKeepers(202, plan => plan.RivalTruce = 240f);
        rival = robot.Dungeon.Rival;
        for (int i = 0; i < 4; i++) robot.Creatures.Welcome(CreatureKind.Troll, robot.Dungeon.Grid.BaseCell);
        bool dug = false;
        rival.PhaseChanged += phase => dug |= phase == RivalPhase.Tunnelling;
        robot.Play(20f, null, () => rival.Phase == RivalPhase.Marching && robot.Creatures.Fallen + rival.Creatures.Fallen > 0);
        Check(dug && rival.Attacks > 0 && robot.Result == Outcome.Playing, "it digs its own way over, and attacks");

        string saved = SaveGame.Write(robot.Dungeon.Store());
        var state = SaveGame.Read(saved);
        Check(state != null, "a war can be written down");
        if (state == null) return;

        var copy = new RobotPlayer(Way("passive"), state);
        Same(saved, SaveGame.Write(copy.Dungeon.Store()), "and loads as it was");
        RunFor(robot, 60f);
        RunFor(copy, 60f);
        Same(SaveGame.Write(robot.Dungeon.Store()), SaveGame.Write(copy.Dungeon.Store()), "and goes on the same for a minute");

        state = SaveGame.Read(saved);
        state.Rival.Crew[0].Target = new Vector2Int(-1, 5);
        Check(SaveGame.Read(SaveGame.Write(state)) == null, "a digger sent off the map is not loaded");

        // --- who wins -----------------------------------------------------------
        robot = TwoKeepers(303);
        robot.Play(30f);
        Check(robot.Result == Outcome.Lost, $"whoever only digs loses to it ({robot.Minutes:0} minutes)");
        int won = 0;
        foreach (int seed in new[] { 101, 202, 404 })
        {
            var sensible = new RobotPlayer(Way("turtle"), seed, MapKind.Thrones);
            sensible.Play(40f);
            if (sensible.Result == Outcome.Won) won++;
        }

        Check(won >= 2, $"and whoever builds, reads and defends wins ({won} of 3)");
    }
}
