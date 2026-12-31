// The report on how a run was played: it changes nothing, misses nothing and can be read.
using System;
using DK;
using UnityEngine;

public static partial class TestHarness
{
    static void PlayLogChecks()
    {
        // The same run with somebody writing it down and without.
        string Played(bool logged)
        {
            var robot = new RobotPlayer(Way("balanced"), 77);
            if (logged) robot.Log = new PlayLog(robot.Dungeon);
            robot.Play(12f);
            if (logged)
            {
                string report = robot.Log.Report("test", 1920, 1080);
                Check(robot.Log.Data.Notes.Exists(n => n.What == Mark.Raid) && robot.Log.Data.Notes.Exists(n => n.What == Mark.Built && n.Number == (int)RoomType.Library), "raids and first rooms are written down");
                Check(robot.Log.Data.Gold.Count >= 12 && Math.Abs(robot.Log.Data.Real - robot.Dungeon.State.Elapsed) < 1f, $"and the gold of every minute ({robot.Log.Data.Gold.Count})");
                Check(robot.Log.Data.Lulls.Count == 0 && report.Contains("Usual frame 50 ms"), "somebody busy has no idle spells");
            }

            var state = robot.Dungeon.Store();
            state.Log = new PlayLogData();
            return SaveGame.Write(state);
        }

        Check(Played(true) == Played(false), "a run goes the same whether or not it is written down");

        var idle = new RobotPlayer(Way("passive"), 77);
        var log = new PlayLog(idle.Dungeon);
        void Wait(float seconds, bool acted = false, bool playing = true)
        {
            for (float t = 0f; t < seconds; t += 0.02f) log.Tick(0.02f, acted, playing);
        }

        Wait(20f);
        Wait(0.1f, true);
        Wait(20f);
        Wait(100f, false, false);
        Wait(20f);
        Check(log.Data.Lulls.Count == 0, "neither a short wait nor a menu is an idle spell");
        Check(log.Data.Real < 61f, "nor is time in a menu time played");
        Wait(25f);
        Check(log.Data.Lulls.Count == 1 && Math.Abs(log.Data.Lulls[0].Seconds - 45f) < 0.5f, "one that is still going on is in the report");
        log.Tick(500f, false, true);
        Check(log.Data.Lulls[0].Seconds < 46f && log.Data.Frames[PlayLog.Buckets - 1] == 0, "a tab that was away is neither idle nor slow");

        log.Advised(0);
        log.Advised(0);
        log.AdviceDone();
        Check(log.Data.Notes.FindAll(n => n.What == Mark.Guidance).Count == 1, "advice shown again is one step");
        Check(log.Report("test", 1, 1).Contains("followed to the end") && !log.Report("test", 1, 1).Contains("last one shown"), "and advice followed to the end is not where anybody got stuck");

        var again = new RobotPlayer(Way("passive"), SaveGame.Read(SaveGame.Write(idle.Dungeon.Store())));
        var resumed = new PlayLog(again.Dungeon);
        Check(resumed.Data.Lulls.Count == 1 && resumed.Data.Real == log.Data.Real && resumed.Data.Notes.Count == log.Data.Notes.Count, "all of it is in the save");
        Check(log.Sitting.Length == 32 && resumed.Sitting != log.Sitting, "a run gone on with is another sitting, so that neither report replaces the other");

        // The Sugar Kingdom is never sent, whatever the run looks like after it is loaded.
        Check(log.Data.Sendable && resumed.Data.Sendable, "a run logged from the start may be sent");
        resumed.Data.Sendable = false;
        var sealedOff = new RobotPlayer(Way("passive"), SaveGame.Read(SaveGame.Write(again.Dungeon.Store())));
        Check(!new PlayLog(sealedOff.Dungeon).Data.Sendable, "and one from the Sugar Kingdom never is, not even after a save");

        // A save from before there was a log.
        var old = idle.Dungeon.Store();
        old.Log = new PlayLogData();
        old.Elapsed = 600f;
        var late = new RobotPlayer(Way("passive"), SaveGame.Read(SaveGame.Write(old)));
        var begun = new PlayLog(late.Dungeon);
        begun.Tick(0.02f, true, true);
        Check(begun.Data.From == 600f && begun.Data.Gold.Count == 1 && begun.Report("test", 1, 1).Contains("Written down from 10:00"), "an older save starts its log where it is");
        Check(!begun.Data.Sendable, "and is not sent, for nobody knows how it was played");

        idle.Heart.TakeDamage(idle.Heart.MaxHealth / 2, null);
        Check(log.Data.Notes.FindAll(n => n.What == Mark.HeartDown).Count == 2, "wounds of the heart are told by the quarter");
        // Kept the moment it ends, as in the game, and not looked at afterwards.
        string kept = "";
        idle.Dungeon.Director.Ended += _ => kept = log.Report("test", 1, 1);
        idle.Heroes.Wake(idle.Dungeon.Grid.BaseCell + new Vector2Int(2, 0), HeroKind.Knight);
        var knight = idle.Heroes.Heroes[0];
        idle.Heart.TakeDamage(idle.Heart.MaxHealth, knight);
        Check(idle.Result == Outcome.Lost && kept.Contains("Heart broken by: Knight. Defenders left: 0, heroes inside: 1"), "and the report kept at the end knows who did it");

        string plain = log.Report("test", 1, 1);
        Lang.Sweet = true;
        Check(log.Report("test", 1, 1) == plain.Replace(", in English", ", in English, candy look") && Lang.Sweet, "the report is in plain words in the candy look");
        Lang.Sweet = false;
        PlayLog.Keep(plain);
        Check(PlayLog.Last == plain, "the last one is kept");

        foreach (bool polish in new[] { false, true })
        {
            Lang.Polish = polish;
            foreach (Mark mark in Enum.GetValues(typeof(Mark)))
                if (mark > Mark.GuidanceDone && PlayLog.Tell(new PlayNote { What = mark, Number = mark == Mark.Built ? (int)RoomType.Lair : 1 }).TrimEnd().EndsWith(":")) Check(false, mark + " can be told");
            Check(log.Report("test", 1, 1).Contains(polish ? "NIEUŻYTE" : "NEVER USED"), "the report is in the language of the game");
        }

        Lang.Polish = false;
    }
}
