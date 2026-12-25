// The dark side: heroes in cells, a creature worn like a glove, and another keeper on the map.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void StageFourChecks()
    {
        PrisonChecks();
        PossessionChecks();
    }

    /// <summary>A quiet dungeon with a prison of this many tiles beside the heart, and nobody coming.</summary>
    static RobotPlayer WithPrison(int tiles, out Vector2Int[] cells)
    {
        var plan = MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77);
        plan.Incidents = false;
        var robot = new RobotPlayer(Way("passive"), new GameState(plan));
        var rooms = robot.Dungeon.Rooms;
        cells = new Vector2Int[tiles];
        for (int i = 0; i < tiles; i++)
        {
            cells[i] = robot.Dungeon.Grid.BaseCell + new Vector2Int(i - 2, 2);
            rooms.Inherit(cells[i], 0, RoomType.Prison);
        }

        return robot;
    }

    /// <summary>Somebody comes in at the heart and is beaten there.</summary>
    static HeroRecord Beat(RobotPlayer robot, HeroKind kind)
    {
        robot.Heroes.Wake(robot.Dungeon.Grid.BaseCell + new Vector2Int(2, 0), kind);
        var hero = robot.Heroes.Heroes[robot.Heroes.HeroCount - 1];
        hero.TakeDamage(10000, null);
        RunFor(robot, 0.2f);
        return hero.Record;
    }

    static void PrisonChecks()
    {
        // --- who is taken ---------------------------------------------------
        var robot = WithPrison(3, out var cells);
        var dungeon = robot.Dungeon;
        var prison = dungeon.Prison;

        var archer = Beat(robot, HeroKind.Archer);
        Check(prison.Captives.Count == 1 && prison.Captives[0].Who.Name == archer.Name, "a beaten hero ends up in a cell");
        Check(robot.Heroes.Repelled == 1, "and counts as beaten all the same");
        Beat(robot, HeroKind.Lord);
        Check(prison.Captives.Count == 1, "nobody holds a commander");
        Beat(robot, HeroKind.Knight);
        Beat(robot, HeroKind.Thief);
        Check(prison.Captives.Count == 2 && prison.Taken == 2, "one tile is kept for the jailer, so three tiles hold two");

        // --- ransom ---------------------------------------------------------
        int gold = robot.Economy.Gold + dungeon.Spillage.Total;
        var knight = prison.Captives[1];
        Check(prison.Ransom(knight.Cell) && robot.Economy.Gold + dungeon.Spillage.Total == gold + Prison.RansomPerLevel, "a ransom is paid in full");
        Check(robot.Heroes.Chronicle.Waiting.Count == 1 && robot.Heroes.Chronicle.Waiting[0].Level == 1, "and buys a veteran for a later raid");
        Check(!prison.Ransom(knight.Cell), "nobody pays for an empty cell");

        // --- conversion -----------------------------------------------------
        RunFor(robot, 60f);
        Check(prison.Captives.Count == 1 && prison.Turned == 0, "without a jailer nothing changes");
        var jailer = robot.Creatures.Welcome(CreatureKind.Beetle, dungeon.Grid.BaseCell);
        jailer.PickUp();
        jailer.DropAt(prison.Captives[0].Cell);
        Check(jailer.CurrentJob != JobKind.Jail, "there is no working on the tile the captive is on");

        robot.Dungeon.Rooms.Inherit(dungeon.Grid.BaseCell + new Vector2Int(-2, 0), 0, RoomType.Lair);
        robot.Dungeon.Rooms.Inherit(dungeon.Grid.BaseCell + new Vector2Int(2, 0), 0, RoomType.Lair);

        // Written down half way through, with the jailer at it.
        RunFor(robot, 20f);
        Check(jailer.CurrentJob == JobKind.Jail && prison.Captives[0].Worked > 5f, "a creature with nothing better to do talks to them");
        var twin = Reloaded(robot);
        Check(twin.Dungeon.Prison.Captives.Count == 1 && twin.Dungeon.Prison.Captives[0].Worked == prison.Captives[0].Worked, "the cells are part of a save");
        foreach (var run in new[] { robot, twin }) RunFor(run, 45f);
        Same(SaveGame.Write(robot.Dungeon.Store()), SaveGame.Write(twin.Dungeon.Store()), "a run saved with somebody in a cell goes on the same");

        Check(prison.Turned == 1 && robot.Creatures.CreatureCount == 2, "and in the end one more fights for the dungeon");
        var turncoat = robot.Creatures.Creatures[1];
        Check(turncoat.Kind == CreatureKind.Turncoat && turncoat.Was == HeroKind.Archer && turncoat.Soul.Name == archer.Name, "under the same name");
        Check(turncoat.Reach == HeroCatalog.Get(HeroKind.Archer).Reach && turncoat.Wage > CreatureCatalog.WageOf(CreatureKind.Beetle), "with the same bow, and dearer than a shellback");

        for (int i = 0; i < 12; i++) turncoat.OnUnpaid();
        Check(RunUntil(robot, 60f, () => robot.Creatures.CreatureCount == 1), "a turncoat who is not paid walks out");
        Check(robot.Heroes.Chronicle.Waiting.Exists(archer.Name), "and is back on the other side");

        // --- no bed -------------------------------------------------
        robot = WithPrison(2, out _);
        Beat(robot, HeroKind.Knight);
        robot.Creatures.Welcome(CreatureKind.Beetle, robot.Dungeon.Grid.BaseCell);
        RunFor(robot, 90f);
        Check(robot.Dungeon.Prison.Captives.Count == 1 && robot.Dungeon.Prison.Captives[0].Worked == 0f, "nobody is talked round while there is no bed for them");

        // --- rescue ---------------------------------------------------------
        robot = WithPrison(2, out cells);
        dungeon = robot.Dungeon;
        prison = dungeon.Prison;
        TunnelTo(dungeon, dungeon.Rooms.HeroGateCell);
        var priest = Beat(robot, HeroKind.Priest);
        robot.Heroes.Wake(dungeon.Rooms.HeroGateCell, HeroKind.Knight);
        Check(RunUntil(robot, 60f, () => prison.Freed == 1), "friends come for a captive before they come for gold");
        Check(robot.Economy.Gold == RoomManager.StartingGold, "and have not touched the vault by then");
        Check(RunUntil(robot, 60f, () => robot.Heroes.Escaped >= 1) && robot.Heroes.Chronicle.Waiting.Exists(priest.Name), "whoever is let out makes for the gate");

        // --- the floor sold from under them ---------------------------------
        robot = WithPrison(2, out _);
        Beat(robot, HeroKind.Knight);
        var cell = robot.Dungeon.Prison.Captives[0].Cell;
        robot.Dungeon.Rooms.Sell(cell.x, cell.y);
        Check(robot.Dungeon.Prison.Captives.Count == 0 && robot.Heroes.HeroCount == 1, "a prison sold with somebody in it lets them go");
    }

    static void PossessionChecks()
    {
        var robot = WithPrison(1, out _);
        var dungeon = robot.Dungeon;
        var inside = dungeon.Possession;
        var beetle = robot.Creatures.Welcome(CreatureKind.Beetle, dungeon.Grid.BaseCell);
        int gold = robot.Economy.Gold;
        Check(inside.Enter(beetle) && beetle.State == CreatureState.Possessed, "the player climbs into a creature");
        RunFor(robot, 10f);
        Check(Mathf.Abs(gold - robot.Economy.Gold - 10f * Possession.GoldPerSecond) <= 1f, "and pays for every second of it");
        Check(!beetle.CanBeGrabbed && beetle.CurrentCell == dungeon.Grid.BaseCell, "it does nothing by itself meanwhile");
        beetle.Rally(dungeon.Grid.BaseCell + new Vector2Int(2, 0));
        Check(beetle.State == CreatureState.Possessed, "and hears no orders");

        for (int i = 0; i < 400; i++) beetle.Steer(new Vector2(0.3f, 1f), 40f, 0.1f);
        Check(dungeon.Grid.IsWalkable(beetle.CurrentCell) && beetle.CurrentCell != dungeon.Grid.BaseCell, "it walks where it is steered, and not through walls");

        // Its own blow against the player's, on two heroes just alike.
        var hero = Raider(robot, beetle.CurrentCell);
        int before = hero.Health;
        Check(beetle.StrikeAhead(Possession.Force) && before - hero.Health == Mathf.RoundToInt(beetle.Damage * Possession.Force), "a blow with the player behind it lands harder");
        Check(!beetle.StrikeAhead(Possession.Force), "but no more often");

        var twin = Reloaded(robot);
        Check(!twin.Dungeon.Possession.IsActive && twin.Creatures.Creatures[0].State == CreatureState.Idle, "a loaded game starts outside");

        beetle.TakeDamage(10000, hero);
        RunFor(robot, 0.2f);
        Check(!inside.IsActive, "the player is thrown out when it dies");

        var fly = robot.Creatures.Welcome(CreatureKind.Fly, dungeon.Grid.BaseCell);
        inside.Enter(fly);
        robot.Economy.TrySpend(robot.Economy.Gold - 5);
        RunFor(robot, 4f);
        Check(!inside.IsActive && fly.State != CreatureState.Possessed, "or when the gold runs out");
        Check(!inside.Enter(fly), "and does not get in without any");
    }

    static HeroAI Raider(RobotPlayer robot, Vector2Int cell)
    {
        robot.Heroes.Wake(cell, HeroKind.Knight);
        return robot.Heroes.Heroes[robot.Heroes.HeroCount - 1];
    }

    static bool Exists(this IReadOnlyList<HeroRecord> list, string name)
    {
        foreach (var hero in list) if (hero.Name == name) return true;
        return false;
    }
}
