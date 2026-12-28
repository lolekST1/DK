using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum IncidentKind
    {
        None,
        Merchant,
        Traitor,
        CaveIn,
        Wanderer,
    }

    [Serializable]
    public class IncidentData
    {
        /// <summary>Whether the clock has been set going.</summary>
        public bool Running;
        public Dice Dice = new Dice();

        /// <summary>Until the next one while there is none, and until this one settles itself while there is.</summary>
        public float Timer;
        public IncidentKind Current;
        public IncidentKind Last;

        /// <summary>The roof that is coming down.</summary>
        public List<Vector2Int> Cells = new List<Vector2Int>();
        public CreatureKind Who;
    }

    /// <summary>
    /// Things that come up and want an answer. Each asks for gold the player had other plans
    /// for, each can be refused, and none can be put off for ever: after a while it settles
    /// itself the way the last option says. The game does not stop for them.
    /// </summary>
    public class Incidents : MonoBehaviour
    {
        public const float FirstDelay = 210f;
        public const float Shortest = 130f, Longest = 230f;
        public const float SecondsToDecide = 40f;

        const int Crates = 3;
        const float ScrollSeconds = 45f;

        /// <summary>One in this many traitors takes the gold and comes along anyway.</summary>
        const int Liars = 4;

        GridManager _grid;
        RoomManager _rooms;
        LooseGold _loose;
        ResourceManager _economy;
        CreatureManager _creatures;
        HeroManager _heroes;
        Research _research;
        Workshop _workshop;
        Defences _defences;
        Func<Vector2Int, bool> _occupied;
        IncidentData _data = new IncidentData();

        public IncidentKind Current => _data.Current;
        public float SecondsLeft => _data.Timer;

        /// <summary>Where the roof is about to come down, and nothing for the other kinds.</summary>
        public IReadOnlyList<Vector2Int> Cells => _data.Cells;

        public event Action Begun;

        /// <summary>Carries what came of it, and whether that is good news.</summary>
        public event Action<string, bool> Settled;

        /// <summary>The roof is down, on these tiles and no others.</summary>
        public event Action<IReadOnlyList<Vector2Int>> Fell;

        public void Configure(GridManager grid, RoomManager rooms, LooseGold loose, ResourceManager economy, CreatureManager creatures,
                              HeroManager heroes, Research research, Workshop workshop, Defences defences,
                              Func<Vector2Int, bool> occupied, int seed, IncidentData data = null)
        {
            _grid = grid;
            _rooms = rooms;
            _loose = loose;
            _economy = economy;
            _creatures = creatures;
            _heroes = heroes;
            _research = research;
            _workshop = workshop;
            _defences = defences;
            _occupied = occupied;
            _data = data ?? new IncidentData();
            if (_data.Running) return;

            _data.Running = true;
            _data.Dice = new Dice(seed ^ 0x1C1DE);
            _data.Timer = FirstDelay;
        }

        void Update()
        {
            if (_grid == null) return;

            // Nobody comes calling in the middle of a raid, or once the Marshal is here.
            if (Current == IncidentKind.None && (_heroes.HeroCount > 0 || _heroes.LordSent)) return;

            _data.Timer -= Time.deltaTime;
            if (_data.Timer > 0f) return;

            if (Current != IncidentKind.None) Choose(OptionCount - 1);
            else if (!TryBegin()) _data.Timer = 15f;
        }

        // ---------------------------------------------------------------- what is up

        bool TryBegin()
        {
            // Starts somewhere and goes round, so what cannot happen today gives way to what can.
            int first = _data.Dice.Next(4);
            for (int i = 0; i < 4; i++)
            {
                var kind = (IncidentKind)(1 + (first + i) % 4);
                if (kind != _data.Last && Begin(kind)) return true;
            }

            return false;
        }

        /// <summary>Public so tests do not have to wait for the one they want.</summary>
        public bool Begin(IncidentKind kind)
        {
            _data.Cells.Clear();
            if (kind == IncidentKind.Merchant && _research.Complete && !TakesCrates) return false;
            if (kind == IncidentKind.Traitor && !_heroes.CanBeBetrayed) return false;
            if (kind == IncidentKind.CaveIn && !TryFindWeakRoof()) return false;
            if (kind == IncidentKind.Wanderer)
            {
                if (!_creatures.PortalConnected || _creatures.IsFull) return false;
                _data.Who = CreatureCatalog.All[_data.Dice.Next(CreatureCatalog.All.Length)];
            }

            _data.Current = _data.Last = kind;
            _data.Timer = SecondsToDecide;
            Begun?.Invoke();
            return true;
        }

        public string Title
        {
            get
            {
                switch (Current)
                {
                    case IncidentKind.Merchant: return T("A travelling merchant", "Wędrowny kupiec");
                    case IncidentKind.Traitor: return T("A letter from the surface", "List z powierzchni");
                    case IncidentKind.CaveIn: return T("The roof is groaning", "Strop trzeszczy");
                    case IncidentKind.Wanderer: return T("Somebody is looking for work", "Ktoś szuka zajęcia");
                    default: return "";
                }
            }
        }

        public string Story
        {
            get
            {
                switch (Current)
                {
                    case IncidentKind.Merchant:
                        return T("He asks no questions, and would rather you asked none either.",
                                 "O nic nie pyta i wyraźnie wolałby, żeby jego też nie wypytywać o pochodzenie towaru.");
                    case IncidentKind.Traitor:
                        return T("One of the heroes getting ready for the next raid would gladly stay at home, for a consideration. He may even mean it.",
                                 "Jeden z bohaterów szykujących się do następnego najazdu chętnie zostanie w domu, o ile mu się to opłaci. Możliwe, że mówi prawdę.");
                    case IncidentKind.CaveIn:
                        return T("A stretch of corridor is about to come down. It can be propped up, or left to close behind somebody.",
                                 "Fragment korytarza zaraz się zawali. Można go podeprzeć albo pozwolić, żeby droga zamknęła się sama.");
                    case IncidentKind.Wanderer:
                        return T(CreatureCatalog.NameOf(_data.Who) + " will join you for gold in hand, whether you have the right room for it or not.",
                                 "Za gotówkę wstąpi na służbę " + CreatureCatalog.NameOf(_data.Who).ToLowerInvariant() + ", nawet jeśli nie ma tu dla niego odpowiedniej komnaty.");
                    default: return "";
                }
            }
        }

        // ---------------------------------------------------------------- answers

        public int OptionCount => Current == IncidentKind.Merchant ? 3 : 2;

        /// <summary>The last one is always free, and is what happens when nobody answers.</summary>
        public int PriceOf(int option)
        {
            if (option == OptionCount - 1) return 0;
            switch (Current)
            {
                case IncidentKind.Merchant: return option == 0 ? 90 : 110;
                case IncidentKind.Traitor: return 120;
                case IncidentKind.CaveIn: return 60;
                default: return 2 * CreatureCatalog.Get(_data.Who).Wage + 80;
            }
        }

        public string LabelOf(int option)
        {
            bool last = option == OptionCount - 1;
            switch (Current)
            {
                case IncidentKind.Merchant:
                    return last ? T("Send him away", "Odpraw go") : option == 0
                        ? T(Crates + " crates of parts", Crates + " skrzynie części")
                        : T("A scroll for the library", "Zwój dla biblioteki");
                case IncidentKind.Traitor: return last ? T("Burn the letter", "Spal list") : T("Pay him", "Zapłać mu");
                case IncidentKind.CaveIn: return last ? T("Let it fall", "Niech się wali") : T("Prop it up", "Podeprzyj strop");
                default: return last ? T("Not today", "Nie tym razem") : T("Hire", "Przyjmij");
            }
        }

        bool TakesCrates => _workshop.Parts + Crates <= _workshop.Capacity;

        public bool CanChoose(int option, out string reason)
        {
            reason = null;
            if (Current == IncidentKind.None || option < 0 || option >= OptionCount) reason = "";
            else if (_economy.Gold < PriceOf(option)) reason = T($"needs {PriceOf(option)} gold", $"potrzeba {PriceOf(option)} sztuk złota");
            else if (Current == IncidentKind.Merchant && option == 0 && !TakesCrates) reason = T("no room for them in the workshop", "w warsztacie nie ma na nie miejsca");
            else if (Current == IncidentKind.Merchant && option == 1 && _research.Complete) reason = T("the library knows it all", "biblioteka wie już wszystko");
            else if (Current == IncidentKind.Wanderer && option == 0 && _creatures.IsFull) reason = T("the dungeon is full", "w lochu nie ma już miejsca");
            else if (Current == IncidentKind.Traitor && option == 0 && !_heroes.CanBeBetrayed) reason = T("they have already set out", "już wyruszyli");

            return reason == null;
        }

        public bool Choose(int option)
        {
            if (!CanChoose(option, out _) || !_economy.TrySpend(PriceOf(option))) return false;

            bool last = option == OptionCount - 1;
            string news = null;
            bool good = !last;

            switch (Current)
            {
                case IncidentKind.Merchant:
                    if (last) break;
                    if (option == 0) _workshop.Deliver(Crates);
                    else _research.Study(ScrollSeconds);
                    news = T("He counts the coins twice and is gone", "Kupiec dwa razy przelicza monety i znika");
                    break;

                case IncidentKind.Traitor:
                    if (last) break;
                    good = _data.Dice.Next(Liars) != 0;
                    string who = _heroes.Betray(good);
                    news = good ? T(who + " will not be coming", who + " tym razem nie przyjdzie")
                                : T(who + " took the gold and is coming anyway", "Złoto przepadło, a " + who + " i tak wyrusza");
                    break;

                case IncidentKind.CaveIn:
                    bool fell = last && BringDown();
                    news = last && !fell ? T("The roof has settled by itself", "Strop sam się uspokoił") : last ? T("The corridor is gone", "Korytarza już nie ma") : T("The roof will hold", "Strop wytrzyma");
                    break;

                case IncidentKind.Wanderer:
                    if (last) break;
                    _creatures.Welcome(_data.Who, _rooms.PortalCell);
                    news = T("A new face in the dungeon", "W lochu pojawiła się nowa twarz");
                    break;
            }

            _data.Current = IncidentKind.None;
            _data.Cells.Clear();
            _data.Timer = Shortest + _data.Dice.Next((int)(Longest - Shortest));
            Settled?.Invoke(news, good);
            return true;
        }

        // ---------------------------------------------------------------- falling roofs

        bool IsCorridor(Vector2Int cell)
        {
            if (!_grid.IsConnectedToBase(cell) || _rooms.GetRoom(cell) != RoomType.None || _defences.At(cell) != null) return false;

            bool e = _grid.IsWalkable(cell.x + 1, cell.y), w = _grid.IsWalkable(cell.x - 1, cell.y);
            bool n = _grid.IsWalkable(cell.x, cell.y + 1), s = _grid.IsWalkable(cell.x, cell.y - 1);
            return e && w && !n && !s || n && s && !e && !w;
        }

        /// <summary>A stretch of three passage tiles in a row, some way from the heart.</summary>
        bool TryFindWeakRoof()
        {
            var middles = new List<Vector2Int>();
            for (int x = 1; x < _grid.Width - 1; x++)
            for (int z = 1; z < _grid.Depth - 1; z++)
            {
                var cell = new Vector2Int(x, z);
                if (Mathf.Abs(x - _grid.BaseCell.x) + Mathf.Abs(z - _grid.BaseCell.y) < 6 || !IsCorridor(cell)) continue;

                var along = AlongX(cell) ? new Vector2Int(1, 0) : new Vector2Int(0, 1);
                if (IsCorridor(cell + along) && IsCorridor(cell - along)) middles.Add(cell);
            }

            if (middles.Count == 0) return false;

            var middle = middles[_data.Dice.Next(middles.Count)];
            var way = AlongX(middle) ? new Vector2Int(1, 0) : new Vector2Int(0, 1);
            _data.Cells.AddRange(new[] { middle - way, middle, middle + way });
            return true;
        }

        bool AlongX(Vector2Int cell) => _grid.IsWalkable(cell.x + 1, cell.y);

        /// <summary>Nobody is buried, or walled in between two falls: with anybody under it the roof waits for good.</summary>
        bool BringDown()
        {
            if (_data.Cells.Exists(cell => _occupied(cell))) return false;

            var fallen = _data.Cells.FindAll(IsClear);
            foreach (var cell in fallen) _grid.Collapse(cell);
            if (fallen.Count > 0) Fell?.Invoke(fallen);
            return fallen.Count > 0;
        }

        bool IsClear(Vector2Int cell) =>
            _rooms.GetRoom(cell) == RoomType.None && _defences.At(cell) == null && _loose.AmountAt(cell) == 0 && !_occupied(cell);
    }
}
