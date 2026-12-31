// The campaign: twelve lands, what is different about each, who leads the raids in them, and what
// is carried from one to the next.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void StageThreeChecks()
    {
        LandChecks();
        PurseChecks();
        DarkChecks();
        LoudChecks();
        BreakerChecks();
        HuntressChecks();
        PaymasterChecks();
        CouncilChecks();
        MovingHeartChecks();
        CampaignChecks();
    }

    static RobotPlayer InLand(LandId land, Action<MapPlan> change = null, int seed = 77)
    {
        var plan = Lands.Plan(land, Difficulty.Keeper, seed);
        plan.Incidents = false;
        change?.Invoke(plan);
        return new RobotPlayer(Way("passive"), new GameState(plan));
    }

    static bool RunUntil(RobotPlayer robot, float seconds, Func<bool> done)
    {
        for (float t = 0f; t < seconds; t += 0.25f)
        {
            if (done()) return true;
            RunFor(robot, 0.25f);
        }

        return done();
    }

    static RobotPlayer Reloaded(RobotPlayer robot)
    {
        var state = SaveGame.Read(SaveGame.Write(robot.Dungeon.Store()));
        Check(state != null, "a run in the campaign can be written down and read back");
        return new RobotPlayer(Way("passive"), state);
    }

    // ---------------------------------------------------------------- the lands

    static void LandChecks()
    {
        var ways = new HashSet<(Goal, HeroKind, bool)>();
        var steps = new int[Lands.Steps];
        foreach (var land in Lands.All)
        {
            var plan = Lands.Plan(land, Difficulty.Keeper, 1);
            Check(ways.Add((plan.Goal, plan.Boss, plan.Storms)), $"{Lands.Get(land).Name} is won in a way of its own");
            steps[Lands.StepOf(land)]++;

            for (int seed = 1; seed <= 4; seed++)
            {
                var dungeon = InLand(land, null, seed * 131).Dungeon;
                var near = Diggable(dungeon.Grid);
                Check(near.Contains(dungeon.Rooms.HeroGateCell), $"{land} {seed}: the gate can be dug to");
                Check(dungeon.Rooms.HasPortal != plan.NoPortal && (plan.NoPortal || near.Contains(dungeon.Rooms.PortalCell)), $"{land} {seed}: so can the portal, where there is one");
                Check(dungeon.State.Finds.TrueForAll(f => near.Contains(f.Cell)), $"{land} {seed}: and everything buried");
                if (plan.Goal == Goal.Unearth)
                    Check(dungeon.State.Finds.FindAll(f => f.Radius > 0).Count >= plan.GoalAmount, $"{land} {seed}: enough chambers to win with");
                if (seed == 1) Check(SaveGame.Read(SaveGame.Write(dungeon.Store())) != null, $"{land}: can be saved");
                if (plan.Goal == Goal.MoveHeart)
                    Check(dungeon.State.Finds.Exists(f => f.Kind == FindKind.Refuge), $"{land} {seed}: somewhere to carry the heart");
            }
        }

        Check(string.Join(" ", steps) == "1 2 2 2 2 2 1", "one land to begin with, five choices of two, one to end with");
    }

    static void PurseChecks()
    {
        var robot = InLand(LandId.BarrenVein);
        var dungeon = robot.Dungeon;
        Check(FindGold(dungeon.Grid) == 0, "there is no gold in the rock of the Barren Vein");
        TunnelTo(dungeon, dungeon.Rooms.HeroGateCell);
        dungeon.Heroes.Raid();
        int before = dungeon.Spillage.Total;
        foreach (var hero in dungeon.Heroes.Heroes) hero.TakeDamage(9999, null);
        int fallen = dungeon.Heroes.HeroCount;
        RunFor(robot, 0.1f);
        Check(dungeon.Spillage.Total == before + fallen * dungeon.Plan.Purse, "but every hero who dies there leaves a purse");
        Check(dungeon.Director.Progress == fallen, "and counts towards winning");
    }

    static int FindGold(GridManager grid)
    {
        int seams = 0;
        for (int x = 0; x < grid.Width; x++)
        for (int z = 0; z < grid.Depth; z++)
            if (grid.GetTileState(x, z) == TileState.GoldSeam || grid.GetTileState(x, z) == TileState.GemSeam) seams++;
        return seams;
    }

    static void DarkChecks()
    {
        bool Notices(bool dark, bool post)
        {
            var robot = InLand(LandId.LightlessShaft, p => p.Dark = dark);
            var dungeon = robot.Dungeon;
            var gate = dungeon.Rooms.HeroGateCell;
            TunnelTo(dungeon, gate);
            if (post) dungeon.Rooms.Inherit(gate, 3, RoomType.GuardPost);
            // A tile of the way next to the gate stands in for a post there.
            if (post) TunnelPost(dungeon, gate);
            var creature = dungeon.Creatures.Welcome(CreatureKind.Troll, dungeon.Grid.BaseCell + new Vector2Int(2, 2));
            dungeon.Heroes.Raid();
            RunFor(robot, 0.2f);
            return creature.State == CreatureState.Fighting;
        }

        Check(Notices(false, false), "with torches a creature sees a hero come in at the gate");
        Check(!Notices(true, false), "without them it does not");
        Check(Notices(true, true), "unless a guard post lights the place");
        Check(InLand(LandId.LightlessShaft).Dungeon.Research.Knows(Topic.GuardPost), "which can be built there from the start");
    }

    static void TunnelPost(Dungeon dungeon, Vector2Int gate)
    {
        for (int x = -3; x <= 3; x++)
        for (int z = -3; z <= 3; z++)
            if (dungeon.Grid.IsDiggable(gate.x + x, gate.y + z)) dungeon.Grid.DigOut(gate.x + x, gate.y + z);
        dungeon.Rooms.Inherit(gate, 3, RoomType.GuardPost);
    }

    static void LoudChecks()
    {
        var robot = InLand(LandId.LightlessShaft);
        var dungeon = robot.Dungeon;
        Check(!dungeon.Heroes.GateReachable && dungeon.Heroes.SecondsToRaid < 0f, "nobody comes while nothing is stirred up");
        TunnelTo(dungeon, dungeon.State.Finds.Find(f => f.Radius > 0).Cell);
        Check(dungeon.Discoveries.ChambersOpened >= 1 && dungeon.Heroes.SecondsToRaid > 0f, "breaking into a chamber opens the gate");
        Check(RunUntil(robot, 40f, () => dungeon.Heroes.HeroCount > 0), "and a raid answers");
        Check(RunUntil(robot, 200f, () => dungeon.Heart.Damage > 0f), "which goes for the heart");
    }

    // ---------------------------------------------------------------- the commanders

    /// <summary>A land with the gate open and its commander just through it.</summary>
    static (RobotPlayer robot, HeroAI boss) Meet(LandId land, HeroKind kind, bool alone = true)
    {
        var robot = InLand(land, p => p.RaidsBeforeLord = 0);
        TunnelTo(robot.Dungeon, robot.Dungeon.Rooms.HeroGateCell);
        robot.Dungeon.Heroes.Raid();
        HeroAI boss = null;
        foreach (var hero in robot.Dungeon.Heroes.Heroes)
            if (hero.Kind == kind) boss = hero;
            else if (alone) hero.TakeDamage(9999, null);

        Check(boss != null && robot.Dungeon.Heroes.LordSent, $"{HeroCatalog.NameOf(kind)} leads the last raid");
        return (robot, boss);
    }

    static void BreakerChecks()
    {
        var (robot, boss) = Meet(LandId.GraniteMarch, HeroKind.Breaker);
        var dungeon = robot.Dungeon;

        // Shut the straight way, so that only rock is left to go through.
        for (int x = 0; x < dungeon.Grid.Width; x++)
        for (int z = 0; z < dungeon.Grid.Depth; z++)
        {
            var cell = new Vector2Int(x, z);
            int off = Math.Max(Math.Abs(x - dungeon.Grid.BaseCell.x), Math.Abs(z - dungeon.Grid.BaseCell.y));
            if (off >= 4 && off <= 6) dungeon.Grid.Collapse(cell);
        }

        Check(!dungeon.Grid.IsConnectedToBase(boss.CurrentCell), "the way in is gone");
        Check(RunUntil(robot, 120f, () => boss.IsTunnelling), "the Siege Master sets to the rock");
        var again = Reloaded(robot);
        Check(RunUntil(again, 120f, () => again.Dungeon.Heart.Damage > 0f), "and is at the heart before long, saved and loaded on the way");

        dungeon = InLand(LandId.GraniteMarch).Dungeon;
        for (int x = -4; x <= 4; x++)
        for (int z = -4; z <= 4; z++)
            if (Math.Max(Math.Abs(x), Math.Abs(z)) == 4) dungeon.Grid.Reshape(dungeon.Grid.BaseCell + new Vector2Int(x, z), TileState.Granite);
        Check(Tunnel.Route(dungeon.Grid, dungeon.Rooms.HeroGateCell, c => c == dungeon.Grid.BaseCell, 1, 3) == null, "granite all round is one thing no pick goes through");
    }

    static void HuntressChecks()
    {
        var (robot, boss) = Meet(LandId.PaleFen, HeroKind.Huntress);
        var dungeon = robot.Dungeon;
        dungeon.Creatures.Welcome(CreatureKind.Troll, boss.CurrentCell);
        Check(RunUntil(robot, 3f, () => boss.Tricks > 0), "the Huntress leaps clear of whoever is next to her");
        Check(Battlefield.InReach(boss, dungeon.Creatures.Creatures[0]) == false, "and lands out of reach");

        (robot, boss) = Meet(LandId.PaleFen, HeroKind.Huntress);
        var here = boss.CurrentCell;
        foreach (var side in Tunnel.Sides)
            if (robot.Dungeon.Grid.IsWalkable(here + side)) robot.Dungeon.Creatures.Welcome(CreatureKind.Beetle, here + side);
        robot.Dungeon.Creatures.Welcome(CreatureKind.Beetle, here);
        RunFor(robot, 0.2f);
        Check(boss.Tricks == 0, "surrounded, she has nowhere to go");
    }

    static void PaymasterChecks()
    {
        int Bribed(bool paid)
        {
            var (robot, boss) = Meet(LandId.CrownMint, HeroKind.Paymaster);
            for (int i = 0; i < 6; i++)
            {
                var creature = robot.Dungeon.Creatures.Welcome(CreatureKind.Troll, boss.CurrentCell);
                creature.Soul.Trait = Trait.Patient;
                if (!paid) creature.OnUnpaid();
            }

            RunFor(robot, HeroAI.SecondsBetweenBribes * 2f);
            return boss.Tricks;
        }

        Check(Bribed(false) >= 2, "the Paymaster buys the unpaid one after another");
        Check(Bribed(true) == 0, "and has nothing to say to the rest");
    }

    static void CouncilChecks()
    {
        var robot = InLand(LandId.MarshalsHill);
        var heroes = robot.Dungeon.Heroes;
        TunnelTo(robot.Dungeon, robot.Dungeon.Rooms.HeroGateCell);
        var met = new HashSet<HeroKind>();
        for (int wave = 0; wave <= robot.Dungeon.Plan.RaidsBeforeLord; wave++)
        {
            heroes.Raid();
            foreach (var hero in heroes.Heroes)
            {
                if (HeroCatalog.Commands(hero.Kind)) met.Add(hero.Kind);
                hero.TakeDamage(99999, null);
            }

            if (wave < robot.Dungeon.Plan.RaidsBeforeLord) Check(robot.Result == Outcome.Playing && !heroes.LordDefeated, "beating a guest is not the end of it");
            RunFor(robot, 0.1f);
        }

        Check(met.Count == 4, "all four commanders come to the last land");
        Check(robot.Result == Outcome.Won, "and the last of them ends it");
        GameClock.Stopped = false;
    }

    // ---------------------------------------------------------------- the heart on the move

    static void MovingHeartChecks()
    {
        var robot = InLand(LandId.RestlessHeart);
        var dungeon = robot.Dungeon;
        var refuge = dungeon.State.Finds.Find(f => f.Kind == FindKind.Refuge).Cell;
        Check(dungeon.Fog.IsExplored(refuge), "it is known where the heart has to go");
        Check(!dungeon.Heart.CanMove, "but not how, until somebody digs there");
        TunnelTo(dungeon, refuge);
        Check(dungeon.Heart.CanMove && dungeon.Heart.Move(), "then it can set out");
        Check(dungeon.Heroes.SecondsToRaid > 0f && dungeon.Heroes.SecondsToRaid <= 10f, "and they are coming for it");
        Check(!dungeon.Heart.CanMove, "there is no second thought");

        RunFor(robot, 6f);
        Check(dungeon.Heart.Cell != dungeon.Rooms.HeartCell && dungeon.Heart.WayDone > 0, "it is on its way");
        var again = Reloaded(robot);
        Check(again.Heart.Cell == robot.Heart.Cell && again.Heart.IsMoving && again.Heart.WayDone == robot.Heart.WayDone, "saving does not put it back");

        var broken = SaveGame.Read(SaveGame.Write(robot.Dungeon.Store()));
        broken.Heart.Destination = new Vector2Int(900, 0);
        Check(SaveGame.Read(SaveGame.Write(broken)) == null, "a heart on its way to nowhere is refused");

        // Somebody in the way.
        again.Dungeon.Heroes.Wake(again.Heart.Cell, HeroKind.Thief);
        var where = again.Heart.Cell;
        RunFor(again, 0.1f);
        Check(again.Heart.IsHeldUp, "nobody carries it past a hero");
        for (int i = 0; i < 400 && again.Result == Outcome.Playing; i++)
        {
            foreach (var hero in again.Heroes.Heroes) hero.TakeDamage(9999, null);
            RunFor(again, 0.5f);
        }

        Check(where != refuge && again.Heart.Cell == refuge && again.Result == Outcome.Won, "with the way clear it gets there, and that wins");
        GameClock.Stopped = false;

        Check(!NewDungeon().Heart.CanMove, "on any other map the heart stays where it is");
    }

    // ---------------------------------------------------------------- from land to land

    static void CampaignChecks()
    {
        var campaign = new Campaign(Difficulty.Keeper, 4242);
        Check(campaign.CanEnter(LandId.FirstDig) && !campaign.CanEnter(LandId.BarrenVein), "a campaign starts at the beginning");

        var state = campaign.Enter(LandId.FirstDig);
        var dungeon = new Dungeon(state, null);
        var kept = dungeon.Creatures.Welcome(CreatureKind.Troll, dungeon.Grid.BaseCell);
        kept.LevelUp();
        kept.LevelUp();
        kept.Soul.Remember("The first of them");
        dungeon.Creatures.Welcome(CreatureKind.Beetle, dungeon.Grid.BaseCell);
        dungeon.Heroes.Chronicle.OnEscaped(new HeroRecord { Name = "Osric Thorne" }, CreatureKind.Troll, 50);

        Check(!campaign.Conclude(dungeon.Store()), "a land still being fought over does not count");
        dungeon.Director.Finish(Outcome.Won);
        GameClock.Stopped = false;
        Check(campaign.Conclude(dungeon.Store()) && campaign.HasWon(LandId.FirstDig), "a land that is won does");
        Check(!campaign.Conclude(dungeon.Store()), "but only once");
        Check(campaign.Spoils.Creatures.Count == 2 && campaign.Spoils.Creatures[0].Level == 2 && campaign.Spoils.Upgrades.Count == 3, "there is something to choose from, best first");
        Check(!campaign.CanEnter(LandId.BarrenVein), "and no going on before it is chosen");

        Check(campaign.Save() && (campaign = Campaign.Load()) != null && campaign.Spoils != null, "closing the game before choosing loses nothing");
        Check(!campaign.Choose(0, Array.Find(Campaign.AllUpgrades, u => !campaign.Spoils.Upgrades.Contains(u))), "what was not offered cannot be had");
        var learned = campaign.Spoils.Upgrades[0];
        Check(campaign.Choose(0, learned) && campaign.Companion.Level == 2, "one creature and one upgrade come along");

        var next = new Dungeon(campaign.Enter(LandId.LightlessShaft), null);
        var friend = next.Creatures.Creatures[0];
        Check(friend.Soul.Name == kept.Soul.Name && friend.Level == 2 && friend.Soul.Memories.Contains("The first of them"), "the creature is the same one, memories and all");
        Check(next.Heroes.Chronicle.Waiting.Count == 1 && next.Heroes.Chronicle.Waiting[0].Name == "Osric Thorne", "so is the hero who got away");
        next.Heroes.Chronicle.CallBack().Level = 3;
        friend.LevelUp();
        Check(campaign.Data.Veterans[0].Level == 1 && campaign.Companion.Level == 2, "and trying a land again starts from the same place");
        Check(campaign.CanEnter(LandId.BarrenVein) && campaign.CanEnter(LandId.LightlessShaft) && !campaign.CanEnter(LandId.GraniteMarch), "there are two ways on");

        // Somebody else's victory.
        var stray = new GameState(Lands.Plan(LandId.BarrenVein, Difficulty.Keeper, 1)) { Result = Outcome.Won };
        Check(!campaign.Conclude(stray), "a land of another campaign does not count here");

        UpgradeChecks();
        LandReviewChecks();

        // Both sides of every fork, to the end.
        for (int side = 0; side < 2; side++)
        {
            var whole = new Campaign(Difficulty.Lazy, 5);
            while (!whole.IsOver)
            {
                var ways = Lands.OnStep(whole.Step);
                var run = whole.Enter(ways[side % ways.Count]);
                new Dungeon(run, null).Store();
                run.Result = Outcome.Won;
                Check(whole.Conclude(run), $"{run.Map.Land} is won");
                if (whole.Spoils != null) Check(whole.Choose(-1, whole.Spoils.Upgrades[0]), "and settled up, with nobody coming along");
                whole = Campaign.Read(Campaign.Write(whole.Data));
            }

            Check(whole.Data.Won.Count == 7 && whole.Data.Upgrades.Count == 6 && !whole.CanEnter(LandId.MarshalsHill), "seven lands and it is over");
        }

        foreach (var damage in new Action<CampaignData>[]
        {
            d => d.Version = 99, d => d.Won.Add(LandId.MarshalsHill), d => d.Won[0] = (LandId)77, d => d.Upgrades.Add((Upgrade)50),
            d => d.Companion.Kind = (CreatureKind)99, d => d.Companion.Level = 40, d => d.Veterans[0].Kind = (HeroKind)99, d => d.HasSpoils = true,
        })
        {
            var data = Campaign.Read(Campaign.Write(campaign.Data)).Data;
            damage(data);
            Check(Campaign.Read(Campaign.Write(data)) == null, "a damaged campaign is refused");
        }

        Check(Campaign.Read("") == null && Campaign.Read("{\"Version\":") == null, "so is half of one, or none");
    }

    /// <summary>What the review of this stage found.</summary>
    static void LandReviewChecks()
    {
        var campaign = new Campaign(Difficulty.Keeper, 11);
        var state = campaign.Enter(LandId.FirstDig);
        state.Heroes.HasNextWave = true;
        state.Heroes.NextWave.Members.Add(new HeroRecord { Name = "Edda", Level = 1 });
        state.Heroes.NextWave.Members.Add(new HeroRecord { Name = "Nobody yet", Level = 0 });
        state.Result = Outcome.Won;
        Check(campaign.Conclude(state) && campaign.Data.Veterans.Count == 1 && campaign.Data.Veterans[0].Name == "Edda", "a hero already announced for the next raid is not forgotten");

        campaign = new Campaign(Difficulty.Keeper, 11);
        campaign.Data.Won.Add(LandId.FirstDig);
        campaign.Data.Upgrades.Add(Upgrade.OldBooks);
        var land = campaign.Enter(LandId.LightlessShaft).Map;
        Check(!land.Known.Exists(t => Research.IsUseless(t, land.Banned)), "old books are about something of use");

        Check(InLand(LandId.DrownedStair, null, 77).Dungeon.State.Finds.Exists(f => f.Room == RoomType.Library), "the drowned stair has a library in its ruins");

        var robot = InLand(LandId.AshArena, p => p.Incidents = true, 77);
        var arena = robot.Dungeon;
        foreach (var cell in Tunnel.Route(arena.Grid, arena.Grid.BaseCell, c => c == arena.Rooms.PortalCell, 1, 1))
            if (arena.Grid.IsDiggable(cell.x, cell.y)) arena.Grid.DigOut(cell.x, cell.y);
        Check(RunUntil(robot, 3f, () => arena.Creatures.PortalConnected), "the portal of the arena is open");
        while (!arena.Creatures.IsFull) arena.Creatures.Welcome(CreatureKind.Beetle, arena.Grid.BaseCell);
        Check(!arena.Incidents.Begin(IncidentKind.Wanderer), "nobody asks for work where there is no room");

        var hill = InLand(LandId.MarshalsHill, null, 77).Dungeon;
        hill.State.Heroes.HasNextWave = true;
        hill.State.Heroes.NextWave.Members.Add(new HeroRecord { Name = "Huntress", Kind = HeroKind.Huntress });
        hill.State.Heroes.NextWave.Members.Add(new HeroRecord { Name = "Thief", Kind = HeroKind.Thief });
        hill.Heroes.Betray(true);
        Check(hill.Heroes.NextWave.Members.Count == 1 && hill.Heroes.NextWave.Members[0].Kind == HeroKind.Huntress, "a commander cannot be bought");
    }

    static void UpgradeChecks()
    {
        var plain = new Campaign(Difficulty.Keeper, 9);
        plain.Data.Won.Add(LandId.FirstDig);
        var rich = new Campaign(Difficulty.Keeper, 9);
        rich.Data.Won.Add(LandId.FirstDig);
        rich.Data.Upgrades.AddRange(Campaign.AllUpgrades);

        Dungeon one = new Dungeon(plain.Enter(LandId.LightlessShaft), null), two = new Dungeon(rich.Enter(LandId.LightlessShaft), null);
        int Gold(Dungeon d) => d.Economy.Gold + d.Spillage.Total;
        Check(Gold(two) == Gold(one) + 150, "a full coffer is full, even where it does not fit the heart");
        Check(two.Heart.MaxHealth == one.Heart.MaxHealth + 150 && two.Imps.Count == one.Imps.Count + 2, "stone heart and more hands");
        Check(two.Research.KnownCount == one.Research.KnownCount + 2, "old books");
        Check(two.Creatures.SpawnInterval < one.Creatures.SpawnInterval && two.Defences.TrapFactor > one.Defences.TrapFactor, "a loud portal and sharp traps");
        var cheap = two.Creatures.Welcome(CreatureKind.Troll, two.Grid.BaseCell);
        var dear = one.Creatures.Welcome(CreatureKind.Troll, one.Grid.BaseCell);
        cheap.Soul.Trait = dear.Soul.Trait = Trait.Patient;
        Check(cheap.Wage < dear.Wage && two.Creatures.WageBill < one.Creatures.WageBill, "fair wages");
    }

    /// <summary>
    /// The campaign played for real, one land after another, by robots that may try another way
    /// of playing where they lost: pwsh -File Tools/HeadlessTests/run.ps1 -Campaign 0 (or 1, for
    /// the other side of every fork). Takes a minute or two.
    /// </summary>
    public static int PlayCampaign(int side, bool trips)
    {
        var ways = new[] { "sentry", "barracks", "scholar", "drill", "horde", "balanced", "sorcerer" };
        var campaign = new Campaign(Difficulty.Keeper, 1000 + side);
        while (!campaign.IsOver)
        {
            var open = Lands.OnStep(campaign.Step);
            var land = open[side % open.Count];
            bool won = false;
            foreach (var way in ways)
            {
                var state = campaign.Enter(land);
                var plan = Way(way);
                plan.Raids = trips;
                var robot = new RobotPlayer(plan, state);
                robot.Play(45f);
                Console.WriteLine($"{land}: " + robot.Describe());
                if (!campaign.Conclude(robot.Dungeon.Store())) continue;
                won = true;
                break;
            }

            if (!won)
            {
                Console.WriteLine($"{land} was not won by anybody");
                return 1;
            }

            if (campaign.Spoils != null) campaign.Choose(campaign.Spoils.Creatures.Count > 0 ? 0 : -1, campaign.Spoils.Upgrades[0]);
        }

        Console.WriteLine("The campaign can be won.");
        return 0;
    }
}
