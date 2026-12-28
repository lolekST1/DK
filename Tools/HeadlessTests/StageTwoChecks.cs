// Saves, maps with more in them than rock, and the things that turn up and want an answer.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void StageTwoChecks()
    {
        SaveChecks();
        DamagedSaveChecks();
        MapChecks();
        TerrainChecks();
        CollapseChecks();
        DiscoveryChecks();
        IncidentChecks();
        GoalChecks();
        ReviewChecks();
    }

    static Dungeon NewDungeon(MapKind kind = MapKind.Hollow, int seed = 101, Action<MapPlan> change = null)
    {
        var plan = MapCatalog.Make(kind, Difficulty.Keeper, seed);
        change?.Invoke(plan);
        return new Dungeon(new GameState(plan), null);
    }

    static RobotPlayer.Plan Way(string name) => RobotPlayer.Plans().Find(p => p.Name == name);

    /// <summary>The first tile that is one thing next to another, or a failure.</summary>
    static Vector2Int FindTile(Dungeon dungeon, Predicate<Vector2Int> wanted, string what)
    {
        for (int x = 1; x < dungeon.Grid.Width - 1; x++)
        for (int z = 1; z < dungeon.Grid.Depth - 1; z++)
            if (wanted(new Vector2Int(x, z))) return new Vector2Int(x, z);

        Check(false, "the map has " + what);
        return dungeon.Grid.BaseCell;
    }

    static void RunFor(RobotPlayer robot, float seconds)
    {
        float before = Time.deltaTime;
        Time.deltaTime = 0.05f;
        for (float t = 0f; t < seconds; t += 0.05f) robot.Advance();
        Time.deltaTime = before;
    }

    // ---------------------------------------------------------------- saves

    static void SaveChecks()
    {
        foreach (var (name, map) in new[] { ("balanced", MapKind.Hollow), ("turtle", MapKind.Drowned) })
        {
            var robot = new RobotPlayer(Way(name), 101, map);
            robot.Play(40f, null, () => robot.Heroes.WavesSent >= 5 && robot.Heroes.Heroes.Count > 1 &&
                                        AnyHero(robot, h => h.Health < h.MaxHealth));
            Check(robot.Heroes.HeroCount > 0 && robot.Creatures.CreatureCount > 2 && robot.Result == Outcome.Playing,
                  $"{map}: there is a fight going on to be saved");

            // One of everybody in the hand as well, which is the state least like the others.
            robot.Dungeon.Hand.TryGrab(robot.Creatures.Creatures[0]);

            string saved = SaveGame.Write(robot.Dungeon.Store());
            var state = SaveGame.Read(saved);
            Check(state != null, $"{map}: what was written can be read");
            if (state == null) continue;

            var copy = new RobotPlayer(Way(name), state);
            Same(saved, SaveGame.Write(copy.Dungeon.Store()), $"{map}: a raid saved half way loads as it was ({saved.Length / 1024} KB)");
            Check(copy.Dungeon.Hand.Held.Count == robot.Dungeon.Hand.Held.Count && copy.Dungeon.Hand.Held.Count == 1, $"{map}: what the hand held it still holds");

            RunFor(robot, 90f);
            RunFor(copy, 90f);
            Same(SaveGame.Write(robot.Dungeon.Store()), SaveGame.Write(copy.Dungeon.Store()), $"{map}: and goes on the same for a minute and a half");
        }
    }

    static bool AnyHero(RobotPlayer robot, Predicate<HeroAI> which)
    {
        foreach (var hero in robot.Heroes.Heroes) if (which(hero)) return true;
        return false;
    }

    static void Same(string a, string b, string what)
    {
        int at = 0;
        while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
        bool same = a == b;
        string Around(string s) => s.Substring(Math.Max(0, at - 160), Math.Min(s.Length, at + 60) - Math.Max(0, at - 160));
        Check(same, same ? what : what + "\n      " + Around(a) + "\n      " + Around(b));
    }

    static void ReviewChecks()
    {
        var young = NewDungeon(MapKind.Drowned);
        young.State.Finds.Clear();
        var away = young.Grid.BaseCell + new Vector2Int(8, 0);
        young.State.Finds.Add(new Find { Kind = FindKind.Tomb, Gold = 250, Cell = away });
        TunnelTo(young, away);
        Check(young.State.Finds[0].Opened && young.Heroes.HeroCount == 0 && young.Spillage.Total >= 250, "before the first raid a tomb is only gold");

        // Sitting behind a shut gate is no way to win a map that is won with gold.
        var robot = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Miser, Difficulty.Keeper, 101)));
        var miser = robot.Dungeon;
        Check(miser.Heroes.SecondsToRaid < 0f && miser.Heroes.SecondsToDigIn > 0f, "the Miser's heroes start to dig at once");
        bool through = false;
        miser.Heroes.DugThrough += _ => through = true;
        RunFor(robot, miser.Plan.DigInAfter + 5f);
        Check(through && miser.Heroes.SecondsToRaid >= 0f, "and are through on time, with the raid clock running");

        miser.Research.Study(100000f);
        miser.Research.Study(100000f);
        Check(!miser.Research.Knows(Topic.Workshop) && miser.Research.Current != Topic.Workshop, "nobody reads up on what the map forbids");
        for (int i = 0; i < 8; i++) miser.Research.Study(100000f);
        Check(miser.Research.Complete && !miser.Research.Knows(Topic.IronDoor), "and the library is done without it");

        var hollow = NewDungeon();
        var beside = hollow.Grid.BaseCell + new Vector2Int(2, 0);
        hollow.Rooms.Inherit(beside, 0, RoomType.Library);
        int gold = hollow.Rooms.StoredGold;
        Check(hollow.Rooms.Sell(beside.x, beside.y) && hollow.Rooms.StoredGold == gold, "a room that was found sells for nothing");
    }

    static void DamagedSaveChecks()
    {
        var dungeon = NewDungeon(MapKind.Drowned);
        string good = SaveGame.Write(dungeon.Store());
        Check(SaveGame.Read(good) != null, "a whole save is accepted");
        Check(SaveGame.Read("") == null && SaveGame.Read("rubbish") == null && SaveGame.Read("{}") == null, "rubbish is not");
        Check(SaveGame.Read(good.Substring(0, good.Length / 2)) == null, "nor half of one");

        bool Refused(Action<GameState> damage)
        {
            var state = SaveGame.Read(good);
            damage(state);
            return SaveGame.Read(SaveGame.Write(state)) == null;
        }

        Check(Refused(s => s.Version++), "one from another version is refused");
        Check(Refused(s => s.Grid.Width = 999), "a map that does not fit its tiles is refused");
        Check(Refused(s => s.Loose.Amounts = new int[3]), "a layer cut short is refused");
        Check(Refused(s => s.Imps[0].Position = new Vector3(-40f, 0f, 2f)), "an imp off the map is refused");
        Check(Refused(s => s.Grid.Queue.Add(new Vector2Int(500, 0))), "digging off the map is refused");
        Check(Refused(s => s.Result = Outcome.Lost), "a lost run is not gone on with");
        Check(Refused(s => s.Rooms.Rooms[5] = (RoomType)99), "a room nobody has heard of is refused");
        Check(Refused(s => s.Imps[0].FetchTarget = new Vector2Int(-3, 0)), "gold off the map is refused");
        Check(Refused(s => s.Research.Current = (Topic)50), "a topic nobody has heard of is refused");

        SaveGame.Forget(SaveSlot.Auto);
        SaveGame.Forget(SaveSlot.Manual);
        Check(SaveGame.Latest(_ => true) == null && !SaveGame.HasAny, "with nothing saved there is nothing to go on with");
        foreach (var slot in SaveGame.ByHand)
        {
            dungeon.State.SavedAt = slot.ToString();
            SaveGame.Save(slot, dungeon.State);
        }

        Check(SaveGame.ByHand.Length == 5 && Array.TrueForAll(SaveGame.ByHand, s => SaveGame.Load(s).SavedAt == s.ToString()), "five runs are kept side by side");
        int kept = PlayerPrefs.GetString("dk.save.manual", "").Length;
        Check(kept > 0 && kept * 7 < 500000, $"and all the slots together fit where a browser keeps them ({kept / 1024} KB each)");
        foreach (var slot in SaveGame.ByHand) SaveGame.Forget(slot);
        PlayerPrefs.SetString("dk.save.manual", SaveGame.Write(dungeon.State));
        Check(SaveGame.Load(SaveSlot.Manual) != null, "a save from before they were packed still loads");
        SaveGame.Forget(SaveSlot.Manual);
        dungeon.State.SavedAt = "2026-01-01T10:00:00";
        SaveGame.Save(SaveSlot.Manual, dungeon.State);
        dungeon.State.SavedAt = "2026-01-01T11:00:00";
        SaveGame.Save(SaveSlot.Auto, dungeon.State);
        Check(SaveGame.Latest(_ => true).SavedAt.Contains("T11"), "the later of the two is gone on with");
        SaveGame.Forget(SaveSlot.Auto);
        Check(SaveGame.Latest(_ => true).SavedAt.Contains("T10"), "and the other when that is gone");
        SaveGame.Forget(SaveSlot.Manual);
    }

    // ---------------------------------------------------------------- maps

    static void MapChecks()
    {
        foreach (var kind in MapCatalog.All)
        {
            int unreachable = 0, buried = 0, short_ = 0;
            for (int seed = 1; seed <= 25; seed++)
            {
                var dungeon = NewDungeon(kind, seed);
                var plan = dungeon.Plan;
                var reach = Diggable(dungeon.Grid);
                if (!reach.Contains(dungeon.Rooms.PortalCell) || !reach.Contains(dungeon.Rooms.HeroGateCell)) unreachable++;
                foreach (var find in dungeon.State.Finds)
                {
                    if (!reach.Contains(find.Cell)) unreachable++;
                    if (!dungeon.Grid.IsWalkable(find.Cell)) buried++;
                }

                if (dungeon.State.Finds.Count < plan.Caches + plan.Ruins) short_++;
            }

            Check(unreachable == 0, $"{kind}: digging alone gets everywhere that matters, on 25 maps ({unreachable} places cut off)");
            Check(buried == 0, $"{kind}: nothing lies on top of a chamber");
            Check(short_ <= 2, $"{kind}: nearly every map has all its chambers ({short_} of 25 short)");
        }

        var big = NewDungeon(MapKind.Cinder);
        Check(big.Grid.Width == 64 && big.Grid.Depth == 64, "the largest map is 64 by 64");
        int water = 0, lava = 0, granite = 0;
        for (int x = 0; x < 64; x++)
        for (int z = 0; z < 64; z++)
        {
            var tile = big.Grid.GetTileState(x, z);
            if (tile == TileState.Water) water++;
            if (tile == TileState.Lava) lava++;
            if (tile == TileState.Granite) granite++;
        }
        Check(water > 40 && lava > 70 && granite > 70, $"with water, lava and granite in it ({water}, {lava}, {granite})");

        var miser = NewDungeon(MapKind.Miser);
        miser.Rooms.DepositAnywhere(400);
        miser.Research.Study(100000f);
        var free = FindTile(miser, c => miser.Grid.IsConnectedToBase(c) && miser.Rooms.GetRoom(c) == RoomType.None, "free floor");
        Check(!miser.Rooms.CanBuild(free.x, free.y, RoomType.Workshop), "what a map forbids cannot be built there");
    }

    static HashSet<Vector2Int> Diggable(GridManager grid)
    {
        var seen = new HashSet<Vector2Int> { grid.BaseCell };
        var queue = new Queue<Vector2Int>(seen);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var side in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                if ((grid.IsWalkable(at + side) || grid.IsDiggable((at + side).x, (at + side).y)) && seen.Add(at + side)) queue.Enqueue(at + side);
        }

        return seen;
    }

    static void TerrainChecks()
    {
        var dungeon = NewDungeon();
        var grid = dungeon.Grid;
        var bank = grid.BaseCell + new Vector2Int(2, 0);
        Vector2Int near = bank + new Vector2Int(1, 0), far = bank + new Vector2Int(2, 0), beyond = bank + new Vector2Int(3, 0);
        grid.Reshape(near, TileState.Water);
        grid.Reshape(far, TileState.Water);
        grid.CarveChamber(beyond, 0);

        Check(!grid.MarkForDigging(near.x, near.y), "water is not dug");
        Check(!grid.IsWalkable(near) && !grid.IsConnectedToBase(beyond), "and not walked on");
        Check(Defences.ClearShot(grid, null, bank, beyond), "but shot across");

        dungeon.Rooms.DepositAnywhere(200);
        dungeon.Rooms.Inherit(grid.BaseCell + new Vector2Int(-2, -2), 0, RoomType.Treasury);
        dungeon.Rooms.DepositAnywhere(200);
        Check(!dungeon.Rooms.CanBuild(far.x, far.y, RoomType.Bridge), "a bridge does not start in the middle of a lake");
        Check(!dungeon.Rooms.CanBuild(bank.x, bank.y, RoomType.Bridge), "nor on dry land");
        int before = dungeon.Economy.Gold;
        Check(dungeon.Rooms.Build(near.x, near.y, RoomType.Bridge) && dungeon.Rooms.Build(far.x, far.y, RoomType.Bridge), "from the bank it goes across");
        Check(before - dungeon.Economy.Gold == 2 * RoomCatalog.CostOf(RoomType.Bridge), "and is paid for");
        Check(grid.IsConnectedToBase(beyond), "and what was cut off no longer is");
        Check(!dungeon.Rooms.CanSell(near.x, near.y), "a bridge is not sold from under anybody");

        var hard = grid.BaseCell + new Vector2Int(0, 3);
        grid.Reshape(hard, TileState.Granite);
        Check(!grid.MarkForDigging(hard.x, hard.y) && !Defences.ClearShot(grid, null, hard - new Vector2Int(0, 1), hard + new Vector2Int(0, 1)),
              "granite is neither dug nor shot through");
        grid.Reshape(hard, TileState.Lava);
        Check(!grid.IsWalkable(hard) && !dungeon.Rooms.CanBuild(hard.x, hard.y, RoomType.Bridge), "nothing goes over lava");
    }

    static void CollapseChecks()
    {
        var robot = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 101)));
        var dungeon = robot.Dungeon;
        var grid = dungeon.Grid;
        var start = grid.BaseCell + new Vector2Int(3, 0);
        for (int i = 0; i < 12; i++) grid.CarveChamber(start + new Vector2Int(i, 0), 0);
        var end = start + new Vector2Int(12, 0);
        grid.MarkForDigging(end.x, end.y);

        RunFor(robot, 0.6f);
        for (int i = 6; i < 9; i++) grid.Collapse(start + new Vector2Int(i, 0));
        Check(!grid.IsWalkable(start + new Vector2Int(7, 0)) && !grid.IsConnectedToBase(start + new Vector2Int(10, 0)), "a fallen roof closes the way");

        bool inside = false;
        for (int i = 0; i < 40; i++)
        {
            RunFor(robot, 0.5f);
            foreach (var imp in dungeon.Imps) inside |= !grid.IsWalkable(imp.CurrentCell);
        }
        Check(!inside, "nobody walks through what came down");
        Check(grid.MarkForDigging(start.x + 6, start.y), "and it can be dug again");

        // Shutting the heroes out, or in, only works for a while.
        var war = new RobotPlayer(Way("passive"), 101);
        war.Play(20f, null, () => war.Heroes.WavesSent == 2 && AnyHero(war, h => h.CarriedGold > 0));
        var gate = war.Dungeon.Rooms.HeroGateCell;
        for (int x = -2; x <= 2; x++)
        for (int z = -2; z <= 2; z++)
            if (Math.Max(Math.Abs(x), Math.Abs(z)) == 2) war.Dungeon.Grid.Collapse(gate + new Vector2Int(x, z));
        int stuck = war.Heroes.HeroCount, health = war.Heart.Health;
        Check(stuck > 0 && !war.Dungeon.Grid.IsConnectedToBase(gate), "a raid can be shut in");
        RunFor(war, 30f);
        Check(war.Heart.Health < health || war.Heroes.HeroCount < stuck, "with no way out they go for the heart");
        RunFor(war, HeroManager.SecondsToDigThrough - 20f);
        Check(war.Dungeon.Grid.IsConnectedToBase(gate), "and those outside dig their way back in");
    }

    static void DiscoveryChecks()
    {
        var seen = new HashSet<FindKind>();
        for (int seed = 1; seed <= 2; seed++)
        {
            int count = NewDungeon(MapKind.Drowned, seed).State.Finds.Count;
            for (int i = 0; i < count; i++)
            {
                // Alone on its map, or the way there might open another.
                var dungeon = NewDungeon(MapKind.Drowned, seed);
                var find = dungeon.State.Finds[i];
                dungeon.State.Finds.RemoveAll(f => f != find);
                int creatures = dungeon.Creatures.CreatureCount, heroes = dungeon.Heroes.HeroCount, floor = dungeon.Spillage.Total;
                Check(!find.Opened, $"{find.Kind} {find.Cell.x},{find.Cell.y} is shut to begin with");
                dungeon.State.Heroes.WavesSent = 1;
                TunnelTo(dungeon, find.Cell);
                Check(find.Opened, "and open once there is a way in");
                switch (find.Kind)
                {
                    case FindKind.Hoard: Check(dungeon.Spillage.Total >= floor + find.Gold, "a hoard is gold on the floor"); break;
                    case FindKind.OldRoom: Check(dungeon.Rooms.GetRoom(find.Cell) == find.Room, $"an old {find.Room} is ours"); break;
                    case FindKind.Prisoner: Check(dungeon.Creatures.CreatureCount == creatures + 1, "a prisoner joins"); break;
                    case FindKind.Tomb:
                        Check(dungeon.Heroes.HeroCount == heroes + 2 && dungeon.Spillage.Total >= floor + find.Gold, "a tomb has gold in it, and its guards");
                        break;
                }

                if (seen.Add(find.Kind)) Console.WriteLine("    found: " + find.Kind);
            }
        }

        Check(seen.Count == 4, $"there is one of each kind to be found ({seen.Count})");
    }

    /// <summary>Digs there at once, round whatever cannot be dug.</summary>
    static void TunnelTo(Dungeon dungeon, Vector2Int to)
    {
        var grid = dungeon.Grid;
        var from = new Dictionary<Vector2Int, Vector2Int> { [grid.BaseCell] = grid.BaseCell };
        var queue = new Queue<Vector2Int>(from.Keys);
        while (queue.Count > 0 && !from.ContainsKey(to))
        {
            var at = queue.Dequeue();
            foreach (var side in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                if ((grid.IsWalkable(at + side) || grid.IsDiggable((at + side).x, (at + side).y)) && from.TryAdd(at + side, at)) queue.Enqueue(at + side);
        }

        var way = new List<Vector2Int>();
        for (var at = to; at != grid.BaseCell; at = from[at]) way.Add(at);
        way.Reverse();
        foreach (var cell in way)
            if (grid.IsDiggable(cell.x, cell.y))
            {
                grid.MarkForDigging(cell.x, cell.y);
                grid.DigOut(cell.x, cell.y);
            }
    }

    // ---------------------------------------------------------------- incidents

    static void IncidentChecks()
    {
        var dungeon = NewDungeon();
        var incidents = dungeon.Incidents;
        dungeon.Rooms.Inherit(dungeon.Grid.BaseCell + new Vector2Int(-2, -2), 1, RoomType.Treasury);
        dungeon.Rooms.DepositAnywhere(1000);

        // The merchant.
        Check(incidents.Begin(IncidentKind.Merchant), "a merchant calls");
        Check(!incidents.CanChoose(0, out var why) && !string.IsNullOrEmpty(why), $"and will not leave crates where there is no workshop ({why})");
        int gold = dungeon.Economy.Gold, price = incidents.PriceOf(1);
        float known = Learned(dungeon);
        Check(incidents.Choose(1) && dungeon.Economy.Gold == gold - price, "a scroll is paid for");
        Check(Learned(dungeon) > known, "and read");
        Check(incidents.Current == IncidentKind.None && !incidents.Choose(0), "and he is answered once");

        dungeon.Rooms.Inherit(dungeon.Grid.BaseCell + new Vector2Int(2, 2), 1, RoomType.Workshop);
        incidents.Begin(IncidentKind.Merchant);
        int parts = dungeon.Workshop.Parts;
        bool room = incidents.CanChoose(0, out _);
        Check(!room || incidents.Choose(0) && dungeon.Workshop.Parts == parts + 3, "crates go into the workshop");
        if (room) incidents.Begin(IncidentKind.Merchant);
        dungeon.Economy.TrySpend(dungeon.Economy.Gold);
        Check(!incidents.Choose(1) && incidents.Current == IncidentKind.Merchant, "nothing is sold on credit");

        // Left alone, it settles itself the way that costs nothing.
        int news = 0;
        incidents.Settled += (_, _) => news++;
        Tick(incidents, Incidents.SecondsToDecide + 1f);
        Check(incidents.Current == IncidentKind.None && news == 1 && dungeon.Economy.Gold == 0, "nobody waits for ever");

        // Somebody looking for work needs a way in.
        Check(!incidents.Begin(IncidentKind.Wanderer), "nobody comes through a portal that is shut");
        TunnelTo(dungeon, dungeon.Rooms.PortalCell);
        dungeon.Rooms.DepositAnywhere(1000);
        Tick(dungeon.Creatures, 0.1f);
        Check(incidents.Begin(IncidentKind.Wanderer) && incidents.Choose(0) && dungeon.Creatures.CreatureCount == 1, "one can be hired once it is open");

        // The traitor.
        Check(!incidents.Begin(IncidentKind.Traitor), "nobody is bought before there have been raids");
        var war = new RobotPlayer(Way("balanced"), 101);
        war.Play(30f, null, () => war.Heroes.CanBeBetrayed && war.Economy.Gold > 200);
        int bought = 0;
        Check(war.Heroes.CanBeBetrayed, "between raids there is somebody to buy");
        while (war.Heroes.CanBeBetrayed && bought < 3)
        {
            int members = war.Heroes.NextWave?.Members.Count ?? -1;
            war.Heroes.Betray(true);
            if (members > 0) Check(war.Heroes.NextWave.Members.Count == members - 1, "one paid stays at home");
            bought++;
        }
        Check(war.Heroes.NextWave.Members.Count >= 1, "but never the last of them");

        // The falling roof.
        var cave = NewDungeon();
        var start = cave.Grid.BaseCell + new Vector2Int(3, 0);
        Check(!cave.Incidents.Begin(IncidentKind.CaveIn), "no corridor, no falling roof");
        for (int i = 0; i < 9; i++) cave.Grid.CarveChamber(start + new Vector2Int(i, 0), 0);
        Check(cave.Incidents.Begin(IncidentKind.CaveIn) && cave.Incidents.Cells.Count == 3, "a long one has one");
        var cells = new List<Vector2Int>(cave.Incidents.Cells);
        cave.Rooms.DepositAnywhere(200);
        Check(cave.Incidents.Choose(0) && cells.TrueForAll(cave.Grid.IsWalkable), "propped up, it holds");
        cave.Incidents.Begin(IncidentKind.CaveIn);
        cells = new List<Vector2Int>(cave.Incidents.Cells);
        cave.Spillage.Drop(cells[1], 30);
        var fallen = new List<Vector2Int>();
        cave.Incidents.Fell += fallen.AddRange;
        Check(cave.Incidents.Choose(1) && !cave.Grid.IsWalkable(cells[0]) && !cave.Grid.IsWalkable(cells[2]), "left alone, it comes down");
        Check(cave.Grid.IsWalkable(cells[1]) && cave.Spillage.AmountAt(cells[1]) == 30, "but not on what lies there");
        Check(fallen.Count == 2 && !fallen.Contains(cells[1]), "and the crash is told of only where rock fell");
    }

    static float Learned(Dungeon dungeon)
    {
        float sum = dungeon.Research.KnownCount * 10f;
        foreach (var topic in Research.All) sum += dungeon.Research.Progress(topic);
        return sum;
    }

    static void GoalChecks()
    {
        var robot = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Miser, Difficulty.Keeper, 7)));
        var dungeon = robot.Dungeon;
        dungeon.Rooms.Inherit(dungeon.Grid.BaseCell, 2, RoomType.Treasury);
        dungeon.Grid.CarveChamber(dungeon.Grid.BaseCell, 3);
        dungeon.Rooms.Inherit(dungeon.Grid.BaseCell, 3, RoomType.Treasury);
        dungeon.Rooms.DepositAnywhere(dungeon.Plan.GoalAmount - 1 - dungeon.Economy.Gold);
        RunFor(robot, 0.1f);
        Check(robot.Result == Outcome.Playing, $"one short is not enough ({dungeon.Economy.Gold})");
        dungeon.Rooms.DepositAnywhere(1);
        RunFor(robot, 0.1f);
        Check(robot.Result == Outcome.Won, "a full vault wins where that is what was asked for");
        GameClock.Stopped = false;
    }
}
