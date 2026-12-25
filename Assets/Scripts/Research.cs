using System;
using System.Collections.Generic;
using static DK.Lang;

namespace DK
{
    public enum Topic
    {
        TrainingRoom,
        Lightning,
        Workshop,
        Heal,
        GuardPost,
        Rally,
        IronDoor,
        FireTrap,
    }

    /// <summary>
    /// What the library has worked out so far. The player picks what comes next; left alone it
    /// takes the subjects in the order they are listed, so a library is never wasted on somebody
    /// who has not found the choice yet.
    /// </summary>
    public class Research
    {
        public static readonly Topic[] All = (Topic[])Enum.GetValues(typeof(Topic));

        readonly ResearchData _data;

        public Research(ResearchData data = null, List<RoomType> banned = null, float pace = 1f)
        {
            _pace = pace;
            _data = data ?? new ResearchData();
            _banned = banned ?? new List<RoomType>();
            if (IsUseless(Current)) MoveOn();
        }

        readonly List<RoomType> _banned;
        readonly float _pace;

        /// <summary>Whether it leads to nothing this map allows, and is not worth a scholar's time.</summary>
        public static bool IsUseless(Topic topic, List<RoomType> banned) =>
            topic == Topic.TrainingRoom ? banned.Contains(RoomType.TrainingRoom)
            : topic == Topic.GuardPost ? banned.Contains(RoomType.GuardPost)
            : (topic == Topic.Workshop || topic == Topic.IronDoor || topic == Topic.FireTrap) && banned.Contains(RoomType.Workshop);

        bool IsUseless(Topic topic) => IsUseless(topic, _banned);

        void MoveOn()
        {
            foreach (var topic in All)
            {
                if (Knows(topic) || IsUseless(topic)) continue;
                Current = topic;
                break;
            }
        }

        public Topic Current { get => _data.Current; private set => _data.Current = value; }

        public bool Complete => Array.TrueForAll(All, t => Knows(t) || IsUseless(t));

        public int KnownCount
        {
            get
            {
                int count = 0;
                foreach (bool known in _data.Known) if (known) count++;
                return count;
            }
        }

        public event Action<Topic> Learned;

        /// <summary>Seconds of one good scholar's time.</summary>
        public static float CostOf(Topic topic)
        {
            switch (topic)
            {
                case Topic.TrainingRoom: return 55f;
                case Topic.Lightning: return 75f;
                case Topic.Workshop: return 75f;
                case Topic.Heal: return 75f;
                case Topic.GuardPost: return 50f;
                case Topic.Rally: return 65f;
                case Topic.IronDoor: return 110f;
                default: return 130f;
            }
        }

        public bool Knows(Topic topic) => _data.Known[(int)topic];

        /// <summary>What was already read stays read, so changing your mind costs nothing.</summary>
        public float Progress(Topic topic) => Knows(topic) ? 1f : _data.Done[(int)topic] / CostOf(topic);

        public bool Choose(Topic topic)
        {
            if (Knows(topic) || IsUseless(topic)) return false;

            Current = topic;
            return true;
        }

        public void Study(float work)
        {
            if (Complete) return;

            _data.Done[(int)Current] += work * _pace;
            if (_data.Done[(int)Current] < CostOf(Current)) return;

            var learned = Current;
            _data.Known[(int)learned] = true;
            MoveOn();
            Learned?.Invoke(learned);
        }

        // ---------------------------------------------------------------- what is locked behind what

        /// <summary>For <see cref="RoomManager.Vetoes"/>.</summary>
        public string Veto(UnityEngine.Vector2Int cell, RoomType room) =>
            Needs(room, out var topic) && !Knows(topic) ? T("the library has not worked it out yet", "biblioteka jeszcze tego nie opracowała") : null;

        public static bool Needs(RoomType room, out Topic topic)
        {
            topic = room == RoomType.TrainingRoom ? Topic.TrainingRoom
                  : room == RoomType.Workshop ? Topic.Workshop : Topic.GuardPost;
            return room == RoomType.TrainingRoom || room == RoomType.Workshop || room == RoomType.GuardPost;
        }

        /// <summary>Everything but calling up an imp has to be read up on first.</summary>
        public static bool Needs(Spell spell, out Topic topic)
        {
            topic = spell == Spell.Lightning ? Topic.Lightning : spell == Spell.Heal ? Topic.Heal : Topic.Rally;
            return spell != Spell.SummonImp;
        }

        public static bool Needs(DefenceKind kind, out Topic topic)
        {
            topic = kind == DefenceKind.IronDoor ? Topic.IronDoor
                  : kind == DefenceKind.FireTrap ? Topic.FireTrap : Topic.Workshop;
            return kind != DefenceKind.None;
        }
    }
}
