// Parties sent up through the hero gate, and what they bring back to stand on the floor.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    public static int OutingChecks()
    {
        OutingMapChecks();
        OutingTripChecks();
        OutingRiskChecks();
        OutingRaidChecks();
        OutingSaveChecks();
        OutingGentleChecks();
        OrnamentChecks();
        SurroundingChecks();
        MercilessOutingChecks();
        Console.WriteLine(_failures == 0 ? "All checks of the outings passed." : $"{_failures} check(s) of the outings FAILED.");
        return _failures == 0 ? 0 : 1;
    }

    /// <summary>A dungeon with the gate dug out, a raid far off and so many of a kind at home.</summary>
    static RobotPlayer Camp(int creatures, CreatureKind kind = CreatureKind.Troll, Difficulty difficulty = Difficulty.Keeper, int seed = 101)
    {
        var plan = MapCatalog.Make(MapKind.Hollow, difficulty, seed);
        plan.FirstRaidDelay = plan.RaidInterval = 5000f;
        plan.SpawnInterval = plan.PaydayInterval = 5000f;
        plan.Incidents = false;
        var robot = new RobotPlayer(Way("passive"), new GameState(plan));
        TunnelTo(robot.Dungeon, robot.Dungeon.Rooms.HeroGateCell);
        for (int i = 0; i < creatures; i++) robot.Creatures.Welcome(kind, robot.Dungeon.Grid.BaseCell + new Vector2Int(2, 0));
        RunFor(robot, 1f);
        return robot;
    }

    static List<CreatureAI> Everybody(RobotPlayer robot) => new List<CreatureAI>(robot.Creatures.Creatures);

    static void Until(RobotPlayer robot, Func<bool> done, float seconds, string what)
    {
        float waited = 0f;
        for (; waited < seconds && !done(); waited += 0.5f) RunFor(robot, 0.5f);
        Check(done(), what);
    }

    static void OutingMapChecks()
    {
        foreach (var kind in MapCatalog.All)
            Check(NewDungeon(kind).Outings.Allowed == (kind != MapKind.Thrones && kind != MapKind.Fortress), $"{kind}: there is a way up unless there is a rival or a castle");
        Check(!MapCatalog.Daily(20000).Outings, "nor on the map of the day");

        for (int seed = 1; seed <= 20; seed++)
        {
            var miser = NewDungeon(MapKind.Miser, seed);
            for (int raid = 0; raid < 5; raid++)
            {
                if (((List<Errand>)miser.Outings.Offers).Contains(Errand.Forge)) Check(false, "no forge where there may be no workshop");
                miser.Heroes.Raid();
            }
        }

        var dungeon = NewDungeon();
        Check(dungeon.Outings.Blocker != null, "nobody goes up through a wall");
        var before = new List<Errand>(dungeon.Outings.Offers);
        dungeon.Heroes.Raid();
        var after = new List<Errand>(dungeon.Outings.Offers);
        Check(before.Count == Outings.Places && after.Count == Outings.Places && new HashSet<Errand>(after).Count == Outings.Places, "three different places to go");
        Check(OutingCatalog.All.Length == 5 && after.Exists(e => !before.Contains(e)), "and new ones after a raid");
    }

    static void OutingTripChecks()
    {
        var robot = Camp(4);
        var dungeon = robot.Dungeon;
        var outings = dungeon.Outings;
        var party = Everybody(robot);
        Check(outings.Blocker == null && !outings.CanSend(Errand.Farm, new List<CreatureAI>(), out _), "with the gate open somebody can go, but not nobody");
        Check(OutingCatalog.RiskOf(outings.OddsOf(Errand.Farm, party)) == Risk.Easy, "four brutes have an easy time on a farm");

        OutingReport report = null;
        outings.Returned += r => report = r;
        Check(outings.Send(Errand.Farm, party) && !outings.Send(Errand.Convoy, party), "one party at a time");
        Until(robot, () => outings.Phase == OutingPhase.Away, 60f, "they walk to the gate and are gone");
        var one = party[0];
        Check(one.IsAway && !one.CanBeGrabbed && !one.TakeBribe() && one.Heal(5) == 0 && !dungeon.Battlefield.IsPresent(one), "nothing down here can get at them");
        Check(robot.Creatures.CreatureCount == 4 && robot.Creatures.WageBill > 0, "but they are still on the books");

        float left = outings.SecondsLeft;
        int floor = dungeon.Spillage.Total + robot.Economy.Gold;
        Until(robot, () => report != null, 70f, "a short outing asks nothing");
        Check(left > 55f && left <= 60f, $"it takes a minute ({left:0})");
        Check(report.Share == 1f && report.Home == 4 && report.Lost.Count == 0, "an easy one always works out");
        Check(dungeon.Spillage.Total + robot.Economy.Gold >= floor + 60, "and the gold lies by the gate");
        Check(report.HasOrnament && dungeon.Ornaments.InStock(Ornament.Banner) == 1, "the first one brings something to look at");
        Check(party.TrueForAll(c => !c.IsAway && c.IsAlive && c.Health > c.MaxHealth / 2) && outings.IsSpent(Errand.Farm), "everybody is home, and the farm is empty for now");
        Check(!outings.CanSend(Errand.Farm, party, out string why) && !string.IsNullOrEmpty(why), "so nobody goes there twice");

        // Half way, and called back.
        dungeon.State.Outings.Offers.Add(Errand.Chapel);
        report = null;
        bool asked = false;
        outings.Asked += () => asked = true;
        outings.Send(Errand.Chapel, party);
        Until(robot, () => asked, 110f, "a long one asks half way");
        Check(outings.WantsAnswer && outings.Recall(), "and can be called back");
        float read = dungeon.State.Research.Done[(int)dungeon.Research.Current];
        Until(robot, () => report != null, Outings.SecondsHome + 1f, "they come at once");
        Check(report.Recalled && report.Share > 0f && report.Share <= 0.5f && !report.HasOrnament, $"with no more than half ({report.Share:0.00})");
        Check(dungeon.State.Research.Done[(int)dungeon.Research.Current] > read, "which is still something for the library");

        dungeon.State.Outings.Spent.Clear();
        report = null;
        outings.Send(Errand.Convoy, party);
        Until(robot, () => outings.Phase == OutingPhase.Away, 60f, "off again");
        outings.Recall();
        Until(robot, () => report != null, Outings.SecondsHome + 1f, "called back at the gate");
        Check(report.Share == 0f && report.Gold == 0 && report.Wounded == 0, "they have nothing, and nothing happened to them");

        dungeon.State.Outings.Spent.Clear();
        dungeon.State.Outings.Offers.Add(Errand.Watchtower);
        report = null;
        asked = false;
        outings.Send(Errand.Watchtower, party);
        Until(robot, () => asked, 160f, "the watchtower is far enough to ask as well");
        outings.Recall();
        Until(robot, () => report != null, Outings.SecondsHome + 1f, "and they come home from there");
        Check(report.Raids <= 1 && dungeon.Heroes.WaveAfter == null, "half of its news is one raid, not two");

        // Without an answer they go on by themselves.
        dungeon.State.Outings.Spent.Clear();
        dungeon.State.Outings.Offers.Add(Errand.Watchtower);
        foreach (var creature in party) creature.Heal(1000);
        report = null;
        outings.Send(Errand.Watchtower, party);
        Until(robot, () => report != null, 60f + 150f + Outings.SecondsToAnswer, "left without an answer they finish it");
        if (report.Share > 0f) Check(dungeon.Heroes.NextWave != null && dungeon.Heroes.WaveAfter != null, "the watchtower tells of two raids");
        else dungeon.Heroes.ScoutAhead(2);

        var first = dungeon.Heroes.NextWave;
        var second = dungeon.Heroes.WaveAfter;
        dungeon.Heroes.Raid();
        Check(dungeon.Heroes.HeroCount == first.Members.Count && dungeon.Heroes.NextWave == second && dungeon.Heroes.WaveAfter == null, "and they come as it said");
    }

    static void OutingRiskChecks()
    {
        int home = 0, lost = 0, won = 0, taken = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            var robot = Camp(1, CreatureKind.Fly, Difficulty.Keeper, seed);
            var outings = robot.Dungeon.Outings;
            robot.Dungeon.State.Outings.Offers.Add(Errand.Watchtower);
            var party = Everybody(robot);
            Check(OutingCatalog.RiskOf(outings.OddsOf(Errand.Watchtower, party)) == Risk.Madness, "one gnat against the watchtower is madness");
            OutingReport report = null;
            outings.Returned += r =>
            {
                report = r;
                if (r.Home > 0) return;

                // The moment between the news and the books: a save made in it has to load.
                var saved = SaveGame.Read(SaveGame.Write(robot.Dungeon.Store()));
                Check(saved != null, "a save made as somebody is lost can be loaded");
                if (saved == null) return;

                var again = new RobotPlayer(Way("passive"), saved);
                RunFor(again, 0.2f);
                Check(again.Creatures.CreatureCount == 0, "and does not bring them back");
            };
            outings.Send(Errand.Watchtower, party);
            Until(robot, () => report != null, 280f, "and it is over one way or another");
            home += report.Home;
            lost += report.Lost.Count;
            if (report.Taken != null) taken++;
            if (report.Share > 0f) won++;
            RunFor(robot, 0.2f);
            Check(robot.Creatures.CreatureCount == report.Home && robot.Creatures.Fallen == report.Lost.Count, "whoever stayed up there is off the books");
        }

        Check(home + lost + taken == 12 && lost + taken > 1 && taken > 0 && won < 6, $"mad outings cost lives ({lost} of 12 lost, {taken} taken, {won} worked out)");

        var camp = Camp(5);
        var grudges = camp.Heroes.Chronicle.Waiting;
        int before = grudges.Count;
        bool back = false;
        camp.Dungeon.Outings.Returned += _ => back = true;
        camp.Dungeon.Outings.Send(Errand.Farm, Everybody(camp));
        Until(camp, () => back, 130f, "a farm is robbed");
        Check(grudges.Count == before + 1 && grudges[before].Grudge == CreatureKind.Troll, "and somebody up there will remember who it was");
    }

    static void OutingRaidChecks()
    {
        // Heroes in the doorway.
        var robot = Camp(3);
        var outings = robot.Dungeon.Outings;
        var party = Everybody(robot);
        bool off = false;
        outings.CalledOff += () => off = true;
        outings.Send(Errand.Farm, party);
        robot.Heroes.Raid();
        RunFor(robot, 1f);
        Check(off && outings.Phase == OutingPhase.None && party.TrueForAll(c => c.State != CreatureState.SettingOut), "a raid turns round whoever is not through the gate yet");
        Check(!outings.CanSend(Errand.Farm, party, out _), "and nobody sets out while it lasts");

        // And in the middle of a long one.
        var other = Camp(3);
        var trip = other.Dungeon.Outings;
        other.Dungeon.State.Outings.Offers.Add(Errand.Chapel);
        trip.Send(Errand.Chapel, Everybody(other));
        Until(other, () => trip.Phase == OutingPhase.Asking, 110f, "half way again");
        float left = trip.SecondsToAnswerLeft;
        other.Heroes.Raid();
        RunFor(other, 5f);
        Check(trip.Phase == OutingPhase.Asking && !trip.WantsAnswer && trip.SecondsToAnswerLeft >= left - 0.1f, "the question waits until the raid is over");
        Check(trip.GoOn() && trip.Phase == OutingPhase.Away, "though it may be answered");

        // Lifted on the way.
        var held = Camp(2);
        var two = Everybody(held);
        held.Dungeon.Outings.Send(Errand.Farm, two);
        held.Dungeon.Hand.TryGrab(two[0]);
        Until(held, () => held.Dungeon.Outings.Phase == OutingPhase.Away, 60f, "one lifted on the way does not keep the others");
        Check(held.Dungeon.Outings.Party.Count == 1 && !two[0].IsAway && two[1].IsAway, "who go without it");
    }

    static void OutingSaveChecks()
    {
        foreach (var phase in new[] { OutingPhase.Leaving, OutingPhase.Away, OutingPhase.Asking })
        {
            var robot = Camp(4);
            robot.Dungeon.State.Outings.Offers.Add(Errand.Chapel);
            robot.Dungeon.Ornaments.Receive(Ornament.Bell);
            robot.Dungeon.Ornaments.Place(Ornament.Bell, OpenFloor(robot.Dungeon));
            robot.Dungeon.Outings.Send(Errand.Chapel, Everybody(robot));
            Until(robot, () => robot.Dungeon.Outings.Phase == phase, 110f, $"a party is {phase}");

            string saved = SaveGame.Write(robot.Dungeon.Store());
            var state = SaveGame.Read(saved);
            Check(state != null, $"{phase}: what was written can be read");
            if (state == null) continue;

            var copy = new RobotPlayer(Way("passive"), state);
            Same(saved, SaveGame.Write(copy.Dungeon.Store()), $"{phase}: an outing saved half way loads as it was");
            RunFor(robot, 170f);
            RunFor(copy, 170f);
            Same(SaveGame.Write(robot.Dungeon.Store()), SaveGame.Write(copy.Dungeon.Store()), $"{phase}: and ends the same");
            Check(copy.Dungeon.Outings.Phase == OutingPhase.None && copy.Dungeon.Ornaments.Pieces.Count == 1, $"{phase}: with everybody home");
        }

        var away = Camp(2);
        away.Dungeon.Outings.Send(Errand.Farm, Everybody(away));
        Until(away, () => away.Dungeon.Outings.Phase == OutingPhase.Away, 60f, "away once more");
        string good = SaveGame.Write(away.Dungeon.Store());
        bool Refused(Action<GameState> damage)
        {
            var state = SaveGame.Read(good);
            damage(state);
            return SaveGame.Read(SaveGame.Write(state)) == null;
        }

        Check(!Refused(_ => { }), "a whole one is accepted");
        Check(Refused(s => s.Outings.Party.Clear()), "somebody away whom nobody waits for is refused");
        Check(Refused(s => s.Outings.Where = (Errand)40), "a place nobody has heard of is refused");
        Check(Refused(s => s.Map.Outings = false), "an outing where there are none is refused");
        Check(Refused(s => s.Ornaments.Stock = new int[2]), "a shelf cut short is refused");
        Check(Refused(s => s.Ornaments.Pieces.Add(new OrnamentPiece { Cell = new Vector2Int(-4, 0) })), "a statue off the map is refused");

        // From before there was any of it: the fields are simply not there.
        string old = SaveGame.Write(NewDungeon(MapKind.Hollow, 101, p => p.Outings = false).Store());
        foreach (var name in new[] { "Outings", "Ornaments" }) old = Without(old, name);
        var loaded = SaveGame.Read(old);
        Check(!old.Contains("\"Ornaments\"") && loaded != null, "a save from before outings still loads");
        if (loaded == null) return;
        var dungeon = new Dungeon(loaded, null);
        Check(!dungeon.Outings.Allowed && dungeon.Outings.Phase == OutingPhase.None && !dungeon.Ornaments.HasAny, "with nobody away");
    }

    /// <summary>A text of JSON with every object or value of that name cut out.</summary>
    static string Without(string json, string name)
    {
        for (int at; (at = json.IndexOf("\"" + name + "\":", StringComparison.Ordinal)) >= 0;)
        {
            int end = at + name.Length + 3, depth = 0;
            for (; depth > 0 || json[end] != ',' && json[end] != '}'; end++)
                if (json[end] == '{' || json[end] == '[') depth++;
                else if (json[end] == '}' || json[end] == ']') depth--;

            json = json[end] == ',' ? json.Remove(at, end + 1 - at) : json.Remove(json[at - 1] == ',' ? at - 1 : at, end - (json[at - 1] == ',' ? at - 1 : at));
        }

        return json;
    }

    static void OutingGentleChecks()
    {
        var robot = Camp(1, CreatureKind.Fly, Difficulty.Gentle);
        var outings = robot.Dungeon.Outings;
        robot.Dungeon.State.Outings.Offers.Add(Errand.Watchtower);
        var gnat = robot.Creatures.Creatures[0];
        bool asked = false;
        OutingReport report = null;
        outings.Asked += () => asked = true;
        outings.Returned += r => report = r;
        for (int trip = 1; trip <= 4; trip++)
        {
            robot.Dungeon.State.Outings.Spent.Clear();
            report = null;
            outings.Send(Errand.Watchtower, new[] { gnat });
            Until(robot, () => report != null, 240f, "a child's party comes home");
            Check(!asked && report.HasOrnament && report.Lost.Count == 0 && gnat.Health == gnat.MaxHealth && robot.Dungeon.Ornaments.InStock(Ornament.Fountain) == trip,
                  "unhurt, unasked and with something every time");
        }

        Check(robot.Heroes.Chronicle.Waiting.Count == 0, "and nobody bears it a grudge");
    }

    static Vector2Int OpenFloor(Dungeon dungeon) =>
        FindTile(dungeon, c => dungeon.Ornaments.At(c) == null && dungeon.Grid.IsConnectedToBase(c) && dungeon.Rooms.GetRoom(c) == RoomType.None, "free floor");

    static void OrnamentChecks()
    {
        var dungeon = NewDungeon();
        var ornaments = dungeon.Ornaments;
        var cell = OpenFloor(dungeon);
        Check(!ornaments.Place(Ornament.Statue, cell), "there is nothing to place yet");
        ornaments.Receive(Ornament.Statue);
        ornaments.Receive(Ornament.Statue);
        Check(!ornaments.Place(Ornament.Statue, dungeon.Grid.BaseCell) && !ornaments.Place(Ornament.Statue, new Vector2Int(0, 0)), "neither on the heart nor in the rock");
        int gold = dungeon.Economy.Gold;
        Check(ornaments.Place(Ornament.Statue, cell) && !ornaments.Place(Ornament.Statue, cell) && dungeon.Economy.Gold == gold, "one to a tile, and free");
        Check(dungeon.Rooms.CanBuild(cell.x, cell.y, RoomType.Treasury), "it does not stop anybody building there");
        dungeon.Rooms.Build(cell.x, cell.y, RoomType.Treasury);
        Check(ornaments.Pieces.Count == 0 && ornaments.InStock(Ornament.Statue) == 2, "and goes back on the shelf when they do");
        var next = OpenFloor(dungeon);
        ornaments.Place(Ornament.Statue, next);
        dungeon.Grid.Collapse(next);
        Check(ornaments.Pieces.Count == 0 && ornaments.InStock(Ornament.Statue) == 2, "nor is one lost under a fallen roof");
        var last = OpenFloor(dungeon);
        Check(ornaments.Place(Ornament.Statue, last) && ornaments.Take(last) && !ornaments.Take(last) && ornaments.InStock(Ornament.Statue) == 2, "it can be picked up again");
    }

    public static int OutingBalance()
    {
        OutingBalanceChecks();
        Console.WriteLine(_failures == 0 ? "All checks of what outings are worth passed." : $"{_failures} check(s) of what outings are worth FAILED.");
        return _failures == 0 ? 0 : 1;
    }

    /// <summary>
    /// Outings are a way to play and not the way to play: somebody who goes when there is time
    /// does as well as somebody who stays at home, and somebody who always goes buries several
    /// times as many. On the top difficulty there is then nobody left when it matters.
    /// </summary>
    static void OutingBalanceChecks()
    {
        var stays = PlayAll("balanced", Difficulty.Keeper, 101, 202);
        var sensible = PlayAll("raider", Difficulty.Keeper, 101, 202);
        var reckless = PlayAll("daredevil", Difficulty.Keeper, 101, 202);
        Check(sensible.won >= stays.won, $"going up when there is time costs no wins ({sensible.won} against {stays.won} of 2)");
        Check(reckless.dead > 3 * Math.Max(3, sensible.dead), $"always being up there costs the garrison ({reckless.dead} dead or taken against {sensible.dead})");
    }

    /// <summary>The other half of it, which runs beside the first.</summary>
    static void MercilessOutingChecks()
    {
        int held = PlayAll("balanced", Difficulty.Overlord, 202, 303).won, bare = PlayAll("daredevil", Difficulty.Overlord, 202, 303).won;
        Check(bare < held, $"and on the top difficulty the heart as well ({bare} against {held} of 2)");
    }

    static (int won, int dead) PlayAll(string name, Difficulty difficulty, params int[] seeds)
    {
        int won = 0, dead = 0;
        foreach (int seed in seeds)
        {
            var robot = new RobotPlayer(Way(name), new GameState(MapCatalog.Make(MapKind.Hollow, difficulty, seed)));
            robot.Play();
            Console.WriteLine("    " + robot.Describe());
            if (robot.Result == Outcome.Won) won++;
            dead += robot.Creatures.Fallen + robot.Taken;
        }

        return (won, dead);
    }
}
