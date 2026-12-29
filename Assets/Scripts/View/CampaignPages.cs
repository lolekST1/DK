using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DK.Lang;

namespace DK
{
    /// <summary>The campaign's own pages: how hard, the map of the world, and what to take out of a land.</summary>
    public partial class GameMenu
    {
        static readonly Color Chosen = new Color(2.1f, 1.45f, 0.75f);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), TopLeft = new Vector2(0f, 1f);

        Texture2D _chart;
        bool _surely;

        void OnDestroy()
        {
            if (_chart != null) Destroy(_chart);
        }

        /// <summary>Wherever the campaign stands: not begun, something to choose, or the map.</summary>
        void ShowCampaign()
        {
            _surely = false;
            var campaign = RunSettings.Campaign;
            // The look is given to a scene when it is built, so the other one needs another scene.
            if (_title && campaign != null && Lang.Sweet != RunSettings.SweetWorld) ToWorld();
            else if (campaign == null) ShowNewCampaign();
            else if (campaign.Spoils != null) ShowSpoils(0, campaign.Spoils.Upgrades[0]);
            else ShowWorld(campaign.IsOver ? LandId.MarshalsHill : Lands.OnStep(campaign.Step)[0]);
        }

        RawImage Picture(Transform parent, Texture texture, Vector2 anchor, Vector2 at, float size)
        {
            var image = UiKit.Rect(parent, "Picture", anchor, at, Vector2.one * size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        // ---------------------------------------------------------------- how hard

        void ShowNewCampaign()
        {
            Open(0.72f);
            Heading(T("The campaign", "Kampania"), 92f, new Vector2(0f, 330f), UiKit.Gold);
            Line(T("Of twelve lands you will cross seven, because the road forks and you choose the way. It always ends at the Marshal's hill.",
                   "Z dwunastu krain przemierzysz siedem, bo na rozstajach wybierasz drogę, a u jej kresu zawsze czeka Wzgórze Marszałka."), 29f, new Vector2(0f, 215f), UiKit.Bone);
            Line(T("Out of every land you take one creature and one lasting improvement. Heroes who get away will find you again further on.",
                   "Z każdej zabierzesz stwora i trwałe ulepszenie, a bohaterowie, którzy zdołają uciec, odnajdą Cię w następnych."), 29f, new Vector2(0f, 168f), UiKit.Bone);

            var all = Challenge.All;
            for (int i = 0; i < all.Length; i++)
            {
                var difficulty = all[i];
                Card(new Vector2((i - (all.Length - 1) * 0.5f) * 390f, 0f), Challenge.Get(difficulty).Name, Challenge.Get(difficulty).Blurb, () =>
                {
                    RunSettings.Campaign = new Campaign(difficulty, Random.Range(1, 1000000));
                    RunSettings.Campaign.Save();
                    ShowCampaign();
                });
            }

            Choice(T("Title screen", "Ekran tytułowy"), -200f, ToTitle);
        }

        /// <summary>A button with a name and a line under it.</summary>
        UiButton Card(Vector2 at, string name, string blurb, System.Action click)
        {
            var rect = UiKit.Rect(_page, name, Middle, at, new Vector2(364f, 150f));
            var button = UiKit.Button(rect, null, 0f, click);
            UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(336f, 50f)),
                        name, name.Length > 16 ? 32f : 40f, UiKit.Gold, TextAlignmentOptions.Center, true);
            UiKit.Label(UiKit.Rect(rect, "Blurb", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(330f, 74f)),
                        blurb, 23f, UiKit.Bone, TextAlignmentOptions.Center);
            return button;
        }

        // ---------------------------------------------------------------- the map of the world

        const float ChartScale = 2f;

        void ShowWorld(LandId shown)
        {
            var campaign = RunSettings.Campaign;
            Open(0.86f);
            Heading(campaign.IsOver ? T("The whole way behind you", "Cała droga za Tobą") : T("The way ahead", "Droga przed Tobą"), 64f, new Vector2(0f, 478f), UiKit.Gold);

            if (_chart != null) Destroy(_chart);
            _chart = Parchment.Draw(campaign);
            var chart = UiKit.Rect(_page, "Chart", Middle, new Vector2(0f, 116f), new Vector2(Parchment.Width, Parchment.Height) * ChartScale);
            chart.gameObject.AddComponent<RawImage>().texture = _chart;

            foreach (var land in Lands.All) Mark(chart, land, campaign, land == shown);
            Describe(shown, campaign);
        }

        void Mark(RectTransform chart, LandId land, Campaign campaign, bool shown)
        {
            bool open = campaign.CanEnter(land), won = campaign.HasWon(land);
            var at = Parchment.PlaceOf(land) * ChartScale;
            var rect = UiKit.Rect(chart, land.ToString(), Vector2.zero, at, Vector2.one * (shown ? 122f : 104f));
            rect.pivot = Middle;
            var button = UiKit.Button(rect, null, 0f, () => ShowWorld(land));
            button.Tint = shown ? Chosen : won ? new Color(1.7f, 0.65f, 0.5f) : open ? new Color(1.35f, 1.2f, 1f) : new Color(0.75f, 0.72f, 0.70f);
            Picture(rect, SignOf(land), Middle, Vector2.zero, shown ? 98f : 82f).color = open || won ? Color.white : new Color(0.42f, 0.38f, 0.36f);

            var name = UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 0f), new Vector2(0f, -62f), new Vector2(196f, 62f)),
                                   Lands.Get(land).Name, 25f, open || won ? new Color(0.17f, 0.07f, 0.03f) : new Color(0.28f, 0.17f, 0.10f), TextAlignmentOptions.Top, true);
            name.lineSpacing = -22f;
        }

        static Texture SignOf(LandId land)
        {
            switch (land)
            {
                case LandId.FirstDig: return Icons.Of(PlayerTool.Dig);
                case LandId.BarrenVein: return Icons.Gold;
                case LandId.LightlessShaft: return Icons.Of(PlayerTool.BuildGuardPost);
                case LandId.BesiegedHall: return Icons.Of(PlayerTool.IronDoor);
                case LandId.RestlessHeart: return Icons.Heart;
                case LandId.SilentPortal: return Icons.Of(ModelKind.Bones);
                case LandId.DrownedStair: return Icons.Book;
                case LandId.AshArena: return Icons.Of(PlayerTool.BuildTrainingRoom);
                default: return Icons.Of(Models.Of(Lands.Plan(land, Difficulty.Keeper, 0).Boss));
            }
        }

        void Describe(LandId land, Campaign campaign)
        {
            var entry = Lands.Get(land);
            var plan = Lands.Plan(land, campaign.Data.Difficulty, campaign.Data.Seed);
            var panel = UiKit.Rect(_page, "Land", Middle, new Vector2(0f, -368f), new Vector2(1640f, 300f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);

            TextMeshProUGUI Say(string text, float x, float y, float wide, float tall, float size, Color colour, bool display = false) =>
                UiKit.Label(UiKit.Rect(panel, "Text", TopLeft, new Vector2(x, -y), new Vector2(wide, tall)), text, size, colour, TextAlignmentOptions.TopLeft, display);

            // Who comes along, on the left.
            Say(T("With you", "Idą z Tobą"), 26f, 16f, 330f, 36f, 26f, UiKit.Gold, true);
            var friend = campaign.Companion;
            if (friend != null)
            {
                Picture(panel, Icons.Of(Models.Of(friend.Kind, friend.Was)), TopLeft, new Vector2(20f, -52f), 84f);
                Say(friend.Soul.Name + "\n<color=#bdab99>" + CreatureCatalog.NameOf(friend.Kind, friend.Was) + LevelOf(friend.Level) + "</color>", 112f, 60f, 260f, 70f, 23f, UiKit.Bone);
            }
            else Say(T("Only your imps", "Tylko chochliki"), 26f, 60f, 330f, 34f, 23f, UiKit.Ash);

            var learned = new System.Text.StringBuilder();
            foreach (var upgrade in campaign.Data.Upgrades) learned.Append(learned.Length > 0 ? ", " : "").Append(Campaign.NameOf(upgrade));
            Say(learned.ToString(), 26f, 146f, 340f, 140f, 21f, UiKit.Ash);

            // The land itself, in the middle.
            Say(entry.Name, 400f, 14f, 840f, 52f, 40f, UiKit.Gold, true);
            Say(entry.Blurb, 400f, 66f, 850f, 90f, 23f, UiKit.Bone);
            Say("<color=#ffcc61>" + T("To win: ", "Cel: ") + "</color>" + plan.GoalText, 400f, 158f, 850f, 32f, 23f, UiKit.Bone);
            Say("<color=#ffcc61>" + T("New here: ", "Nowość: ") + "</color>" + entry.News + "<color=#ffcc61>" + T(".   Other rules: ", ".   Inne zasady: ") + "</color>" + entry.Rule, 400f, 190f, 850f, 60f, 23f, UiKit.Bone);
            if (!plan.Storms) Say("<color=#ffcc61>" + HeroCatalog.NameOf(plan.Boss) + ": </color>" + Lands.WeaknessOf(plan.Boss), 400f, 250f, 850f, 32f, 23f, UiKit.Bone);

            // And what can be done about it, on the right.
            var right = new Vector2(1f, 1f);
            void Do(string text, float y, System.Action click, bool first = false)
            {
                var button = UiKit.Button(UiKit.Rect(panel, text, right, new Vector2(-24f, -y), new Vector2(330f, 60f)), text, 27f, click);
                if (first) button.Tint = Chosen;
            }

            var saved = SaveGame.Latest(s => s.Map.Land == land && RunSettings.Counts(s));
            bool halfway = saved != null;
            if (halfway) Do(T("Go on, ", "Kontynuuj, ") + Clock(saved.Elapsed), 24f, () => _game.Load(saved), true);
            if (campaign.CanEnter(land)) Do(halfway ? T("Start it afresh", "Zacznij od nowa") : T("March", "Wyrusz"), halfway ? 92f : 24f, () => March(land), !halfway);
            else
                UiKit.Label(UiKit.Rect(panel, "State", right, new Vector2(-24f, -24f), new Vector2(330f, 60f)),
                            campaign.HasWon(land) ? T("Yours already", "Ta kraina jest już Twoja") : Lands.StepOf(land) < campaign.Step || campaign.IsOver ? T("You went the other way", "Droga powiodła inaczej") : T("Still a long way off", "Do tego miejsca jeszcze daleko"),
                            25f, UiKit.Ash, TextAlignmentOptions.Center);

            Do(T("Title screen", "Ekran tytułowy"), 160f, ToTitle);
            Do(_surely ? T("Surely? All of it goes", "Na pewno? Postęp przepadnie") : T("New campaign", "Nowa kampania"), 228f, () =>
            {
                if (_surely || campaign.IsOver)
                {
                    _surely = false;
                    ShowNewCampaign();
                    return;
                }

                _surely = true;
                ShowWorld(land);
            });
        }

        static string LevelOf(int level) => level > 0 ? T(", level ", ", poziom ") + level : "";

        void March(LandId land)
        {
            RunSettings.Loaded = RunSettings.Campaign.Enter(land);
            _game.Director.Restart();
        }

        // ---------------------------------------------------------------- what to take along

        void ShowSpoils(int creature, Upgrade upgrade)
        {
            var campaign = RunSettings.Campaign;
            var spoils = campaign.Spoils;
            Open(0.80f);
            Heading(T("What will you take with you?", "Co zabierasz ze sobą?"), 72f, new Vector2(0f, 455f), UiKit.Gold);
            Line(T("One creature travels with you. Everybody else stays and keeps ", "Jeden stwór wyruszy z Tobą, a reszta zostanie na straży. Zdobyta kraina: ") + Lands.Get(spoils.Land).Name + ".", 28f, new Vector2(0f, 378f), UiKit.Bone);

            // Best first, and twelve is as many as a dungeon ever holds.
            int shown = Mathf.Min(spoils.Creatures.Count, 12);
            const int PerRow = 6;
            if (creature >= shown) creature = shown - 1;
            for (int i = 0; i < shown; i++)
            {
                int index = i;
                var who = spoils.Creatures[i];
                int row = i / PerRow, inRow = Mathf.Min(PerRow, shown - row * PerRow);
                var rect = UiKit.Rect(_page, who.Soul.Name, Middle, new Vector2((i % PerRow - (inRow - 1) * 0.5f) * 262f, 240f - row * 178f), new Vector2(250f, 166f));
                UiKit.Button(rect, null, 0f, () => ShowSpoils(index, upgrade)).Tint = i == creature ? Chosen : Color.white;
                Picture(rect, Icons.Of(Models.Of(who.Kind, who.Was)), new Vector2(0.5f, 1f), new Vector2(0f, -8f), 88f);
                var name = UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(230f, 32f)), who.Soul.Name, 23f, UiKit.Gold, TextAlignmentOptions.Center, true);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.overflowMode = TextOverflowModes.Ellipsis;
                UiKit.Label(UiKit.Rect(rect, "What", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(230f, 28f)),
                            CreatureCatalog.NameOf(who.Kind, who.Was) + LevelOf(who.Level), 20f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            if (shown == 0) Line(T("Nobody is left to come along.", "Nie ma już nikogo, kto mógłby wyruszyć w drogę."), 28f, new Vector2(0f, 200f), UiKit.Ash);

            Line(T("And one thing that stays with you to the end:", "Do tego jedno ulepszenie, które zostanie z Tobą do końca:"), 28f, new Vector2(0f, -72f), UiKit.Bone);
            for (int i = 0; i < spoils.Upgrades.Count; i++)
            {
                var offered = spoils.Upgrades[i];
                Card(new Vector2((i - (spoils.Upgrades.Count - 1) * 0.5f) * 390f, -185f), Campaign.NameOf(offered), Campaign.BlurbOf(offered),
                     () => ShowSpoils(creature, offered)).Tint = offered == upgrade ? Chosen : Color.white;
            }

            Choice(T("Take them and go", "Zabierz i ruszaj"), -330f, () =>
            {
                if (campaign.Choose(creature, upgrade)) campaign.Save();
                ShowCampaign();
            });
        }
    }
}
