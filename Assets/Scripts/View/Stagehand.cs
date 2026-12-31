using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Turns things that happen into things that are seen and heard. The simulation raises
    /// events and knows nothing of any of this; the wiring is all in one place, here.
    /// </summary>
    public class Stagehand : MonoBehaviour
    {
        GameBootstrap _game;
        DungeonLight _light;
        Fx _fx;
        Soundscape _sound;
        Mesh _bars;
        Material _barMaterial;
        int _lastGold;
        Rival _rival;

        static readonly Color Stone = new Color(0.42f, 0.34f, 0.27f, 1f);

        public void Configure(GameBootstrap game, DungeonLight light, RoomView rooms, Fx fx, Soundscape sound)
        {
            _game = game;
            _light = light;
            _fx = fx;
            _sound = sound;

            game.Grid.TileDug += OnDug;
            game.Rooms.RoomChanged += OnRoomChanged;
            game.Battlefield.HitLanded += OnHit;
            game.Creatures.CreatureArrived += OnCreatureArrived;
            game.Creatures.Payday += paid => { if (paid && game.Creatures.CreatureCount > 0) sound.Play(Sfx.Coins, 0.7f); };
            game.Heroes.RaidArrived += OnRaid;
            game.Heroes.HeroGone += OnHeroGone;
            game.Spells.WasCast += OnCast;
            game.Hand.Grabbed += _ => sound.Play(Sfx.Grab, 0.8f);
            game.Hand.Dropped += OnDropped;
            game.Hand.Slapped += OnSlapped;
            game.Director.Ended += outcome => sound.Play(outcome == Outcome.Won ? Sfx.Victory : Sfx.Defeat);
            game.Economy.GoldChanged += OnGold;
            _lastGold = game.Economy.Gold;
            rooms.HeartBeat += () => sound.Play(Sfx.HeartBeat, game.Heart.transform.position,
                                                0.38f + game.Heart.Damage * 0.5f);
            ActorView.PickLanded += OnPick;
            ActorView.Loosed += OnLoosed;
            game.Grid.GemsChipped += OnGems;
            game.Research.Learned += _ => sound.Play(Sfx.Learned, 0.8f);
            game.Workshop.PartMade += () => sound.Play(Sfx.Build, 0.25f);
            game.Heroes.DugThrough += OnDugThrough;
            game.Dungeon.Discoveries.Opened += OnFind;
            game.Heart.SetOut += () =>
            {
                sound.Play(Sfx.Alarm);
                game.Rig.Shake(0.3f);
            };
            game.Incidents.Begun += () => sound.Play(game.Incidents.Current == IncidentKind.CaveIn ? Sfx.Rubble : Sfx.Portal, 0.8f);
            game.Incidents.Fell += OnRoofFell;
            game.Dungeon.Outings.SetOff += () => sound.Play(Sfx.Horn, 0.6f);
            game.Dungeon.Outings.Returned += report => sound.Play(report.Home == 0 ? Sfx.Alarm : report.HasOrnament ? Sfx.Learned : report.Gold > 0 ? Sfx.Coins : Sfx.Portal, 0.9f);

            // A loaded run comes with everybody in it, and nobody makes an entrance.
            foreach (var creature in game.Creatures.Creatures) Embody(creature);
            foreach (var hero in game.Heroes.Heroes) Embody(hero);

            _rival = game.Dungeon.Rival;
            if (_rival != null)
            {
                foreach (var creature in _rival.Creatures.Creatures) Embody(creature);
                foreach (var digger in _rival.Crew) Embody(digger);
                _rival.Creatures.CreatureArrived += OnCreatureArrived;
                _rival.DiggerHired += digger => Embody(digger);
                _rival.PhaseChanged += phase =>
                {
                    if (phase == RivalPhase.Tunnelling) sound.Play(Sfx.Rubble, 0.9f);
                    if (phase == RivalPhase.Marching) sound.Play(Sfx.Alarm);
                };
            }

            foreach (var captive in game.Dungeon.Prison.Captives) Embody(captive);
            game.Dungeon.Prison.Changed += OnCaptive;

            foreach (var entry in game.Dungeon.State.Annals) RaiseTrophy(entry);
            game.Dungeon.Annals.Written += RaiseTrophy;

            BuildBars();
        }

        int _trophies;

        /// <summary>A commander's banner ends up beside the heart. There are four corners, and nobody needs a fifth.</summary>
        void RaiseTrophy(Entry entry)
        {
            if (entry.What != Deed.CommanderSlain || _trophies >= 4) return;

            float turn = 45f + 90f * _trophies++;
            var banner = new GameObject("Trophy", typeof(MeshFilter), typeof(MeshRenderer));
            banner.transform.SetParent(transform, false);
            banner.transform.position = _game.Grid.CellToWorld(_game.Rooms.HeartCell) + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 1.85f;
            banner.transform.rotation = Quaternion.Euler(0f, 195f, 0f);
            banner.GetComponent<MeshFilter>().sharedMesh = Models.Banner;
            banner.GetComponent<MeshRenderer>().sharedMaterial = Iron;
            banner.AddComponent<Pop>();
        }

        void OnDestroy()
        {
            ActorView.PickLanded -= OnPick;
            ActorView.Loosed -= OnLoosed;
            Destroy(_bars);
            Destroy(_barMaterial);
            Destroy(_iron);
        }

        Vector3 At(int x, int z) => _game.Grid.CellToWorld(x, z);

        void OnLoosed(ActorView who, Vector3 to)
        {
            // Hidden is also whoever the player is looking out of, and that one's arrows are seen.
            if (who.Hidden && (who.Source is CreatureAI { Side: Side.Rival } || who.Source is HeroAI { IsGuard: true })) return;
            Missile.Throw(who.Kind, who.Chest + who.transform.forward * 0.25f + Vector3.up * 0.1f, to, transform, _fx);
        }

        // ---------------------------------------------------------------- digging and building

        void OnGems(int x, int z)
        {
            var at = At(x, z) + Vector3.up;
            _fx.Burst(FxKind.Sparks, at, 14, new Color(0.7f, 2f, 3f), 2.4f, 0.045f, 0.6f);
            _fx.Burst(FxKind.Chips, at, 5, new Color(0.15f, 0.60f, 0.95f, 1f), 2f, 0.05f, 0.9f);
            _light.Flash(at, new Color(0.5f, 1.8f, 2.8f), 2.6f, 0.5f);
            _sound.Play(Sfx.Coins, at, 0.7f);
        }

        void OnPick(ImpAI imp)
        {
            _light.SetDigProgress(imp.DigTarget, imp.DigProgress);
            var target = _game.Grid.CellToWorld(imp.DigTarget);
            var face = Vector3.Lerp(imp.transform.position, target, 0.5f) + Vector3.up * 0.35f;
            bool gold = _game.Grid.GetTileState(imp.DigTarget.x, imp.DigTarget.y) == TileState.GoldSeam;
            var chips = imp.IsAtGems ? new Color(0.15f, 0.60f, 0.95f, 1f) : gold ? new Color(0.9f, 0.55f, 0.13f, 1f) : Stone * 0.7f;

            _fx.Burst(FxKind.Sparks, face, 5, new Color(2.6f, 1.5f, 0.5f), 2.2f, 0.035f, 0.35f);
            _fx.Burst(FxKind.Chips, face, 2, chips, 1.7f, 0.05f, 0.6f);
            _sound.Play(Sfx.Pick, face, 0.55f);
        }

        void OnDug(int x, int z, TileState was)
        {
            // Bridged, not dug. Or by somebody else, too far off to be seen or heard.
            if (was == TileState.Water || _rival != null && !_game.Fog.IsExplored(x, z)) return;

            var at = At(x, z) + Vector3.up * 0.4f;
            _fx.Burst(FxKind.Chips, at, 16, Stone * 0.75f, 2.4f, 0.12f, 1.0f, 0.5f, 0.35f);
            _fx.Burst(FxKind.Dust, at, 9, new Color(0.30f, 0.25f, 0.21f, 0.5f), 0.9f, 0.5f, 1.5f, 0.15f, 0.35f);
            _sound.Play(Sfx.Rubble, at, 0.8f);

            if (was != TileState.GoldSeam) return;
            _fx.Burst(FxKind.Chips, at, 14, new Color(1f, 0.60f, 0.13f, 1f), 2.6f, 0.07f, 1.1f, 0.7f, 0.3f);
            _fx.Burst(FxKind.Sparks, at, 12, new Color(2.8f, 1.8f, 0.5f), 2.6f, 0.04f, 0.6f);
            _light.Flash(at, new Color(2.2f, 1.3f, 0.35f), 2.6f, 0.5f);
            _sound.Play(Sfx.Coins, at, 0.9f);
        }

        void OnRoomChanged(int x, int z)
        {
            var at = At(x, z) + Vector3.up * 0.08f;
            bool built = _game.Rooms.GetRoom(x, z) != RoomType.None;
            _fx.Burst(FxKind.Dust, at, 6, new Color(0.42f, 0.36f, 0.30f, 0.5f), 1.0f, 0.34f, 0.9f, 0.05f, 0.4f);
            if (built) _fx.Burst(FxKind.Sparks, at, 8, new Color(2.2f, 1.5f, 0.6f), 1.8f, 0.035f, 0.45f, 0.5f, 0.4f);
            _sound.Play(Sfx.Build, at, 0.9f);
        }

        void OnGold(int gold, int capacity)
        {
            if (gold > _lastGold) _sound.Play(Sfx.Coins, 0.28f);
            _lastGold = gold;
        }

        // ---------------------------------------------------------------- fighting

        void OnHit(ICombatant victim, int amount)
        {
            if ((_rival != null || _game.Dungeon.Fortress != null) && !_game.Fog.IsExplored(victim.Cell)) return;

            var view = ActorView.Of(victim);
            if (view != null) view.Hit();
            var at = view != null ? view.Chest : victim.Position + Vector3.up * 0.9f;

            if (victim is Defence door)
            {
                _fx.Burst(FxKind.Chips, at - Vector3.up * 0.4f, 6, door.Kind == DefenceKind.WoodDoor ? new Color(0.40f, 0.22f, 0.10f, 1f) : Stone, 1.8f, 0.06f, 0.7f);
                _sound.Play(door.Kind == DefenceKind.WoodDoor ? Sfx.Thud : Sfx.Clash, at, 0.7f);
                return;
            }

            bool steel = victim is HeroAI || victim is DungeonHeart { Side: Side.Hero };
            _fx.Burst(FxKind.Sparks, at, steel ? 10 : 4, new Color(2.8f, 1.9f, 0.9f), 2.4f, 0.04f, 0.3f);
            if (!steel) _fx.Burst(FxKind.Chips, at, 7, new Color(0.45f, 0.02f, 0.02f, 1f), 1.7f, 0.05f, 0.7f);
            if (victim.IsStructure)
            {
                _fx.Burst(FxKind.Motes, at, 6, new Color(2.6f, 0.2f, 0.1f, 1f), 1.2f, 0.12f, 1f, 0.6f, 0.3f);
                _game.Rig.Shake(0.10f);
            }

            _sound.Play(steel ? Sfx.Clash : Sfx.Thud, at, 0.75f);
        }

        ActorView Embody(HeroAI hero) => ActorView.Create(hero, Models.Of(hero.Record), transform, _fx, Color.clear);

        ActorView Embody(CreatureAI creature) => ActorView.Create(creature, Models.Of(creature.Kind, creature.Was), transform, _fx,
            creature.Side == Side.Rival ? RoomView.ForeignTint : creature.Kind == CreatureKind.Turncoat ? new Color(1.3f, 0.16f, 0.12f, 0.38f) : Color.clear);

        ActorView Embody(RivalDigger digger) => ActorView.Create(digger, ModelKind.Imp, transform, _fx, RoomView.ForeignTint);

        /// <summary>What the other keeper's people or a garrison do in the dark is not for the player to see.</summary>
        void HideUnseen()
        {
            if (_rival == null && _game.Dungeon.Fortress == null) return;

            foreach (var view in ActorView.All)
            {
                if (view.Source == null || !(view.Source is ICombatant who) || who.Side != Side.Rival && !(who is HeroAI { IsGuard: true })) continue;
                bool dark = !_game.Fog.IsExplored(who.Cell);
                if (view.Hidden != dark) view.Hidden = dark;
            }
        }

        readonly Dictionary<Captive, CaptiveBody> _captives = new Dictionary<Captive, CaptiveBody>();

        void Embody(Captive captive)
        {
            var body = new GameObject("Captive").AddComponent<CaptiveBody>();
            body.transform.SetParent(transform, false);
            body.transform.SetPositionAndRotation(At(captive.Cell.x, captive.Cell.y), Quaternion.Euler(0f, 180f, 0f));
            body.Captive = captive;
            _captives[captive] = body;
            ActorView.Create(body, Models.Of(captive.Who), transform, _fx, Lang.Sweet ? Color.clear : new Color(0.35f, 0.36f, 0.45f, 0.35f));

            var cage = body.gameObject;
            cage.AddComponent<MeshFilter>().sharedMesh = Models.Cage;
            cage.AddComponent<MeshRenderer>().sharedMaterial = Iron;
        }

        Material _iron;
        Material Iron => _iron != null ? _iron : _iron = new Material(Resources.Load<Shader>("Shaders/DKEntity"));

        void OnCaptive(Captive captive, Fate fate)
        {
            var at = At(captive.Cell.x, captive.Cell.y);
            if (fate == Fate.Taken) Embody(captive);
            else if (_captives.TryGetValue(captive, out var body))
            {
                _captives.Remove(captive);
                Destroy(body.gameObject);
            }

            _fx.Burst(FxKind.Dust, at, 7, new Color(0.34f, 0.31f, 0.30f, 0.5f), 1.1f, 0.3f, 0.8f, 0.05f, 0.3f);
            _sound.Play(fate == Fate.Ransomed ? Sfx.Coins : Sfx.Clash, at, 0.8f);
        }

        void OnRaid(HeroAI hero)
        {
            var at = hero.transform.position;
            bool lord = HeroCatalog.Commands(hero.Kind);
            Embody(hero);
            // Somebody has taken a post, a long way off and without a word.
            if (hero.IsGuard) return;

            _light.Flash(at + Vector3.up, new Color(2.5f, 4f, 7f), 6f, 1.1f);
            _fx.Ring(at, 3.5f, new Color(0.8f, 1.5f, 3f, 1f), 0.9f);
            _fx.Burst(FxKind.Motes, at + Vector3.up * 0.6f, 22, new Color(0.6f, 1.2f, 2.6f, 1f), 1.7f, 0.1f, 1.1f, 0.6f, 0.4f);
            _sound.Play(Sfx.Alarm);
            if (lord) _game.Rig.Shake(0.35f);
        }

        void OnDugThrough(Vector2Int cell)
        {
            var at = At(cell.x, cell.y);
            _fx.Burst(FxKind.Dust, at + Vector3.up * 0.4f, 24, new Color(0.35f, 0.30f, 0.26f, 0.6f), 1.8f, 0.35f, 1.3f, 0.5f, 0.6f);
            _sound.Play(Sfx.Rubble, at);
            _sound.Play(Sfx.Alarm);
        }

        void OnFind(Find find)
        {
            var at = At(find.Cell.x, find.Cell.y);
            _light.Flash(at + Vector3.up, new Color(5f, 3.6f, 1.4f), 5f, 1.2f);
            _fx.Ring(at + Vector3.up * 0.1f, 2.6f, new Color(2.2f, 1.6f, 0.6f, 1f), 0.9f);
            _sound.Play(Sfx.Learned, at);
        }

        float _dust;

        /// <summary>A roof about to come down says so, right where it will.</summary>
        void ShakeDust()
        {
            _dust -= Time.deltaTime;
            if (_dust > 0f) return;
            _dust = 0.12f;

            foreach (var cell in _game.Incidents.Cells)
            {
                var at = At(cell.x, cell.y) + new Vector3(Random.Range(-0.4f, 0.4f), 1.1f, Random.Range(-0.4f, 0.4f));
                _fx.Burst(FxKind.Dust, at, 1, new Color(0.55f, 0.46f, 0.38f, 0.5f), 0.2f, 0.22f, 1.1f, -0.9f, 0.2f);
                if (Random.value < 0.3f) _fx.Ring(At(cell.x, cell.y) + Vector3.up * 0.05f, 0.7f, new Color(1.6f, 0.5f, 0.15f, 1f), 0.5f);
            }
        }

        /// <summary>One crash and one jolt, however many tiles came down.</summary>
        void OnRoofFell(IReadOnlyList<Vector2Int> cells)
        {
            var middle = Vector3.zero;
            int seen = 0;
            foreach (var cell in cells)
            {
                if (!_game.Fog.IsExplored(cell)) continue;

                // From above: the rock is back already, and would hide anything thrown inside it.
                var at = At(cell.x, cell.y) + Vector3.up * 1.3f;
                _fx.Burst(FxKind.Chips, at, 22, Stone * 1.4f, 2.2f, 0.15f, 1.3f, 0.2f, 0.45f);
                _fx.Burst(FxKind.Dust, at, 26, new Color(0.75f, 0.66f, 0.56f, 0.8f), 1.5f, 0.6f, 2.2f, 0.1f, 0.5f);
                // No torch is left there to show it by.
                _light.Flash(at, new Color(1.5f, 1.2f, 0.9f), 2.6f, 1.2f);
                middle += at;
                seen++;
            }

            if (seen == 0) return;
            _sound.Play(Sfx.Rubble, middle / seen);
            _game.Rig.Shake(0.25f);
        }

        void OnHeroGone(HeroAI hero, bool killed, int loot)
        {
            if (!killed || hero == null) return;

            _sound.Play(Sfx.Whistle, hero.transform.position, 0.8f);
            if (loot > 0) _sound.Play(Sfx.Coins, hero.transform.position);
        }

        void OnCreatureArrived(CreatureAI creature)
        {
            Embody(creature);
            if (!_game.Fog.IsExplored(creature.CurrentCell)) return;

            var at = creature.transform.position;
            _light.Flash(at + Vector3.up, new Color(3f, 0.9f, 6f), 5f, 1f);
            _fx.Ring(at + Vector3.up * 0.15f, 3f, new Color(1.5f, 0.5f, 3f, 1f), 0.8f);
            _fx.Burst(FxKind.Motes, at + Vector3.up * 0.4f, 20, new Color(1.1f, 0.4f, 2.4f, 1f), 1.6f, 0.1f, 1.2f, 0.8f, 0.5f);
            _sound.Play(Sfx.Portal, at);
        }

        // ---------------------------------------------------------------- the player's own hand

        void OnCast(Spell spell, Vector2Int cell)
        {
            var at = At(cell.x, cell.y);
            switch (spell)
            {
                case Spell.Lightning:
                    Bolt.Strike(at, transform);
                    _light.Flash(at + Vector3.up * 0.8f, new Color(5f, 7f, 12f), 7f, 0.45f);
                    _fx.Ring(at, 3.4f, new Color(1.3f, 2.2f, 4f, 1f), 0.4f);
                    _fx.Burst(FxKind.Sparks, at + Vector3.up * 0.1f, 34, new Color(1.6f, 2.6f, 4.5f), 5f, 0.05f, 0.5f, 0.5f);
                    _fx.Burst(FxKind.Dust, at, 8, new Color(0.2f, 0.2f, 0.25f, 0.6f), 1.2f, 0.5f, 1.4f, 0.2f, 0.5f);
                    _sound.Play(Sfx.Zap, at);
                    _game.Rig.Shake(0.22f);
                    break;

                case Spell.Heal:
                    _light.Flash(at + Vector3.up * 0.7f, new Color(0.8f, 4.5f, 1.4f), 5f, 1.2f);
                    _fx.Ring(at, 5f, new Color(0.4f, 2.2f, 0.7f, 1f), 0.9f);
                    _fx.Burst(FxKind.Motes, at + Vector3.up * 0.1f, 46, new Color(0.4f, 2.2f, 0.7f, 1f), 0.9f, 0.10f, 1.7f, 1.1f, 1.8f);
                    _sound.Play(Sfx.Heal, at);
                    break;

                case Spell.Rally:
                    Flag.Plant(at, transform, CreatureAI.RallySeconds);
                    _light.Flash(at + Vector3.up * 0.7f, new Color(6f, 1.2f, 0.7f), 5f, 1f);
                    _fx.Ring(at, 7f, new Color(3f, 0.6f, 0.3f, 1f), 0.9f);
                    _sound.Play(Sfx.Horn);
                    break;

                default:
                    _light.Flash(at + Vector3.up * 0.5f, new Color(5f, 1.7f, 0.5f), 4f, 0.8f);
                    _fx.Ring(at, 2f, new Color(2.6f, 0.9f, 0.3f, 1f), 0.6f);
                    _fx.Burst(FxKind.Motes, at + Vector3.up * 0.2f, 26, new Color(2.4f, 0.8f, 0.2f, 1f), 1.6f, 0.09f, 0.9f, 0.9f, 0.2f);
                    _fx.Burst(FxKind.Dust, at, 8, new Color(0.18f, 0.13f, 0.12f, 0.7f), 0.8f, 0.45f, 1.2f, 0.5f, 0.2f);
                    _sound.Play(Sfx.Summon, at);
                    break;
            }
        }

        void OnDropped(IGrabbable target, Vector2Int cell)
        {
            var at = At(cell.x, cell.y);
            _fx.Burst(FxKind.Dust, at, 7, new Color(0.34f, 0.29f, 0.25f, 0.5f), 1.1f, 0.3f, 0.8f, 0.05f, 0.15f);
            _sound.Play(Sfx.Thud, at, 0.7f);
        }

        void OnSlapped(IGrabbable target)
        {
            var view = ActorView.Of(target);
            if (view == null) return;

            view.Hit();
            _fx.Burst(FxKind.Sparks, view.Chest, 8, new Color(2.6f, 1.6f, 0.6f), 2.2f, 0.045f, 0.3f);
            _sound.Play(Sfx.Slap, view.Chest);
        }

        // ---------------------------------------------------------------- health bars

        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Color> _c = new List<Color>();
        readonly List<int> _t = new List<int>();

        void BuildBars()
        {
            _barMaterial = Fx.NewMaterial(3, 0f, true);
            _barMaterial.renderQueue = 3500;
            _bars = new Mesh { name = "Bars" };
            _bars.MarkDynamic();
            var go = new GameObject("Bars", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = _bars;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _barMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// What the music goes by. Raiders in the dungeon are half of it, and the rest is a commander
        /// among them, a storm, or a heart that will not take much more.
        /// </summary>
        float Tension()
        {
            if (_game.Director.Finished) return 0f;
            bool raided = _game.Heroes.HeroCount > 0 || _rival != null && _rival.Phase == RivalPhase.Marching;
            if (!raided) return _game.Heroes.LordSent ? 1f : 0f;
            if (_game.Heroes.LordSent || _game.Heroes.IsStormed || _game.Heart.Damage > 0.5f) return 1f;
            foreach (var hero in _game.Heroes.Heroes) if (HeroCatalog.Commands(hero.Kind)) return 1f;
            return 0.5f;
        }

        /// <summary>All of them in one mesh, remade every frame: a dozen quads, one draw.</summary>
        void LateUpdate()
        {
            ShakeDust();
            HideUnseen();
            _sound.Dread = Mathf.MoveTowards(_sound.Dread, Tension(), Time.unscaledDeltaTime * 0.4f);

            _v.Clear();
            _c.Clear();
            _t.Clear();
            var cam = _game.Rig.Camera.transform;
            float size = Mathf.Clamp(_game.Rig.Distance / 15f, 0.8f, 2f);

            foreach (var view in ActorView.All)
            {
                if (!view.ShowsBar(out float health, out int level, out bool hostile)) continue;

                var at = view.Top;
                float w = (hostile ? 0.62f : 0.5f) * size, h = 0.065f * size;
                Bar(cam, at, 0f, w + 0.035f * size, h + 0.035f * size, new Color(0.01f, 0.008f, 0.008f, 0.85f));
                var full = hostile ? new Color(0.25f, 0.62f, 1f) : new Color(0.18f, 0.85f, 0.22f);
                var colour = Color.Lerp(new Color(1f, 0.10f, 0.05f), full, Mathf.Clamp01(health * 1.4f - 0.2f));
                Bar(cam, at, -(1f - health) * w * 0.5f, w * health, h, colour);
                for (int i = 0; i < level; i++)
                    Bar(cam, at + cam.up * (0.10f * size), (i - (level - 1) * 0.5f) * 0.10f * size, 0.06f * size, 0.06f * size, new Color(1.2f, 0.8f, 0.2f, 1f));
            }

            // A door says how much of it is left once somebody has started on it.
            foreach (var piece in _game.Defences.Pieces)
            {
                if (!piece.IsDoor || piece.Health >= piece.MaxHealth) continue;

                float left = piece.Health / (float)piece.MaxHealth;
                var over = piece.Position + Vector3.up * 1.2f;
                Bar(cam, over, 0f, 0.55f * size, 0.10f * size, new Color(0.01f, 0.008f, 0.008f, 0.85f));
                Bar(cam, over, -(1f - left) * 0.26f * size, 0.52f * size * left, 0.065f * size, new Color(0.95f, 0.72f, 0.25f));
            }

            _bars.Clear();
            _bars.SetVertices(_v);
            _bars.SetColors(_c);
            _bars.SetTriangles(_t, 0);
            _bars.bounds = new Bounds(_game.Grid.Center, Vector3.one * 200f);
        }

        void Bar(Transform cam, Vector3 at, float shift, float w, float h, Color colour)
        {
            if (w <= 0f) return;
            int n = _v.Count;
            var c = at + cam.right * shift;
            _v.Add(c - cam.right * (w * 0.5f) - cam.up * (h * 0.5f));
            _v.Add(c - cam.right * (w * 0.5f) + cam.up * (h * 0.5f));
            _v.Add(c + cam.right * (w * 0.5f) + cam.up * (h * 0.5f));
            _v.Add(c + cam.right * (w * 0.5f) - cam.up * (h * 0.5f));
            for (int i = 0; i < 4; i++) _c.Add(colour);
            _t.Add(n); _t.Add(n + 1); _t.Add(n + 2);
            _t.Add(n); _t.Add(n + 2); _t.Add(n + 3);
        }
    }

    /// <summary>Somebody in a cell, for the body to follow: there is no AI in there, only a line on a list.</summary>
    public class CaptiveBody : MonoBehaviour
    {
        public Captive Captive;
    }

    /// <summary>The standard creatures are called to. Stands as long as they will.</summary>
    public class Flag : MonoBehaviour
    {
        float _left;
        Material _material;

        public static void Plant(Vector3 at, Transform parent, float seconds)
        {
            var go = new GameObject("Flag", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 195f, 0f);
            go.transform.localScale = Vector3.one * 1.15f;
            var flag = go.AddComponent<Flag>();
            flag._left = seconds;
            flag._material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));
            go.GetComponent<MeshFilter>().sharedMesh = Models.Banner;
            go.GetComponent<MeshRenderer>().sharedMaterial = flag._material;
            go.AddComponent<Pop>();
        }

        void OnDestroy() => Destroy(_material);

        void Update()
        {
            _left -= Time.deltaTime;
            _material.SetFloat("_Fade", Mathf.Clamp01(1f - _left));
            if (_left <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>A lightning bolt: a jagged line that redraws itself a few times and goes.</summary>
    public class Bolt : MonoBehaviour
    {
        LineRenderer[] _lines;
        float _age, _redraw;
        Material _material;

        public static void Strike(Vector3 at, Transform parent)
        {
            var go = new GameObject("Bolt");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.AddComponent<Bolt>();
        }

        void Awake()
        {
            _material = Fx.NewMaterial(3, 1f);
            _lines = new LineRenderer[3];
            for (int i = 0; i < _lines.Length; i++)
            {
                var go = new GameObject("Arc");
                go.transform.SetParent(transform, false);
                var line = _lines[i] = go.AddComponent<LineRenderer>();
                line.sharedMaterial = _material;
                line.positionCount = 14;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.widthCurve = AnimationCurve.Linear(0f, i == 0 ? 0.10f : 0.045f, 1f, i == 0 ? 0.05f : 0.01f);
            }
        }

        void OnDestroy() => Destroy(_material);

        void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age > 0.38f)
            {
                Destroy(gameObject);
                return;
            }

            float glow = 1f - _age / 0.38f;
            var colour = new Color(3f, 4.6f, 9f, 1f) * glow;
            for (int i = 0; i < _lines.Length; i++) _lines[i].startColor = _lines[i].endColor = new Color(1f, 1f, 1f, glow);
            _material.SetColor("_Color", colour);

            _redraw -= Time.unscaledDeltaTime;
            if (_redraw > 0f) return;
            _redraw = 0.05f;

            for (int i = 0; i < _lines.Length; i++)
            {
                int n = _lines[i].positionCount;
                var lean = Random.insideUnitSphere * (i == 0 ? 0.2f : 1.4f);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)(n - 1);
                    var jag = Random.insideUnitSphere * (0.34f * Mathf.Sin(t * Mathf.PI));
                    _lines[i].SetPosition(k, transform.position + Vector3.up * (8f * (1f - t)) + jag + lean * (1f - t) * 1.5f);
                }
            }
        }
    }
}
