using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The body of anything that walks. It only ever reads the AI it follows, and it is not a
    /// child of it: a manager destroys its creature the instant it dies, and the body still has
    /// falling over to do.
    /// </summary>
    public class ActorView : MonoBehaviour
    {
        public static readonly List<ActorView> All = new List<ActorView>();

        static Shader _shader;

        public Component Source { get; private set; }

        /// <summary>Where the hand is carrying it, while it is.</summary>
        public Vector3 HeldAt;

        ImpAI _imp;
        CreatureAI _creature;
        HeroAI _hero;
        RivalDigger _digger;
        ModelKind _kind;
        Fx _fx;

        Transform _rig, _body, _head, _armL, _armR, _legL, _legR, _sack;
        Material _material;
        Color _tint;
        float _baseScale, _height;

        Vector3 _last;
        float _speed, _phase, _swing = 1f, _flash, _dying, _landing = 1f, _chipTimer, _moteTimer;
        int _seenSwings, _seenPrayers, _seenTricks;
        bool _dead, _gone;

        /// <summary>Raised when a pick lands on rock. Sound and rubble hang off it.</summary>
        public static event System.Action<ImpAI> PickLanded;

        /// <summary>Raised when one that hits from afar lets go, with where it was aiming.</summary>
        public static event System.Action<ActorView, Vector3> Loosed;

        public ModelKind Kind => _kind;

        /// <summary>Nothing under it: it does not walk, it drifts.</summary>
        bool Floats => _kind == ModelKind.Fly || _kind == ModelKind.Wraith;

        ICombatant _aim;

        /// <summary>Not drawn: the camera is behind its eyes.</summary>
        public bool Hidden
        {
            get => _hidden;
            set
            {
                _hidden = value;
                foreach (var part in GetComponentsInChildren<MeshRenderer>(true)) part.enabled = !value;
            }
        }

        bool _hidden, _away;

        /// <summary>Off the ground, for whoever looks out of it.</summary>
        public float EyeHeight => _height * _baseScale * 0.86f;

        public static ActorView Create(Component source, ModelKind kind, Transform parent, Fx fx, Color tint)
        {
            var go = new GameObject(kind + " body");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<ActorView>();
            view.Source = source;
            view._imp = source as ImpAI;
            view._creature = source as CreatureAI;
            view._hero = source as HeroAI;
            view._digger = source as RivalDigger;
            // One off a save has swung before, and is not to be seen doing it all again.
            view._seenSwings = view._creature != null ? view._creature.Swings : view._hero != null ? view._hero.Swings : 0;
            view._seenPrayers = view._hero != null ? view._hero.Prayers : 0;
            view._kind = kind;
            view._fx = fx;
            view._tint = tint;
            view.Build();
            return view;
        }

        public static ActorView Of(object source)
        {
            for (int i = 0; i < All.Count; i++)
                if (ReferenceEquals(All[i].Source, source)) return All[i];

            return null;
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        void OnDestroy() => Destroy(_material);

        // Subscribers from the last run must not hear about this one.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            PickLanded = null;
            Loosed = null;
        }

        float _seed;

        void Build()
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/DKEntity");
            _material = new Material(_shader);
            _material.SetColor("_Tint", _tint);

            var model = Models.Get(_kind);
            _baseScale = model.Scale;
            _height = model.Height;

            _rig = new GameObject("Rig").transform;
            _rig.SetParent(transform, false);
            _body = AddPart("Body", model.Body, _rig);
            _head = AddPart("Head", model.Head, _body, model.Body.Joint);
            _armL = AddPart("ArmL", model.ArmL, _body, model.Body.Joint);
            _armR = AddPart("ArmR", model.ArmR, _body, model.Body.Joint);
            _legL = AddPart("LegL", model.LegL, _rig);
            _legR = AddPart("LegR", model.LegR, _rig);

            if (_imp != null || _digger != null || _hero != null && !HeroCatalog.Commands(_hero.Kind))
            {
                _sack = AddPart("Sack", new Models.Part { Mesh = Models.Sack, Joint = new Vector3(0f, _height * 0.59f, _kind == ModelKind.Sapper ? -0.26f : -0.14f) },
                                _body, model.Body.Joint);
                _sack.gameObject.SetActive(false);
            }

            _seed = Random.value * 6.28f;
            transform.position = _last = Source.transform.position;
            transform.rotation = Source.transform.rotation;
            transform.localScale = Vector3.one * 0.01f;
        }

        Transform AddPart(string name, Models.Part part, Transform parent, Vector3 parentJoint = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = part.Joint - parentJoint;
            if (part.Mesh == null) return go.transform;

            go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            return go.transform;
        }

        // ---------------------------------------------------------------- what others need to know

        public Vector3 Top => transform.position + Vector3.up * (_height * transform.localScale.y + 0.10f);

        public Vector3 Chest => transform.position + Vector3.up * (_height * 0.5f * transform.localScale.y);

        public bool ShowsBar(out float health, out int level, out bool hostile)
        {
            health = 1f;
            level = 0;
            hostile = _hero != null;
            if (_dead || _gone || _hidden || Source == null) return false;

            if (_hero != null)
            {
                health = _hero.Health / (float)Mathf.Max(1, _hero.MaxHealth);
                return true;
            }

            if (_digger != null)
            {
                hostile = true;
                health = _digger.Health / (float)RivalDigger.MaxHealth;
                return health < 1f;
            }

            if (_creature == null) return false;
            hostile = _creature.Side == Side.Rival;
            health = _creature.Health / (float)Mathf.Max(1, _creature.MaxHealth);
            level = _creature.Level;
            return health < 1f || level > 0;
        }

        public void Hit() => _flash = 1f;

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            if (_dead || _gone || Source == null)
            {
                TickLeaving();
                return;
            }

            float dt = Time.deltaTime;
            bool held = (_imp != null && _imp.IsHeld) || (_creature != null && _creature.IsHeld);

            if (_creature != null && !_creature.IsAlive || _hero != null && _hero.Health <= 0 || _digger != null && !_digger.IsAlive)
            {
                _dead = true;
                if (_fx != null && !_hidden) _fx.Burst(FxKind.Dust, transform.position + Vector3.up * 0.1f, 6, new Color(0.25f, 0.22f, 0.2f, 0.5f), 0.7f, 0.3f, 1f, 0.2f);
                return;
            }

            // Through the hero gate and gone, or back again.
            if (_creature != null && _creature.IsAway != _away)
            {
                _away = !_away;
                Hidden = _away;
                _last = Source.transform.position;
                if (_fx != null) _fx.Burst(FxKind.Motes, _last + Vector3.up * 0.4f, 16, new Color(0.45f, 1f, 2.2f, 1f), 1.2f, 0.09f, 1f, 0.8f, 0.4f);
            }

            if (held)
            {
                Dangle();
                return;
            }

            var at = Source.transform.position;
            if (_landing <= 0f) _last = at;     // just dropped: that was not walking
            if (dt > 0f)
            {
                var moved = at - _last;
                moved.y = 0f;
                _speed = Mathf.Lerp(_speed, moved.magnitude / dt, 1f - Mathf.Exp(-12f * dt));
                _last = at;
            }

            _landing = Mathf.Min(1f, _landing + dt * 4f);
            at.y = (1f - _landing) * (1f - _landing) * 0.8f;
            transform.position = at;
            transform.rotation = Source.transform.rotation;

            float size = _baseScale * (_creature != null ? 1f + 0.07f * _creature.Level : 1f);
            float squash = _landing < 1f ? 0.8f + 0.2f * _landing : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(size, size * squash, size),
                                                1f - Mathf.Exp(-9f * Mathf.Max(dt, 0.0001f)));

            Animate(dt);
            Colour(Time.unscaledDeltaTime);
        }

        void Animate(float dt)
        {
            float walk = Mathf.Clamp01(_speed / 1.2f);
            _phase += _speed * dt * (_kind == ModelKind.Beetle ? 16f : _kind == ModelKind.Troll || _kind == ModelKind.Lord || _kind == ModelKind.Breaker ? 7.5f : 11f);
            float step = Mathf.Sin(_phase);
            float breathe = Mathf.Sin(DungeonLight.Clock * 2.1f + GetInstanceSeed());

            // Remembered, because a blow that kills leaves nobody to have been aiming at.
            var enemy = _creature != null ? _creature.Enemy : _hero != null ? _hero.Enemy : null;
            if (enemy != null) _aim = enemy;

            int swings = _creature != null ? _creature.Swings : _hero != null ? _hero.Swings : 0;
            if (_imp == null && swings != _seenSwings)
            {
                _seenSwings = swings;
                _swing = 0f;
                int reach = _creature != null ? _creature.Reach : _hero != null ? _hero.Reach : 1;
                // The cast is what lets Unity say that the body is gone.
                if (reach > 1 && _aim as Object != null) Loosed?.Invoke(this, _aim.Position + Vector3.up * (_aim.IsStructure ? 0.8f : 0.4f));
            }

            _swing = Mathf.Min(1f, _swing + dt * 2.6f);
            // Wind up for a third of it, then come down fast.
            float strike = _swing < 0.3f ? -_swing / 0.3f * 0.7f : Mathf.Lerp(1f, 0f, (_swing - 0.3f) / 0.7f);
            if (_swing >= 1f) strike = 0f;

            var bodyPos = _bodyHome;
            float lean = walk * 9f, armSwing = step * 34f * walk;
            var right = Quaternion.Euler(armSwing, 0f, 0f);
            var left = Quaternion.Euler(-armSwing, 0f, 0f);
            var head = Quaternion.Euler(breathe * 2f, Mathf.Sin(DungeonLight.Clock * 0.7f + GetInstanceSeed() * 3f) * 16f * (1f - walk), 0f);
            _rig.localPosition = Vector3.zero;
            _rig.localRotation = Quaternion.identity;

            switch (_kind)
            {
                case ModelKind.Fly:
                {
                    float beat = Mathf.Sin(DungeonLight.Clock * 62f) * 48f;
                    left = Quaternion.Euler(0f, 0f, -beat - 12f);
                    right = Quaternion.Euler(0f, 0f, beat + 12f);
                    _rig.localPosition = Vector3.up * (breathe * 0.05f);
                    lean = walk * 18f + Mathf.Max(0f, strike) * 40f;
                    _rig.localPosition += Vector3.forward * (Mathf.Max(0f, strike) * 0.25f);
                    break;
                }
                case ModelKind.Wraith:
                    left = Quaternion.Euler(-28f + breathe * 7f, 0f, -10f);
                    right = Quaternion.Euler(-28f - breathe * 7f - Mathf.Max(0f, strike) * 95f, 0f, 10f);
                    _rig.localPosition = Vector3.up * (0.05f + breathe * 0.035f) + Vector3.forward * (Mathf.Max(0f, strike) * 0.25f);
                    lean = walk * 16f + Mathf.Max(0f, strike) * 26f;
                    break;
                case ModelKind.Beetle:
                    lean = -Mathf.Max(0f, strike) * 14f;
                    bodyPos.y += Mathf.Abs(step) * 0.012f * walk + breathe * 0.004f;
                    _rig.localPosition = Vector3.forward * (strike * 0.18f);
                    head = Quaternion.Euler(-strike * 22f, Mathf.Sin(DungeonLight.Clock * 1.3f + GetInstanceSeed()) * 9f, 0f);
                    break;
                default:
                    bodyPos.y += Mathf.Abs(step) * 0.028f * walk + breathe * 0.005f;
                    if (strike != 0f)
                    {
                        right = Quaternion.Euler(strike < 0f ? strike * 190f : -130f * strike + 40f, 0f, 0f);
                        lean += strike * 14f;
                        _rig.localPosition = Vector3.forward * (Mathf.Max(0f, strike) * 0.10f);
                    }
                    else if (_swing >= 1f && walk < 0.1f) right = Quaternion.Euler(-14f + breathe * 3f, 0f, 0f);
                    break;
            }

            bool resting = false;

            if (_imp != null)
            {
                if (_imp.State == ImpState.Digging)
                {
                    float before = _chipTimer;
                    Hack(dt, ref left, ref right, ref lean);
                    if ((int)before != (int)_chipTimer) PickLanded?.Invoke(_imp);
                }

                if (_imp.Swings != _seenSwings)
                {
                    _seenSwings = _imp.Swings;
                    if (_imp.IsPossessed && _imp.HasDigTarget) PickLanded?.Invoke(_imp);
                }

                if (_imp.State == ImpState.Defending && walk < 0.2f) Hack(dt, ref left, ref right, ref lean);

                bool loaded = _imp.CarriedGold > 0;
                if (_sack.gameObject.activeSelf != loaded) _sack.gameObject.SetActive(loaded);
                if (loaded)
                {
                    lean += 13f;
                    left = Quaternion.Euler(-150f, 0f, 18f);
                }
            }

            if (_creature != null)
            {
                if (_creature.State == CreatureState.Sleeping)
                {
                    resting = true;
                    _moteTimer -= dt;
                    if (_moteTimer <= 0f && _fx != null && !_hidden)
                    {
                        _moteTimer = 0.7f;
                        bool mending = _creature.Health < _creature.MaxHealth;
                        _fx.Burst(FxKind.Motes, Chest, 1, mending ? new Color(0.25f, 1.1f, 0.4f, 0.8f) : new Color(0.35f, 0.5f, 1.1f, 0.6f), 0.25f, 0.09f, 1.8f, 1f);
                    }
                }
                else if (_creature.State == CreatureState.Eating && walk < 0.1f)
                {
                    lean += 24f + 9f * Mathf.Sin(DungeonLight.Clock * 9f);
                    head = Quaternion.Euler(18f, 0f, 0f);
                }
                else if (_creature.CurrentJob == JobKind.Research)
                {
                    // Down the page, and up again to turn it.
                    float page = DungeonLight.Clock * 0.35f % 1f;
                    head = Quaternion.Euler(20f, Mathf.Sin(DungeonLight.Clock * 1.7f) * 9f, 0f);
                    right = Quaternion.Euler(-62f, page > 0.85f ? -50f * Mathf.Sin((page - 0.85f) / 0.15f * Mathf.PI) : 0f, 0f);
                    if (_kind == ModelKind.Scribe) left = Quaternion.Euler(-38f, 0f, 0f);
                }
                else if (_creature.CurrentJob == JobKind.Manufacture)
                {
                    float before = _chipTimer;
                    _chipTimer += dt / 0.7f;
                    float t = _chipTimer % 1f;
                    float lift = t < 0.7f ? Mathf.SmoothStep(0f, 1f, t / 0.7f) : 1f - (t - 0.7f) / 0.3f;
                    right = Quaternion.Euler(-120f * lift + 5f, 0f, 0f);
                    lean += 12f - lift * 12f;
                    if ((int)before != (int)_chipTimer && _fx != null)
                        _fx.Burst(FxKind.Sparks, transform.position + transform.forward * 0.28f + Vector3.up * 0.34f, 5, new Color(3f, 1.4f, 0.4f), 1.7f, 0.03f, 0.3f);
                }
                else if (_creature.CurrentJob == JobKind.Train)
                {
                    _phase += dt * 7f;
                    float jab = Mathf.Max(0f, Mathf.Sin(_phase));
                    right = Quaternion.Euler(-110f * jab, 0f, 0f);
                    _rig.localPosition += Vector3.forward * (jab * 0.10f);
                    lean += jab * 12f;
                    if (_kind == ModelKind.Beetle) head = Quaternion.Euler(-22f * jab, 0f, 0f);
                }
            }

            if (_hero != null && _hero.Prayers != _seenPrayers)
            {
                _seenPrayers = _hero.Prayers;
                _swing = 0f;
                var saved = Of(_hero.Blessed);
                if (saved != null && _fx != null) _fx.Burst(FxKind.Motes, saved.Chest, 14, new Color(2.4f, 2f, 0.9f, 1f), 0.6f, 0.09f, 1.1f, 1f, 0.2f);
            }

            if (_hero != null && _hero.Tricks != _seenTricks)
            {
                _seenTricks = _hero.Tricks;
                if (_kind == ModelKind.Huntress)
                {
                    // Comes down where she jumped to, instead of simply being there.
                    _landing = 0f;
                    if (_fx != null) _fx.Burst(FxKind.Motes, Chest, 18, new Color(0.9f, 1.8f, 2.6f, 1f), 1.3f, 0.08f, 0.8f, 0.5f, 0.2f);
                }
                else
                {
                    _swing = 0f;
                    var bought = Of(_hero.Bribed);
                    if (bought != null && _fx != null) _fx.Burst(FxKind.Motes, bought.Chest, 18, new Color(3f, 2.1f, 0.5f, 1f), 0.8f, 0.08f, 1.1f, 0.8f, 0.2f);
                }
            }

            if (_digger != null)
            {
                bool loaded = _digger.Gold > 0;
                if (_sack.gameObject.activeSelf != loaded) _sack.gameObject.SetActive(loaded);
            }

            if (_hero != null && _hero.IsTunnelling || _digger != null && _digger.State == DiggerState.Digging)
            {
                float before = _chipTimer;
                Hack(dt, ref left, ref right, ref lean);
                if ((int)before != (int)_chipTimer && _fx != null && !_hidden)
                    _fx.Burst(FxKind.Dust, transform.position + transform.forward * 0.5f + Vector3.up * 0.4f, 4, new Color(0.35f, 0.30f, 0.26f, 0.6f), 0.9f, 0.22f, 0.8f, 0.4f, 0.2f);
            }

            if (_hero != null && _sack != null)
            {
                bool loaded = _hero.CarriedGold > 0;
                if (_sack.gameObject.activeSelf != loaded) _sack.gameObject.SetActive(loaded);
            }

            if (resting)
            {
                if (_kind == ModelKind.Beetle || _kind == ModelKind.Fly)
                {
                    bodyPos.y = _bodyHome.y * 0.55f + breathe * 0.008f;
                    if (_kind == ModelKind.Fly)
                    {
                        _rig.localPosition = Vector3.down * 0.24f;
                        left = Quaternion.Euler(0f, 42f, -8f);
                        right = Quaternion.Euler(0f, -42f, 8f);
                    }
                }
                else
                {
                    _rig.localRotation = Quaternion.Euler(-82f, 0f, 0f);
                    _rig.localPosition = new Vector3(0f, 0.17f, _height * 0.42f);
                    bodyPos.y += breathe * 0.006f;
                }

                lean = 0f;
            }

            _body.localPosition = bodyPos;
            _body.localRotation = Quaternion.Euler(lean, 0f, step * 2.5f * walk);
            _head.localRotation = head;
            _armL.localRotation = left;
            _armR.localRotation = right;

            float legs = 36f * walk;
            if (_kind == ModelKind.Beetle)
            {
                _legL.localRotation = Quaternion.Euler(0f, step * 17f * walk, Mathf.Cos(_phase) * 6f * walk);
                _legR.localRotation = Quaternion.Euler(0f, -step * 17f * walk, -Mathf.Cos(_phase) * 6f * walk);
            }
            else if (_kind == ModelKind.Fly)
            {
                _legL.localRotation = _legR.localRotation = Quaternion.Euler(walk * 25f + breathe * 6f, 0f, 0f);
            }
            else
            {
                _legL.localRotation = Quaternion.Euler(-step * legs, 0f, 0f);
                _legR.localRotation = Quaternion.Euler(step * legs, 0f, 0f);
            }
        }

        /// <summary>One full swing of a pick every 0.42 s, landing at the bottom of it.</summary>
        void Hack(float dt, ref Quaternion left, ref Quaternion right, ref float lean)
        {
            _chipTimer += dt / 0.42f;
            float t = _chipTimer % 1f;
            float lift = t < 0.62f ? Mathf.SmoothStep(0f, 1f, t / 0.62f) : 1f - (t - 0.62f) / 0.38f;
            right = Quaternion.Euler(-150f * lift + 20f, 0f, 0f);
            left = Quaternion.Euler(-120f * lift + 5f, 0f, 20f);
            lean = 16f - lift * 26f;
        }

        Vector3 _bodyHome => Models.Get(_kind).Body.Joint;

        float GetInstanceSeed() => _seed;

        void Dangle()
        {
            _landing = 0f;
            _speed = 0f;
            transform.position = Vector3.Lerp(transform.position, HeldAt - Vector3.up * (_height * _baseScale), 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            float kick = Mathf.Sin(DungeonLight.Clock * 13f);
            _rig.localRotation = Quaternion.Euler(Mathf.Sin(DungeonLight.Clock * 2.6f) * 11f, 0f, Mathf.Cos(DungeonLight.Clock * 3.1f) * 11f);
            _rig.localPosition = Vector3.zero;
            _body.localPosition = _bodyHome;
            _body.localRotation = Quaternion.identity;
            _head.localRotation = Quaternion.Euler(-12f, kick * 14f, 0f);
            float wave = _kind == ModelKind.Fly ? 50f * Mathf.Sin(DungeonLight.Clock * 62f) : 145f;
            _armL.localRotation = Quaternion.Euler(0f, 0f, -wave + kick * 16f);
            _armR.localRotation = Quaternion.Euler(0f, 0f, wave + kick * 16f);
            _legL.localRotation = Quaternion.Euler(kick * 38f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-kick * 38f, 0f, 0f);
            Colour(Time.unscaledDeltaTime);
        }

        void Colour(float dt)
        {
            _flash = Mathf.Max(0f, _flash - dt * 6f);
            var tint = _tint;
            if (_creature != null && _creature.Anger > 0.05f)
                tint = Color.Lerp(tint, new Color(1.5f, 0.35f, 0.25f, 0.85f), _creature.Anger);

            _material.SetColor("_Tint", tint);
            _material.SetColor("_Flash", new Color(1.6f, 1.1f, 0.8f, _flash * 0.4f));
        }

        /// <summary>
        /// Falls and burns away if it died; shrinks out of sight if it walked back through the
        /// door it came in by. Unscaled, so the Lord still goes down after the game has stopped.
        /// </summary>
        void TickLeaving()
        {
            _dying += Time.unscaledDeltaTime;

            if (!_dead)
            {
                _gone = true;
                transform.localScale = Vector3.one * (_baseScale * Mathf.Max(0.01f, 1f - _dying * 1.8f));
                transform.Rotate(0f, 500f * Time.unscaledDeltaTime, 0f);
                if (_dying > 0.55f) Destroy(gameObject);
                return;
            }

            float fall = Mathf.Clamp01(_dying / 0.45f);
            fall *= fall;
            bool lowSlung = _kind == ModelKind.Beetle || _kind == ModelKind.Fly;
            _rig.localRotation = Quaternion.Euler(lowSlung ? 0f : -86f * fall, 0f, lowSlung ? 178f * fall : 0f);
            _rig.localPosition = new Vector3(0f, (lowSlung ? 0.27f : 0.10f) * fall, 0f);
            _flash = 0f;
            Colour(0f);

            if (Lang.Sweet && _dying > 0.5f)
            {
                // Nobody burns in a kingdom of sugar: they roll over laughing and are off home.
                if (_fx != null) _fx.Burst(FxKind.Chips, transform.position + Vector3.up * 0.3f, 16, Color.white, 2f, 0.06f, 0.9f);
                (_dead, _gone, _dying) = (false, true, 0f);
                return;
            }

            float burn = Mathf.Clamp01((_dying - 1.1f) / 1.3f);
            _material.SetFloat("_Fade", burn);
            if (burn > 0f && burn < 0.8f && _fx != null && Random.value < Time.unscaledDeltaTime * 14f)
                _fx.Burst(FxKind.Motes, transform.position + Vector3.up * 0.1f, 1, new Color(1.6f, 0.5f, 0.12f, 1f), 0.4f, 0.07f, 1.2f, 1f, 0.25f);
            if (burn >= 1f) Destroy(gameObject);
        }
    }
}
