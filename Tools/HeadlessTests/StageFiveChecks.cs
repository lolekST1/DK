// Reasons to come back: runs without end, the daily map, burdens, the chronicle and the records.
using System;
using System.Collections.Generic;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void StageFiveChecks()
    {
        BurdenChecks();
        EndlessChecks();
        DailyChecks();
        AnnalsChecks();
        PlayLogChecks();
        RecordsChecks();
        GentleChecks();
        SweetChecks();
    }

    /// <summary>The candy look says everything in its own words, and changes nothing else.</summary>
    static void SweetChecks()
    {
        string plan = JsonUtility.ToJson(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77));
        string said = MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77).GoalText;

        // An entry nobody asks for any more is one whose original has been reworded.
        var sources = new System.Text.StringBuilder();
        foreach (string file in System.IO.Directory.GetFiles(System.IO.Path.Combine(Environment.CurrentDirectory, "Assets", "Scripts"), "*.cs", System.IO.SearchOption.AllDirectories))
            if (!file.EndsWith("SweetTalk.cs")) sources.Append(System.IO.File.ReadAllText(file));
        string all = sources.ToString();
        foreach (string text in SweetTalk.Known)
            Check(all.IndexOf("\"" + text + "\"", StringComparison.OrdinalIgnoreCase) >= 0, $"the game still says \"{text}\"");

        Lang.Sweet = true;
        try
        {
            Check(JsonUtility.ToJson(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77)) == plan, "the look leaves the rules alone");
            Check(Lang.T("Knight", "Rycerz") == "Sir Forkalot" && Lang.T("needs 50 gold", "potrzeba 50 sztuk złota") == "needs 50 sweets", "texts are sweet");
            Lang.Polish = true;
            Check(Lang.T("needs 50 gold", "potrzeba 50 sztuk złota") == "potrzeba 50 cukierków", "in Polish too");
            Check(Lang.T("x", "Bohaterowie idą po serce lochu, a stwory śpią w legowiskach") == "Smakosze idą po ciasto zakątka, a słodziaki śpią w łóżkach", "word by word where there is no text of its own");
            Check(Speech.Aloud("<size=30><color=#ffcc61>Misia</color></size>\nŁasuch, 40/60 zdrowia") == "Misia. Łasuch, 40 z 60 zdrowia", "read out without the markup");
            Check(Speech.Aloud("Pościel łóżka [3], bo nikt się nie wprowadzi.\nZa 22s") == "Pościel łóżka, bo nikt się nie wprowadzi. Za 22 sekundy", "nor the keys and shorthand");
            Check(Speech.Aloud(null) == "" && Speech.Aloud(" \n ") == "", "nothing to read is no trouble");
            foreach (string text in SweetTalk.Known)
                foreach (string grim in new[] { "krew", "krwi", "zabij", "zabit", "śmier", "poleg", "trup", "złot", "loch" })
                    Check(Lang.T(text, "").IndexOf(grim, StringComparison.OrdinalIgnoreCase) < 0, $"nothing grim about \"{Lang.T(text, "")}\"");
        }
        finally
        {
            (Lang.Sweet, Lang.Polish) = (false, false);
        }

        Check(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77).GoalText == said, "and without the look they are what they were");
    }

    /// <summary>The level for children: whatever comes, nothing is lost for good.</summary>
    static void GentleChecks()
    {
        foreach (var land in Lands.All) Check(Lands.Plan(land, Difficulty.Gentle, 3).Gentle, $"{land} can be had the gentle way");
        Check(!MapCatalog.Make(MapKind.Hollow, Difficulty.Lazy, 5).Gentle, "and only by whoever asks for it");

        // Nobody plays at all, and it still cannot be lost.
        var idle = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Hollow, Difficulty.Gentle, 101, true, None)));
        Check(!idle.Dungeon.Plan.Endless, "a run nobody can lose still has a last raid");
        var heart = idle.Dungeon.Heart;
        heart.TakeDamage(100000, null);
        Check(heart.IsAlive && idle.Result == Outcome.Playing, "the heart gives way to its last point and no further");
        RunFor(idle, 70f);
        Check(heart.Health == heart.MaxHealth, "and grows back");

        var creature = idle.Dungeon.Creatures.Welcome(CreatureKind.Beetle, idle.Dungeon.Grid.BaseCell);
        creature.TakeDamage(100000, null);
        RunFor(idle, 0.2f);
        Check(creature.IsAlive && creature.IsResting && !idle.Dungeon.Battlefield.IsPresent(creature), "a beaten creature is in bed, and nobody can reach it");
        Check(!creature.CanBeGrabbed && creature.Wage == 0 && !creature.TakeBribe(), "it is left in peace, wants no wages and cannot be bought");
        var again = Reloaded(idle);
        var same = again.Dungeon.Creatures.Creatures[0];
        Check(same.IsResting && !again.Dungeon.Battlefield.IsPresent(same), "and so it is after loading");
        RunFor(again, 60f);
        Check(!same.IsResting && same.Health * 2 > same.MaxHealth && again.Dungeon.Battlefield.IsPresent(same), "then it is up again");
        for (int i = 0; i < 5; i++) same.OnUnpaid();
        Check(same.Anger == 0f && again.Dungeon.Creatures.Fallen == 0, "and nothing makes it angry");

        // Played through: the last raid comes, is beaten, and nobody was lost on the way.
        foreach (var kind in new[] { MapKind.Hollow, MapKind.Miser })
        {
            var robot = new RobotPlayer(Way("barracks"), new GameState(MapCatalog.Make(kind, Difficulty.Gentle, 101)));
            robot.Play(60f);
            Console.WriteLine("    " + robot.Describe());
            Check(robot.Result == Outcome.Won, $"the gentle way through {kind} ends well");
            Check(robot.Dungeon.Creatures.Fallen + robot.Dungeon.Creatures.Departed == 0, "with everybody still there");
        }

        var lonely = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(MapKind.Miser, Difficulty.Gentle, 101)));
        lonely.Play(45f);
        Check(lonely.Result != Outcome.Lost, "and whoever does nothing at all does not lose either");
    }

    static readonly Burden[] None = new Burden[0];

    static MapPlan Under(params Burden[] burdens) => MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77, false, burdens);

    static void BurdenChecks()
    {
        var free = Under();
        Check(SaveGame.Write(new GameState(free)) == SaveGame.Write(new GameState(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 77))), "without burdens a map is what it always was");
        foreach (var burden in Burdens.All)
        {
            var plan = Under(burden);
            plan.Burdens.Clear();
            Check(JsonUtility.ToJson(plan) != JsonUtility.ToJson(free), $"{Burdens.NameOf(burden)} changes something");
            Check(Burdens.WorthOf(burden) > 0, "and is worth something");
        }

        Check(Under(Burden.Greed, Burden.Greed).WageFactor == Under(Burden.Greed).WageFactor, "nobody takes the same burden twice");
        var robot = new RobotPlayer(Way("passive"), new GameState(Under(Burden.Unlettered)));
        Check(!robot.Dungeon.Rooms.CanBuild(robot.Dungeon.Grid.BaseCell.x + 2, robot.Dungeon.Grid.BaseCell.y, RoomType.Library, out _), "without books there is no library");

        // All of them at once, on every map, is hard but has to be a map.
        foreach (var kind in MapCatalog.All)
        {
            var all = new RobotPlayer(Way("passive"), new GameState(MapCatalog.Make(kind, Difficulty.Overlord, 5, true, Burdens.All)));
            RunFor(all, 5f);
            Check(all.Result == Outcome.Playing && all.Dungeon.Plan.Endless == MapCatalog.CanBeEndless(kind), $"every burden at once on {MapCatalog.NameOf(kind)}");
        }
    }

    static RobotPlayer Endless(int seed = 77, bool council = false)
    {
        var plan = MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, seed, true, council ? new[] { Burden.Council } : None);
        plan.Incidents = false;
        return new RobotPlayer(Way("passive"), new GameState(plan));
    }

    static void EndlessChecks()
    {
        var robot = Endless();
        var heroes = robot.Heroes;
        var sizes = new List<int>();
        var strength = new List<int>();
        int commanders = 0;
        bool storms = false;
        int arrived = 0, cut = 0;
        heroes.RaidArrived += _ => arrived++;
        heroes.WaveArrived += wave =>
        {
            sizes.Add(wave.Members.Count);
            cut += wave.Members.Count - arrived;
            arrived = 0;
            strength.Add(heroes.Heroes[heroes.HeroCount - 1].MaxHealth);
            commanders += wave.Members.FindAll(m => HeroCatalog.Commands(m.Kind)).Count;
            storms |= wave.Storm;
        };
        for (int i = 0; i < 30; i++)
        {
            heroes.Raid();
            for (int h = heroes.HeroCount - 1; h >= 0; h--) heroes.Heroes[h].TakeDamage(100000, null);
            RunFor(robot, 0.1f);
        }

        Check(robot.Result == Outcome.Playing && !heroes.LordSent, "thirty raids and four commanders later nothing is over");
        Check(commanders == 6, $"every fifth raid is led by somebody ({commanders} of 30)");
        Check(storms, "and later ones go for the heart");
        Check(sizes[29] >= sizes[19] && sizes[19] > sizes[9], $"raids go on growing ({sizes[9]}, {sizes[19]}, {sizes[29]})");
        Check(cut == 0, $"and nobody is announced who does not come ({cut})");
        Check(strength[28] > strength[8] * 1.5f, "and so does everybody in them");

        // Whoever never opens the gate is called on all the same.
        var idle = Endless(78);
        Check(RunUntil(idle, 560f, () => idle.Heroes.WavesSent > 0), "nobody sits it out behind a closed gate");

        var again = Reloaded(robot);
        Check(again.Dungeon.Plan.Endless && again.Heroes.Endless && again.Heroes.WavesSent == 30, "a run without end goes on after loading");

        // And however well it is played, it ends.
        var best = new RobotPlayer(Way("barracks"), new GameState(MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 101, true, None)));
        best.Play(120f);
        Console.WriteLine("    " + best.Describe() + $" fame {Records.FameOf(best.Dungeon.State)}");
        Check(best.Result == Outcome.Lost, "a run without end ends in the only way it can");
        Check(best.Heroes.WavesSent > 8, $"but not before there was something to tell ({best.Heroes.WavesSent} raids)");
    }

    static void DailyChecks()
    {
        Check(JsonUtility.ToJson(MapCatalog.Daily(360)) == JsonUtility.ToJson(MapCatalog.Daily(360)), "the daily map is the same for everybody");
        var kinds = new HashSet<MapKind>();
        var burdens = new HashSet<Burden>();
        var seeds = new HashSet<int>();
        for (int day = 1; day <= 60; day++)
        {
            var plan = MapCatalog.Daily(day);
            kinds.Add(plan.Kind);
            seeds.Add(plan.Seed);
            burdens.UnionWith(plan.Burdens);
            if (plan.Burdens.Count != 2 || !plan.Endless || plan.Day != day) Check(false, $"day {day} is a daily map");
        }

        Check(kinds.Count == 4 && burdens.Count == Burdens.All.Length && seeds.Count == 60, $"two months of them show everything there is ({kinds.Count} maps, {burdens.Count} burdens, {seeds.Count} seeds)");
        Check(Records.DayOf(new DateTime(2026, 12, 26, 23, 59, 0, DateTimeKind.Utc)) + 1 == Records.DayOf(new DateTime(2026, 12, 27, 0, 0, 0, DateTimeKind.Utc)), "and it changes at midnight");
    }

    static void AnnalsChecks()
    {
        var robot = WithPrison(2, out _);
        var state = robot.Dungeon.State;
        Beat(robot, HeroKind.Archer);
        Check(robot.Dungeon.Prison.Captives.Count == 1 && state.Annals.Count == 0, "nobody is written off who only went to a cell");
        Beat(robot, HeroKind.Archer);
        Beat(robot, HeroKind.Lord);
        Check(state.Annals.Exists(e => e.What == Deed.FirstBlood) && state.Annals.Exists(e => e.What == Deed.CommanderSlain), "the chronicle tells of the first and of the greatest");
        robot.Dungeon.Prison.Ransom(robot.Dungeon.Prison.Captives[0].Cell);
        Check(state.Annals.Exists(e => e.What == Deed.Ransomed && e.Number == Prison.RansomPerLevel), "and of gold that changed hands");
        robot.Heart.TakeDamage(robot.Heart.MaxHealth * 3 / 5, null);
        Check(!state.Annals.Exists(e => e.What == Deed.HeartHalved), "a heart in danger is not a story yet");
        Beat(robot, HeroKind.Lord);
        Beat(robot, HeroKind.Lord);
        Check(state.Annals.FindAll(e => e.What == Deed.HeartHalved).Count == 1, "one that lived through it is told of once");

        var again = Reloaded(robot);
        Check(again.Dungeon.State.Annals.Count == state.Annals.Count, "and all of it is in the save");

        for (int i = 0; i < 60; i++)
        {
            Beat(robot, HeroKind.Thief).ToString();
            state.Annals.Add(new Entry { What = Deed.CreatureLeft, Who = "Gnash", Weight = 2 });
        }

        robot.Heart.TakeDamage(1, null);
        Beat(robot, HeroKind.Huntress);
        var told = Annals.Highlights(state);
        Check(told.Count == Annals.Told && told.Exists(e => e.What == Deed.CommanderSlain) && told.Exists(e => e.What == Deed.HeartHalved), "the page at the end has the best of it");
        var war = new GameState(Under());
        for (int i = 0; i < 20; i++) war.Annals.Add(new Entry { What = Deed.CreatureFell, Weight = 8, At = i });
        war.Annals.Add(new Entry { What = Deed.Found, Weight = 4, At = 21 });
        war.Annals.Add(new Entry { What = Deed.AllRead, Weight = 5, At = 22 });
        Check(Annals.Highlights(war).FindAll(e => e.What != Deed.CreatureFell).Count == 2, "and is not all about one thing");
        foreach (bool polish in new[] { false, true })
        {
            Lang.Polish = polish;
            foreach (Deed deed in Enum.GetValues(typeof(Deed)))
                if (string.IsNullOrEmpty(Annals.Tell(new Entry { What = deed, Who = "Berta Oakes", Number = 1 }))) Check(false, deed + " can be told");
            foreach (Feat feat in Enum.GetValues(typeof(Feat)))
                if (string.IsNullOrEmpty(Records.NameOf(feat)) || string.IsNullOrEmpty(Records.BlurbOf(feat))) Check(false, feat + " has a name");
        }

        Lang.Polish = false;
    }

    static GameState Finished(MapPlan plan, Outcome outcome, int raids, int slain = 0)
    {
        var state = new GameState(plan) { Result = outcome };
        state.Heroes.WavesSent = raids;
        state.Heroes.Repelled = slain;
        state.Heart.Health = outcome == Outcome.Won ? 1 : 0;
        state.Heart.MaxHealth = 900;
        return state;
    }

    static void RecordsChecks()
    {
        var plan = Under();
        Check(Records.FameOf(Finished(plan, Outcome.Lost, 6, 4)) == 5 * 40 + 40, "the raid that broke the heart was not lived through");
        Check(Records.FameOf(Finished(Under(Burden.Dark, Burden.Greed), Outcome.Won, 11)) == (11 * 40 + 500) * 150 / 100, "burdens are paid for in fame");
        Check(Records.FameOf(Finished(plan, Outcome.Won, 500, 900)) == 11 * 40 + 500 + 500, "waiting about in a run with an end is worth nothing");

        var book = new Records();
        var first = book.Settle(Finished(plan, Outcome.Won, 11));
        Check(first.IsRecord && first.NewFeats.Contains(Feat.FirstWin) && !first.NewFeats.Contains(Feat.Unscathed), "the first win goes into the book");
        var worse = book.Settle(Finished(plan, Outcome.Lost, 3));
        Check(!worse.IsRecord && worse.NewFeats.Count == 0 && worse.Before == first.Fame && book.Data.Bests.Count == 1, "a worse one does not");
        var endless = MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, 1, true, None);
        Check(book.Settle(Finished(endless, Outcome.Lost, 17)).NewFeats.Contains(Feat.FifteenRaids) && book.BestOf(MapKind.Hollow, true).Raids == 16, "a run without end has a record of its own");
        foreach (var kind in MapCatalog.All) book.Settle(Finished(MapCatalog.Make(kind, Difficulty.Keeper, 1), Outcome.Won, 11));
        Check(book.Data.Feats.Contains(Feat.EveryMap) && book.Data.Feats.Contains(Feat.Dethroned), "every map won is a feat");

        var lazy = book.Settle(Finished(MapCatalog.Make(MapKind.Hollow, Difficulty.Lazy, 1, true, None), Outcome.Lost, 20));
        Check(!lazy.IsRecord && book.BestOf(MapKind.Hollow, true).MostRaids == 19 && book.BestOf(MapKind.Hollow, true).Raids == 16, "the longest run and the best one need not be the same");
        var jail = Finished(plan, Outcome.Lost, 1, 6);
        jail.Prison.Freed = 5;
        Check(Records.FameOf(jail) == 10, "beating the same captive over and over is worth nothing");

        // --- days -----------------------------------------------------------
        book.Settle(Finished(MapCatalog.Daily(10), Outcome.Lost, 9));
        int fame = book.Data.DayFame;
        book.Settle(Finished(MapCatalog.Daily(10), Outcome.Lost, 4));
        Check(book.Data.DayFame == fame && book.Data.DaysPlayed == 1, "a day counts once, by its best try");
        book.Settle(Finished(MapCatalog.Daily(11), Outcome.Lost, 2));
        Check(book.Data.Day == 11 && book.Data.DaysInRow == 2 && book.Data.DayFame < fame, "every day starts from nothing");
        var late = book.Settle(Finished(MapCatalog.Daily(10), Outcome.Lost, 30));
        Check(late.Late && !late.IsRecord, "and says so");
        Check(book.Data.Day == 11 && book.Data.DaysPlayed == 2, "yesterday is over");
        book.Settle(Finished(MapCatalog.Daily(14), Outcome.Lost, 2));
        Check(book.Data.DaysInRow == 1 && book.Data.Bests.Count == MapCatalog.All.Length + 1, "a missed day breaks the row, and none of them touch the other records");

        // --- keeping it -----------------------------------------------------
        Check(book.Save() && Records.Write(Records.Load().Data) == Records.Write(book.Data), "the book is there next time");
        Check(Records.Read("{ torn").Data.Bests.Count == 0, "a torn book is a new one");
        Check(Records.Read(Records.Write(book.Data).Replace("\"Feats\":[", "\"Feats\":[99,")).Data.Feats.Count == book.Data.Feats.Count, "and one odd line does not cost the rest");
    }
}
