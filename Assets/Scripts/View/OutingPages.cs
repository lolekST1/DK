using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// Everything about <see cref="Outings"/> the player sees: the window where a party is put
    /// together, the question half way, what came of it, and the shelf of things to stand about.
    /// The world waits while the window is open, so nobody has to choose in a hurry.
    /// </summary>
    public class OutingPages : MonoBehaviour
    {
        const float Width = 1240f, Tall = 846f, CardWide = 384f, FaceWide = 190f, FaceTall = 124f, NoteWide = 430f;
        const int FacesInRow = 6;

        static readonly Color Picked = new Color(2.1f, 1.45f, 0.75f);
        static readonly Color Dim = new Color(0.45f, 0.42f, 0.42f);
        static readonly Color Leaf = new Color(0.50f, 0.90f, 0.42f);

        class Card
        {
            public Errand Errand;
            public UiButton Button;
            public TextMeshProUGUI State;
        }

        class Face
        {
            public CreatureAI Who;
            public UiButton Button;
            public TextMeshProUGUI State;
        }

        GameBootstrap _game;
        GameHud _hud;
        Outings _outings;
        Ornaments _ornaments;

        UiButton _open, _send;
        RectTransform _window, _note, _shelf;
        TextMeshProUGUI _line, _clock, _news;
        readonly List<Card> _cards = new List<Card>();
        readonly List<Face> _faces = new List<Face>();
        readonly List<CreatureAI> _party = new List<CreatureAI>();
        readonly Dictionary<Ornament, UiButton> _slots = new Dictionary<Ornament, UiButton>();
        Errand? _where;
        bool _asking;

        public bool IsOpen => _window != null;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            _hud = hud;
            _outings = game.Dungeon.Outings;
            _ornaments = game.Dungeon.Ornaments;
            transform.SetParent(hud.Root, false);

            _open = UiKit.Button(UiKit.Rect(hud.Root, "Outings", Vector2.one, new Vector2(-298f, -18f), new Vector2(170f, 56f)), T("Outings", "Wyprawy"), 26f, Open);
            Small(_open.Caption);
            _outings.SetOff += () => hud.Say(T("The party is on its way up: ", "Drużyna rusza na górę. Cel: ") + OutingCatalog.NameOf(_outings.Where), UiKit.Gold, Gate);
            _outings.CalledOff += () => hud.Say(T("Somebody is coming in, so the party has turned back", "Ktoś właśnie wchodzi do lochu, więc drużyna zawróciła"), UiKit.Blood, Gate);
            _outings.Returned += Report;
            _outings.Turned += who => hud.Say(T(who.Name + " has gone over to the other side and will come with a raid", "Na górze przekabacili jednego z Twoich: " + who.Name + " wróci tu z najazdem"), UiKit.Blood, Gate);
            _ornaments.Changed += BuildShelf;
            game.Tools.ToolChanged += _ => LightShelf();
            game.Director.Ended += _ =>
            {
                Close();
                DropNote();
            };
            BuildShelf();
        }

        Vector2Int Gate => _game.Rooms.HeroGateCell;

        void Update()
        {
            _open.Caption.text = _outings.Phase == OutingPhase.None ? T("Outings", "Wyprawy")
                : _outings.Phase == OutingPhase.Leaving ? T("Setting out", "Wymarsz")
                : _outings.WantsAnswer ? T("A question", "Pytanie")
                : T("Back in ", "Powrót za ") + Mathf.CeilToInt(_outings.SecondsLeft) + "s";
            _open.Tint = _outings.WantsAnswer ? Picked : Color.white;
            // Below the goal, and out of the way of an event that asks something there: then beside it, under the messages.
            if (_note != null) _note.anchoredPosition = _game.Incidents.Current == IncidentKind.None ? new Vector2(-18f, -_hud.GoalBottom - 12f) : new Vector2(-460f, -244f);

            if (_outings.WantsAnswer != _asking)
            {
                _asking = _outings.WantsAnswer;
                if (_asking) Ask();
                else DropNote();
            }

            if (_asking && _clock != null)
                _clock.text = T($"In {Mathf.CeilToInt(_outings.SecondsToAnswerLeft)} s they go on by themselves", $"Za {Mathf.CeilToInt(_outings.SecondsToAnswerLeft)} s sami ruszą dalej");
        }

        // ---------------------------------------------------------------- the window

        void Open()
        {
            if (IsOpen || _game.Director.Finished || _game.Dungeon.Possession.IsActive) return;

            GameClock.Stopped = _game.Rig.Locked = true;
            _party.Clear();
            _where = null;
            foreach (var errand in _outings.Offers)
                if (_where == null && !_outings.IsSpent(errand)) _where = errand;

            var top = new Vector2(0.5f, 1f);
            _window = UiKit.Fill(_hud.Root, "Outings window");
            // Dark behind it, and no click gets through to the dungeon.
            UiKit.Paint(_window, null, new Color(0f, 0f, 0f, 0.55f), true);
            var panel = UiKit.Rect(_window, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Tall));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);
            UiKit.Label(UiKit.Rect(panel, "Title", top, new Vector2(0f, -16f), new Vector2(Width - 60f, 56f)),
                        T("Up into the world", "Wyprawy na górę"), 44f, UiKit.Gold, TextAlignmentOptions.Center, true);

            if (_outings.Phase == OutingPhase.None) BuildChoice(panel);
            else BuildJourney(panel);

            UiKit.Button(UiKit.Rect(panel, "Close", new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(210f, 66f)), T("Close", "Zamknij"), 28f, Close);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;

            Destroy(_window.gameObject);
            _window = null;
            _send = null;
            _line = null;
            _news = null;
            _cards.Clear();
            _faces.Clear();
            GameClock.Stopped = _game.Rig.Locked = _game.Director.Finished;
        }

        void BuildChoice(RectTransform panel)
        {
            var topLeft = new Vector2(0f, 1f);
            for (int i = 0; i < _outings.Offers.Count; i++)
            {
                var errand = _outings.Offers[i];
                var entry = OutingCatalog.Get(errand);
                var rect = UiKit.Rect(panel, errand.ToString(), topLeft, new Vector2(28f + i * (CardWide + 16f), -82f), new Vector2(CardWide, 262f));
                var button = UiKit.Button(rect, null, 0f, () =>
                {
                    _where = errand;
                    Refresh();
                });
                UiKit.Label(UiKit.Rect(rect, "Name", topLeft, new Vector2(20f, -12f), new Vector2(CardWide - 40f, 42f)), entry.Name, 31f, UiKit.Gold, TextAlignmentOptions.Left, true);
                var blurb = UiKit.Label(UiKit.Rect(rect, "Blurb", topLeft, new Vector2(20f, -56f), new Vector2(CardWide - 40f, 78f)), BlurbOf(errand), 21f, UiKit.Bone, TextAlignmentOptions.TopLeft);
                // A place that has been rebuilt has more to say than there is room for.
                blurb.enableAutoSizing = true;
                blurb.fontSizeMin = 14f;
                blurb.fontSizeMax = 21f;
                UiKit.Label(UiKit.Rect(rect, "Prize", topLeft, new Vector2(20f, -138f), new Vector2(CardWide - 40f, 56f)),
                            T("Brings: ", "Łup: ") + entry.Prize + T(". ", ". ") + entry.Advice + ".", 21f, UiKit.Ash, TextAlignmentOptions.TopLeft);
                var state = UiKit.Label(UiKit.Rect(rect, "State", topLeft, new Vector2(20f, -212f), new Vector2(CardWide - 40f, 34f)), "", 23f, UiKit.Bone);
                _cards.Add(new Card { Errand = errand, Button = button, State = state });
            }

            _news = Small(UiKit.Label(UiKit.Rect(panel, "News", topLeft, new Vector2(32f, -352f), new Vector2(Width - 64f, 34f)), "", 22f, UiKit.Ash));
            UiKit.Label(UiKit.Rect(panel, "Who", topLeft, new Vector2(32f, -396f), new Vector2(Width - 64f, 36f)),
                        T($"Who is to go? {Outings.MostInParty} at most, and nobody guards your heart in the meantime.", $"Kto ma iść? Najwyżej {Outings.MostInParty}, a kto wyruszy, ten w tym czasie nie broni serca."), 25f, UiKit.Bone);

            var creatures = _game.Creatures.Creatures;
            // The portal stops at twelve, which is two rows. Heroes who have changed sides come on top of that.
            float scale = 1f;
            while (Mathf.CeilToInt(creatures.Count / (float)(int)(FacesInRow / scale)) * (FaceTall + 8f) * scale > 304f) scale *= 0.95f;
            int inRow = (int)(FacesInRow / scale);
            var crew = UiKit.Rect(panel, "Crew", topLeft, new Vector2(28f, -438f), Vector2.zero);
            crew.localScale = new Vector3(scale, scale, 1f);
            for (int i = 0; i < creatures.Count; i++)
            {
                var who = creatures[i];
                var rect = UiKit.Rect(crew, who.Soul.Name, topLeft, new Vector2(i % inRow * (FaceWide + 9f), -(i / inRow) * (FaceTall + 8f)), new Vector2(FaceWide, FaceTall));
                var button = UiKit.Button(rect, null, 0f, () => Toggle(who));
                button.Face.sprite = UiKit.Slot;
                Picture(rect, Icons.Of(Models.Of(who.Kind, who.Was)), new Vector2(8f, -6f), 74f);
                Small(UiKit.Label(UiKit.Rect(rect, "Name", topLeft, new Vector2(84f, -12f), new Vector2(FaceWide - 92f, 32f)), who.Soul.Name, 23f, UiKit.Gold));
                Small(UiKit.Label(UiKit.Rect(rect, "Kind", topLeft, new Vector2(84f, -44f), new Vector2(FaceWide - 92f, 28f)),
                                  who.KindName + (who.Level > 0 ? " " + who.Level : ""), 19f, UiKit.Bone));
                var state = Small(UiKit.Label(UiKit.Rect(rect, "State", topLeft, new Vector2(12f, -86f), new Vector2(FaceWide - 24f, 28f)), "", 19f, UiKit.Ash));
                _faces.Add(new Face { Who = who, Button = button, State = state });
            }

            _line = UiKit.Label(UiKit.Rect(panel, "Line", Vector2.zero, new Vector2(32f, 16f), new Vector2(Width - 520f, 76f)), "", 25f, UiKit.Bone);
            _send = UiKit.Button(UiKit.Rect(panel, "Send", new Vector2(1f, 0f), new Vector2(-246f, 20f), new Vector2(230f, 66f)), T("Send them", "Wyślij"), 30f, Send);
        }

        /// <summary>With somebody up there already there is nothing to choose, only whether to call them back.</summary>
        void BuildJourney(RectTransform panel)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var text = new StringBuilder(Name(_outings.Where)).Append("\n\n");
            foreach (var creature in _game.Creatures.Creatures)
                if (Contains(_outings.Party, creature.Id)) text.Append(creature.Soul.Name).Append(", ").Append(creature.KindName).Append('\n');
            bool halves = _outings.HalfWay && _outings.Where != Errand.Rescue;
            text.Append('\n').Append(
                _outings.Phase == OutingPhase.Leaving ? T("They are still on their way to the gate.", "Drużyna idzie jeszcze do bramy.")
                : _outings.Phase == OutingPhase.Returning ? T("They have been called back and are on their way home.", "Drużyna została odwołana i wraca już do domu.")
                : _outings.Where == Errand.Rescue ? T("Called back now, they would leave the prisoner behind.", "Odwołana teraz drużyna zostawi jeńca na górze.")
                : _outings.HalfWay || _game.Plan.Gentle ? T("They have what they came for in sight.", "Drużyna ma już swój cel w zasięgu ręki.")
                : T("Called back before they are half way, they would come home with nothing.", "Drużyna nie dotarła jeszcze do połowy drogi, więc odwołana teraz wróci z pustymi rękami."));
            if (halves && !_game.Plan.Gentle && _outings.Phase != OutingPhase.Returning) text.Append(' ').Append(T("Called back now, they would bring half of it.", "Odwołana teraz przyniesie połowę łupu."));
            UiKit.Label(UiKit.Rect(panel, "Journey", middle, new Vector2(0f, 10f), new Vector2(Width - 200f, Tall - 260f)), text.ToString(), 29f, UiKit.Bone, TextAlignmentOptions.Center);

            if (_outings.Phase == OutingPhase.Returning) return;
            UiKit.Button(UiKit.Rect(panel, "Recall", new Vector2(1f, 0f), new Vector2(-246f, 20f), new Vector2(300f, 66f)), T("Call them back", "Odwołaj wyprawę"), 28f, () =>
            {
                _outings.Recall();
                Close();
            });
        }

        void Toggle(CreatureAI who)
        {
            if (!_party.Remove(who) && who.CanSetOut && _party.Count < Outings.MostInParty) _party.Add(who);
            Refresh();
        }

        void Send()
        {
            if (_where is Errand errand && _outings.Send(errand, _party)) Close();
        }

        /// <summary>Lights and words on what is already there: nothing moves under the mouse.</summary>
        void Refresh()
        {
            if (_send == null) return;

            bool gentle = _game.Plan.Gentle;
            foreach (var card in _cards)
            {
                bool spent = _outings.IsSpent(card.Errand);
                int ruined = _outings.RaidsToRebuild(card.Errand);
                card.Button.Tint = spent ? Dim : card.Errand == _where ? Picked : Color.white;
                float seconds = OutingCatalog.Get(card.Errand).Seconds;
                var risk = OutingCatalog.RiskOf(_outings.OddsOf(card.Errand, _party));
                bool rated = !spent && !gentle && _party.Count > 0;
                card.State.text = ruined > 0 ? T("In ruins. Raids until it stands again: ", "W ruinie. Najazdy do odbudowy: ") + ruined
                    : spent ? T("Nothing left there until the next raid", "Nic tam nie ma do następnego najazdu")
                    : T("Back in ", "Powrót po ") + seconds + " s" + (rated ? ",  " + OutingCatalog.NameOf(risk) : "");
                card.State.color = rated ? ColourOf(risk) : UiKit.Ash;
            }

            foreach (var face in _faces)
            {
                bool going = _party.Contains(face.Who), can = face.Who.CanSetOut;
                face.Button.Tint = going ? Picked : can ? Color.white : Dim;
                face.State.text = going ? T("is going", "idzie") : !can ? T("busy just now", "teraz nie może")
                    : gentle ? T("wants to go", "chętnie pójdzie") : face.Who.Health + "/" + face.Who.MaxHealth + T(" health", " zdrowia");
            }

            // In a child's world nothing is robbed, so there is nothing to answer for.
            _news.text = gentle || _where == null ? "" : _where == Errand.Rescue
                ? T("Whoever is not got out in time changes sides and comes back with a raid.", "Kogo nie odbijesz na czas, ten przejdzie na stronę ludzi i wróci tu z najazdem.") : Surroundings.NewsOf(_where.Value);

            string why = null;
            bool ready = _where is Errand where ? _outings.CanSend(where, _party, out why) : false;
            if (_where == null) why = _outings.Blocker ?? T("there is nowhere left to go until the next raid", "do następnego najazdu nie ma już dokąd iść");
            _send.Tint = ready ? Picked : Dim;
            _line.text = ready ? gentle ? T("Off they go! Everybody comes back, and with a present.", "Można ruszać! Wrócą wszyscy, i to z prezentem.") : Forecast(_where.Value)
                               : char.ToUpper(why[0]) + why.Substring(1) + ".";
            _line.color = ready ? gentle ? Leaf : ColourOf(OutingCatalog.RiskOf(_outings.OddsOf(_where.Value, _party))) : UiKit.Bone;
        }

        string BlurbOf(Errand errand)
        {
            string text = OutingCatalog.Get(errand).Blurb + ".";
            if (errand == Errand.Rescue)
                return _outings.Captive.Soul.Name + ". " + text + " " + T("Raids left: ", "Zostało najazdów: ") + _outings.RaidsToRescue + ".";
            return _outings.IsRebuilt(errand) ? T("Rebuilt, and better guarded than before. ", "Odbudowane i lepiej strzeżone niż dotąd. ") + text : text;
        }

        string Forecast(Errand where)
        {
            var risk = OutingCatalog.RiskOf(_outings.OddsOf(where, _party));
            string text = risk == Risk.Easy ? T("Easy. A few scratches at worst.", "Łatwo. W najgorszym razie skończy się na zadrapaniach.")
                : risk == Risk.Risky ? T("Risky. Somebody may not come back.", "Ryzykownie. Ktoś może z tej wyprawy nie wrócić.")
                : T("Madness. They will most likely lose, and not all will come back.", "Szaleństwo. Najpewniej przegrają i nie wszyscy wrócą.");
            float raid = _game.Heroes.SecondsToRaid;
            return raid >= 0f && raid < OutingCatalog.Get(where).Seconds
                ? text + " " + T($"The next raid comes in {Mathf.CeilToInt(raid)} s, before they are home.", $"Następny najazd przyjdzie za {Mathf.CeilToInt(raid)} s, czyli przed ich powrotem.") : text;
        }

        static Color ColourOf(Risk risk) => risk == Risk.Easy ? Leaf : risk == Risk.Risky ? UiKit.Gold : UiKit.Blood;

        static string Name(Errand errand) => "<size=40><color=#ffcc61>" + OutingCatalog.NameOf(errand) + "</color></size>";

        static bool Contains(IReadOnlyList<int> list, int id)
        {
            foreach (int one in list) if (one == id) return true;
            return false;
        }

        static TextMeshProUGUI Small(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = text.fontSize;
            return text;
        }

        static void Picture(Transform parent, Texture texture, Vector2 offset, float size)
        {
            var image = UiKit.Rect(parent, "Icon", new Vector2(0f, 1f), offset, Vector2.one * size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        // ---------------------------------------------------------------- notes in the corner

        void DropNote()
        {
            if (_note != null) Destroy(_note.gameObject);
            _note = null;
            _clock = null;
        }

        /// <summary>A slab with a title, a text and up to two answers. Left of where incidents come up, so that both can be read.</summary>
        RectTransform Note(string title, string text, float inset, params (string Label, System.Action Click)[] answers)
        {
            DropNote();
            var top = new Vector2(0.5f, 1f);
            _note = UiKit.Rect(_hud.Root, "Outing note", Vector2.one, new Vector2(-460f, -86f), new Vector2(NoteWide, 100f));
            UiKit.Paint(_note, UiKit.Panel, Color.white, true);
            UiKit.Label(UiKit.Rect(_note, "Title", top, new Vector2(0f, -14f), new Vector2(NoteWide - 40f, 44f)), title, 31f, UiKit.Gold, TextAlignmentOptions.Center, true);
            var label = UiKit.Label(UiKit.Rect(_note, "Text", new Vector2(0f, 1f), new Vector2(22f + inset, -62f), new Vector2(NoteWide - 44f - inset, 100f)), text, 22f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            float tall = Mathf.Max(inset, label.GetPreferredValues(text, NoteWide - 44f - inset, 0f).y);
            label.rectTransform.sizeDelta = new Vector2(NoteWide - 44f - inset, tall);
            float y = -74f - tall;
            foreach (var (caption, click) in answers)
            {
                UiKit.Button(UiKit.Rect(_note, caption, top, new Vector2(0f, y), new Vector2(NoteWide - 44f, 56f)), caption, 25f, click);
                y -= 62f;
            }

            _note.sizeDelta = new Vector2(NoteWide, 10f - y);
            return _note;
        }

        void Ask()
        {
            var note = Note(T("Half way there", "Połowa drogi"),
                T($"The party has reached the place: {OutingCatalog.NameOf(_outings.Where)}. They can go on for all of it, or come home now with half.",
                  $"Drużyna jest już na miejscu. Cel: {OutingCatalog.NameOf(_outings.Where)}. Może ruszyć dalej po cały łup albo wrócić od razu z połową."), 0f,
                (T("Go on", "Ruszajcie dalej"), () => _outings.GoOn()), (T("Come home with half", "Wracajcie z połową"), () => _outings.Recall()));
            note.sizeDelta += new Vector2(0f, 26f);
            _clock = UiKit.Label(UiKit.Rect(note, "Clock", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(NoteWide - 44f, 28f)), "", 20f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        void Report(OutingReport report)
        {
            _hud.Say(report.Home > 0 ? T("The party is back at the gate", "Drużyna wróciła i czeka przy bramie") : T("Nobody has come back from up there", "Z góry nie wrócił nikt"),
                     report.Home > 0 ? UiKit.Gold : UiKit.Blood, Gate);

            var text = new StringBuilder(OutingCatalog.NameOf(report.Where)).Append(". ");
            var loot = new List<string>();
            if (report.Gold > 0) loot.Add(report.Gold + T(" gold", " szt. złota"));
            if (report.Grubs > 0) loot.Add(T("grubs: ", "larwy: ") + report.Grubs);
            if (report.Crates > 0) loot.Add(T("crates: ", "skrzynie: ") + report.Crates);
            if (report.Scroll) loot.Add(T("a scroll for the library", "zwój dla biblioteki"));
            if (report.Raids > 1) loot.Add(T("news of the next two raids", "wieści o dwóch następnych najazdach"));
            else if (report.Raids > 0) loot.Add(T("news of the next raid", "wieści o najbliższym najeździe"));
            text.Append(report.Rescued != null ? T("Out of the cell and home again: ", "Z niewoli wraca do domu: ") + report.Rescued + "."
                : report.Where == Errand.Rescue ? T("The prisoner is still up there.", "Jeniec wciąż siedzi na górze.")
                : loot.Count > 0 ? T("They have brought: ", "Drużyna przyniosła: ") + string.Join(", ", loot) + "."
                : report.Recalled ? T("They turned back too early to bring anything.", "Drużyna zawróciła za wcześnie, żeby cokolwiek przynieść.") : T("They were beaten off and have brought nothing.", "Drużyna została odparta i nic nie przyniosła."));
            if (report.Gold > 0) text.Append(' ').Append(T("The gold is on the floor by the gate.", "Złoto leży na podłodze przy bramie."));
            if (report.Ruined) text.Append(' ').Append(Surroundings.NewsOf(report.Where));
            if (report.Taken != null)
                text.Append("\n<color=#db291a>").Append(T("Taken prisoner: ", "W niewoli: ")).Append(report.Taken).Append(T($". You have {_outings.RaidsToRescue} raids to get your creature out.", $". Kto nie zostanie odbity na czas, przejdzie na stronę ludzi. Zostało najazdów: {_outings.RaidsToRescue}.")).Append("</color>");
            if (report.Lost.Count > 0) text.Append("\n<color=#db291a>").Append(T("Did not come back: ", "Nie wrócili: ")).Append(string.Join(", ", report.Lost)).Append(".</color>");
            else if (report.Wounded > 0) text.Append('\n').Append(T("Wounded: ", "Ranni: ")).Append(report.Wounded).Append('.');

            string title = report.Home == 0 ? T("Nobody came back", "Nikt nie wrócił") : loot.Count > 0 || report.Rescued != null ? T("Home again", "Powrót z wyprawy") : T("Empty-handed", "Z pustymi rękami");
            if (!report.HasOrnament)
            {
                Note(title, text.ToString(), 0f, (T("Good", "Dobrze"), DropNote));
                return;
            }

            var ornament = report.Ornament;
            text.Append('\n').Append(T("And something for the floor: ", "Jest też ozdoba do postawienia w lochu: ")).Append(OutingCatalog.NameOf(ornament)).Append('.');
            var note = Note(title, text.ToString(), 110f, (T("Put it somewhere", "Postaw ozdobę"), () =>
            {
                Choose(ornament);
                DropNote();
            }), (T("Later", "Później"), DropNote));
            Picture(note, Icons.Of(ornament), new Vector2(16f, -62f), 108f);
        }

        // ---------------------------------------------------------------- the shelf

        void Choose(Ornament ornament)
        {
            _game.Tools.SelectOrnament(ornament);
            LightShelf();
        }

        /// <summary>Over the faces of the next raid, and only once there is something to put on it.</summary>
        void BuildShelf()
        {
            if (_shelf != null) Destroy(_shelf.gameObject);
            _shelf = null;
            _slots.Clear();
            if (!_ornaments.HasAny) return;

            _shelf = UiKit.Rect(_hud.Root, "Ornaments", Vector2.zero, new Vector2(18f, GameHud.WaveTop + 6f), new Vector2(286f, 70f));
            UiKit.Paint(_shelf, UiKit.Panel, Color.white, true);
            float x = 13f;
            foreach (var ornament in OutingCatalog.Ornaments)
            {
                int count = _ornaments.InStock(ornament);
                var rect = UiKit.Rect(_shelf, OutingCatalog.NameOf(ornament), new Vector2(0f, 0.5f), new Vector2(x, 0f), Vector2.one * 50f);
                x += 52.5f;
                if (count == 0) continue;

                var button = UiKit.Button(rect, null, 0f, () => Choose(ornament));
                button.Face.sprite = UiKit.Slot;
                Picture(rect, Icons.Of(ornament), new Vector2(4f, -3f), 42f);
                if (count > 1) UiKit.Shadowed(UiKit.Label(UiKit.Rect(rect, "Count", new Vector2(1f, 0f), new Vector2(-5f, 0f), new Vector2(40f, 24f)), count.ToString(), 20f, UiKit.Gold, TextAlignmentOptions.Right));
                _slots[ornament] = button;
            }

            LightShelf();
        }

        void LightShelf()
        {
            foreach (var slot in _slots)
                slot.Value.Tint = _game.Tools.CurrentTool == PlayerTool.PlaceOrnament && _game.Tools.CurrentOrnament == slot.Key ? Picked : Color.white;
        }

        /// <summary>What is said about a thing on the shelf, and null for any other button.</summary>
        public string TipOf(UiButton button)
        {
            foreach (var slot in _slots)
                if (slot.Value == button) return OutingCatalog.NameOf(slot.Key) + "\n" + Tip;

            return null;
        }

        public static string Tip => T("Click on empty floor to put it there. Right click takes it back.", "Kliknij pustą podłogę, żeby postawić tam ozdobę. Prawy przycisk myszy zdejmuje ją z powrotem na półkę.");
    }
}
