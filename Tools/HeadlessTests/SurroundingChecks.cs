// What the world above makes of being robbed, and who is held up there.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void SurroundingChecks()
    {
        TwistChecks();
        PlunderChecks();
        CaptiveChecks();
        SurroundingSaveChecks();
        SurroundingCampaignChecks();
    }

    static WavePlan Company(params HeroKind[] kinds)
    {
        var plan = new WavePlan();
        foreach (var kind in kinds) plan.Members.Add(new HeroRecord { Name = "Edda", Kind = kind });
        return plan;
    }

    static int CountOf(WavePlan plan, HeroKind kind) => plan.Members.FindAll(m => m.Kind == kind).Count;

    /// <summary>Every place by itself, on a raid made for the purpose.</summary>
    static void TwistChecks()
    {
        WavePlan After(Errand errand, WavePlan plan, int wave = 0, HeroChronicle chronicle = null)
        {
            var around = new Surroundings();
            around.Plunder(errand, 0);
            return around.Bend(plan, wave, chronicle ?? new HeroChronicle(1));
        }

        var whole = new Surroundings().Bend(Company(HeroKind.Knight, HeroKind.Priest), 0, new HeroChronicle(1));
        Check(whole.Members.Count == 2 && whole.Twists.Count == 0 && !whole.Storm, "a world left alone sends what it always did");

        var farm = After(Errand.Farm, Company(HeroKind.Knight, HeroKind.Archer));
        Check(farm.Members.Count == 1 && farm.Twists.Contains(Twist.Fewer), "a robbed farm costs a raid one of its heroes");
        var hungry = new Surroundings();
        hungry.Plunder(Errand.Farm, 0);
        Check(hungry.Bend(Company(HeroKind.Knight), 0, new HeroChronicle(1)).Members.Count == 1, "but never the only one");
        Check(hungry.Bend(Company(HeroKind.Knight, HeroKind.Archer), 1, new HeroChronicle(1)).Members.Count == 1 &&
              hungry.Bend(Company(HeroKind.Knight, HeroKind.Archer), 2, new HeroChronicle(1)).Members.Count == 2, "it is owed until it can be paid, and then only once");
        var led = Company(HeroKind.Lord, HeroKind.Knight);
        led.Members[1].Level = 1;
        Check(After(Errand.Farm, led).Members.Count == 2, "neither a commander nor a veteran stays at home for it");

        var forge = After(Errand.Forge, Company(HeroKind.Knight, HeroKind.Archer));
        Check(forge.Members.Count == 2 && CountOf(forge, HeroKind.Sapper) == 1 && forge.Twists.Contains(Twist.BluntBlades), "without a forge they come with blunt blades and a sapper");
        Check(After(Errand.Forge, Company(HeroKind.Knight, HeroKind.Archer), Surroundings.RaidsToRebuild).Twists.Count == 0, "until it is rebuilt");

        var both = new Surroundings();
        both.Plunder(Errand.Forge, 0);
        var told = both.Bend(Company(HeroKind.Knight, HeroKind.Archer), 0, new HeroChronicle(1));
        both.Plunder(Errand.Farm, 0);
        both.Bend(told, Errand.Farm, 0, new HeroChronicle(1));
        Check(told.Members.Count == 1 && !told.Twists.Contains(Twist.WithSapper), "nobody warns of a sapper who stayed at home");

        var chronicle = new HeroChronicle(1);
        var pious = Company(HeroKind.Knight, HeroKind.Priest, HeroKind.Priest);
        pious.Members[1].Level = 2;
        var chapel = After(Errand.Chapel, pious, 0, chronicle);
        Check(CountOf(chapel, HeroKind.Priest) == 0 && chapel.Storm && chapel.Twists.Contains(Twist.NoPriests) && chapel.Twists.Contains(Twist.ForTheHeart), "without a chapel no priest comes, and the rest want the heart");
        Check(chronicle.Waiting.Count == 1 && chronicle.Waiting[0].Level == 2, "a priest with a past only comes later");

        Check(After(Errand.Convoy, Company(HeroKind.Knight)).Twists.Contains(Twist.LightSacks), "without wagons they carry less");
        Check(After(Errand.Watchtower, Company(HeroKind.Knight)).Twists.Contains(Twist.Late) &&
              After(Errand.Watchtower, Company(HeroKind.Knight), Surroundings.RaidsToRebuild).Twists.Contains(Twist.Early), "without a watchtower they come late, and with a new one early");

        foreach (Twist twist in Enum.GetValues(typeof(Twist))) Check(Surroundings.TextOf(twist).Length > 20, $"{twist} is explained");
    }

    /// <summary>Until the party is home from there. Wins every time, whatever the dice say.</summary>
    static OutingReport Rob(RobotPlayer robot, Errand errand)
    {
        var state = robot.Dungeon.State.Outings;
        if (!state.Offers.Contains(errand)) state.Offers.Add(errand);
        state.Spent.Remove(errand);
        foreach (var creature in robot.Creatures.Creatures) creature.Heal(1000);
        OutingReport report = null;
        void Note(OutingReport r) => report = r;
        robot.Dungeon.Outings.Returned += Note;
        Check(robot.Dungeon.Outings.Send(errand, Everybody(robot).GetRange(0, Math.Min(Outings.MostInParty, robot.Creatures.CreatureCount))), $"off to rob: {errand}");
        Until(robot, () => robot.Dungeon.Outings.Phase >= OutingPhase.Away, 60f, "they are through the gate");
        state.Odds = 2f;
        Until(robot, () => report != null, 60f + 150f + Outings.SecondsToAnswer, "and they come home");
        robot.Dungeon.Outings.Returned -= Note;
        return report;
    }

    static void PlunderChecks()
    {
        // The whole way, from the party that leaves to the hero who comes in.
        var robot = Camp(5);
        var heroes = robot.Heroes;
        var outings = robot.Dungeon.Outings;
        float guard = outings.GuardOf(Errand.Convoy);
        Check(Rob(robot, Errand.Convoy).Ruined && outings.RaidsToRebuild(Errand.Convoy) == Surroundings.RaidsToRebuild && outings.IsSpent(Errand.Convoy), "a robbed place lies in ruins");
        Check(outings.GuardOf(Errand.Convoy) > guard * 1.5f, "and the next wagon has an escort");
        Check(heroes.Chronicle.Waiting.Count == 0, "only a farm has a family");
        for (int raid = 1; raid <= Surroundings.RaidsToRebuild; raid++)
        {
            Check(!((List<Errand>)outings.Offers).Contains(Errand.Convoy) || raid == 1, $"nobody can be sent there before raid {raid}");
            heroes.Raid();
        }

        Check(outings.RaidsToRebuild(Errand.Convoy) == 0, "three raids later it stands again");

        // Already announced, and changed all the same.
        var told = Camp(5);
        told.Heroes.ScoutAhead(2);
        var before = told.Heroes.NextWave;
        float clock = told.Heroes.SecondsToRaid;
        Rob(told, Errand.Watchtower);
        Check(told.Heroes.SecondsToRaid > clock - 280f + told.Heroes.RaidInterval * 0.29f, "a raid on its way loses time as well");
        Check(told.Heroes.NextWave != before && told.Heroes.NextWave.Twists.Contains(Twist.Late) && told.Heroes.WaveAfter.Twists.Contains(Twist.Late), "and whoever shows it can say why");
        told.Heroes.Betray(true);
        Check(told.Heroes.NextWave.Twists.Contains(Twist.Late), "a bribe does not make anybody forget it");

        // What a hero has on them.
        (int damage, int loot) Meet(params Errand[] robbed)
        {
            var dungeon = NewDungeon();
            foreach (var errand in robbed) dungeon.Heroes.Plunder(errand);
            dungeon.Rooms.DepositAnywhere(1000);
            dungeon.Heroes.Raid();
            var data = dungeon.Store().Heroes.All[0];
            return (data.Damage, Mathf.RoundToInt(100f * data.Sack));
        }

        var usual = Meet();
        Check(Meet(Errand.Forge).damage < usual.damage && Meet(Errand.Forge).loot == 100, "a blunt blade does less damage");
        Check(Meet(Errand.Convoy).loot == 50 && Meet(Errand.Convoy).damage == usual.damage, "a light sack holds half");

        var stormed = NewDungeon();
        stormed.Heroes.Plunder(Errand.Chapel);
        stormed.Heroes.Raid();
        Check(stormed.Heroes.IsStormed, "for a chapel they go for the heart");
        stormed.Heroes.Raid();
        Check(!stormed.Heroes.Heroes[stormed.Heroes.HeroCount - 1].IsStorming, "once");

        // Nothing of the kind in a child's world.
        var gentle = Camp(3, CreatureKind.Troll, Difficulty.Gentle);
        var visit = Rob(gentle, Errand.Chapel);
        Check(visit.HasOrnament && !visit.Ruined && gentle.Dungeon.Outings.RaidsToRebuild(Errand.Chapel) == 0, "a visit leaves everything standing");
    }

    /// <summary>A camp with one of its own in a cell up there.</summary>
    static RobotPlayer Bereft(int others)
    {
        for (int seed = 1; seed < 60; seed++)
        {
            var robot = Camp(1, CreatureKind.Fly, Difficulty.Keeper, seed);
            robot.Dungeon.State.Outings.Offers.Add(Errand.Watchtower);
            OutingReport report = null;
            robot.Dungeon.Outings.Returned += r => report = r;
            robot.Dungeon.Outings.Send(Errand.Watchtower, Everybody(robot));
            Until(robot, () => report != null, 280f, "a gnat goes to the watchtower");
            if (report.Taken == null) continue;

            var saved = SaveGame.Read(SaveGame.Write(robot.Dungeon.Store()));
            Check(saved != null && saved.Outings.HasCaptive, "somebody taken is in the save at once");
            RunFor(robot, 0.2f);
            Check(robot.Creatures.CreatureCount == 0 && robot.Creatures.Fallen == 0 && report.Lost.Count == 0, "and off the books, but not among the dead");
            for (int i = 0; i < others; i++) robot.Creatures.Welcome(CreatureKind.Troll, robot.Dungeon.Grid.BaseCell + new Vector2Int(2, 0));
            RunFor(robot, 1f);
            return robot;
        }

        Check(false, "in sixty tries somebody is taken alive");
        return null;
    }

    static void CaptiveChecks()
    {
        var robot = Bereft(5);
        var outings = robot.Dungeon.Outings;
        string name = outings.Captive.Soul.Name;
        Check(((List<Errand>)outings.Offers).Contains(Errand.Rescue) && outings.RaidsToRescue == Outings.RaidsToTurn, "there is somebody to get out");
        robot.Heroes.Raid();
        Check(outings.Offers.Count == Outings.Places && ((List<Errand>)outings.Offers).Contains(Errand.Rescue) && outings.RaidsToRescue == Outings.RaidsToTurn - 1, "still, after a raid, and with less time");

        var free = Bereft(5);
        outings = free.Dungeon.Outings;
        name = outings.Captive.Soul.Name;
        var report = Rob(free, Errand.Rescue);
        Check(report.Rescued == name && outings.Captive == null && !((List<Errand>)outings.Offers).Contains(Errand.Rescue), "and got out");
        Check(Everybody(free).Exists(c => c.Soul.Name == name && c.Kind == CreatureKind.Fly) && free.Creatures.CreatureCount == 6, "it is the same one");
        Check(!report.Ruined && !report.HasOrnament && report.Gold == 0, "and that is all there is to bring");

        // Left where it is.
        var lost = Bereft(0);
        outings = lost.Dungeon.Outings;
        name = outings.Captive.Soul.Name;
        var soul = outings.Captive.Soul;
        soul.Kills = 7;
        // Somebody else of the same trade waits as well, and neither may take the other's place.
        lost.Heroes.Chronicle.Wrong(HeroKind.Knight, CreatureKind.Troll, new Dice(3));
        var cousin = lost.Heroes.Chronicle.Waiting[0];
        HeroRecord turned = null;
        outings.Turned += who => turned = who;
        for (int raid = 0; raid < Outings.RaidsToTurn; raid++) lost.Heroes.Raid();
        Check(turned != null && turned.Name == name && turned.HasPast && turned.Past == CreatureKind.Fly && outings.Captive == null, "whom nobody comes for changes sides");
        Check(!((List<Errand>)outings.Offers).Contains(Errand.Rescue) && outings.Offers.Count == Outings.Places, "and there is no cell to open any more");
        lost.Heroes.ScoutAhead(1);
        Check(lost.Heroes.NextWave.Members.Contains(turned), "it comes with the next raid there is");
        var crowd = new HeroChronicle(1);
        crowd.PutOff(turned);
        crowd.PutOff(cousin);
        var both = new WavePlanner(1, crowd).Plan(0, false);
        Check(both.Members.Contains(turned) && both.Members.Contains(cousin), "and nobody with a past is taken for a stranger");
        var back = lost.Creatures.Convert(turned, lost.Dungeon.Grid.BaseCell + new Vector2Int(2, 0));
        Check(back.Kind == CreatureKind.Fly && back.Soul.Name == name && back.Soul.Kills == 7 && back.Soul.Trait == soul.Trait, "and talked round again is what it was");
    }

    static void SurroundingSaveChecks()
    {
        var robot = Bereft(4);
        robot.Heroes.Plunder(Errand.Forge);
        robot.Heroes.Plunder(Errand.Convoy);
        robot.Heroes.ScoutAhead(2);
        robot.Heroes.Raid();
        robot.Dungeon.Outings.Send(Errand.Rescue, Everybody(robot));
        RunFor(robot, 3f);
        string saved = SaveGame.Write(robot.Dungeon.Store());
        var state = SaveGame.Read(saved);
        Check(state != null, "a robbed world can be saved");
        var copy = new RobotPlayer(Way("passive"), state);
        Same(saved, SaveGame.Write(copy.Dungeon.Store()), "and loads as it was");
        RunFor(robot, 120f);
        RunFor(copy, 120f);
        Same(SaveGame.Write(robot.Dungeon.Store()), SaveGame.Write(copy.Dungeon.Store()), "and goes on the same");

        bool Refused(Action<GameState> damage)
        {
            var broken = SaveGame.Read(saved);
            damage(broken);
            return SaveGame.Read(SaveGame.Write(broken)) == null;
        }

        Check(Refused(s => s.Outings.Sites = new SiteData[2]), "a world with places missing is refused");
        Check(Refused(s => s.Outings.HasCaptive = false), "a cell with nobody in it is refused");
        Check(Refused(s => s.Outings.Captive.Kind = (CreatureKind)99), "so is a captive of no kind");
        Check(Refused(s => s.Heroes.NextWave.Twists.Add((Twist)99)), "and a twist nobody has heard of");

        // The version before this one knew neither ruins nor cells.
        string old = SaveGame.Write(Camp(2).Dungeon.Store());
        foreach (var name in new[] { "Sites", "HasCaptive", "Captive", "CaptiveUntil", "Twists", "Sack", "HasPast", "Past" }) old = Without(old, name);
        var loaded = SaveGame.Read(old);
        Check(!old.Contains("\"Sites\"") && loaded != null, "a save from before the world had a memory still loads");
        if (loaded == null) return;
        var dungeon = new Dungeon(loaded, null);
        dungeon.Heroes.Plunder(Errand.Farm);
        Check(dungeon.Outings.RaidsToRebuild(Errand.Farm) == Surroundings.RaidsToRebuild, "and has one from then on");
    }

    static void SurroundingCampaignChecks()
    {
        var without = new[] { LandId.FirstDig, LandId.BesiegedHall, LandId.SilentPortal };
        foreach (var land in Lands.All)
            Check(Lands.Plan(land, Difficulty.Keeper, 5).Outings == (Array.IndexOf(without, land) < 0), $"{land}: a way up where the rules of the land leave one");
    }
}
