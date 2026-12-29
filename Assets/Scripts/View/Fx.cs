using UnityEngine;

namespace DK
{
    public enum FxKind
    {
        /// <summary>Soft grey puffs that hang about.</summary>
        Dust,
        /// <summary>Solid chips of stone, lit by whatever lights the dungeon.</summary>
        Chips,
        /// <summary>Hot streaks that fall.</summary>
        Sparks,
        /// <summary>Slow glowing motes that rise.</summary>
        Motes,
        /// <summary>A ring lying on the floor, spreading.</summary>
        Ring,
    }

    /// <summary>One particle system per kind, shared by the whole dungeon.</summary>
    public class Fx : MonoBehaviour
    {
        /// <summary>Particles carry 8-bit colour, so the brightness above white has to live in the material.</summary>
        const float Boost = 5f;

        ParticleSystem[] _systems;
        Material _soft, _glow, _solid, _ring;

        public static Material NewMaterial(int mode, float additive, bool throughWalls = false)
        {
            var material = new Material(Resources.Load<Shader>("Shaders/DKFx"));
            material.SetFloat("_Mode", mode);
            material.SetFloat("_Add", additive);
            if (throughWalls) material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            return material;
        }

        void Awake()
        {
            _soft = NewMaterial(0, 0f);
            _glow = NewMaterial(0, 1f);
            _ring = NewMaterial(4, 1f);
            _glow.SetColor("_Color", new Color(Boost, Boost, Boost, 1f));
            _ring.SetColor("_Color", new Color(Boost, Boost, Boost, 1f));
            _solid = new Material(Resources.Load<Shader>("Shaders/DKEntity"));

            _systems = new ParticleSystem[5];
            _systems[(int)FxKind.Dust] = Make("Dust", _soft, 0.05f, 1.7f, 0.35f, 400);
            _systems[(int)FxKind.Chips] = Make("Chips", _solid, 1.5f, 0f, 1f, 400);
            _systems[(int)FxKind.Sparks] = Make("Sparks", _glow, 0.9f, 0f, 1f, 500);
            _systems[(int)FxKind.Motes] = Make("Motes", _glow, -0.05f, 0f, 1f, 600);
            _systems[(int)FxKind.Ring] = Make("Ring", _ring, 0f, 3.4f, 0.4f, 40);

            var chips = _systems[(int)FxKind.Chips].GetComponent<ParticleSystemRenderer>();
            chips.renderMode = ParticleSystemRenderMode.Mesh;
            chips.mesh = ChipMesh();
            chips.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var spin = _systems[(int)FxKind.Chips].rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);

            var streaks = _systems[(int)FxKind.Sparks].GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.05f;
            streaks.lengthScale = 1.2f;

            _systems[(int)FxKind.Ring].GetComponent<ParticleSystemRenderer>().renderMode =
                ParticleSystemRenderMode.HorizontalBillboard;
        }

        void OnDestroy()
        {
            Destroy(_soft);
            Destroy(_glow);
            Destroy(_ring);
            Destroy(_solid);
        }

        ParticleSystem Make(string name, Material material, float gravity, float grow, float shrinkTo, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var system = go.AddComponent<ParticleSystem>();
            system.Stop();

            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = max;
            main.loop = true;

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                grow > 0f ? AnimationCurve.EaseInOut(0f, shrinkTo, 1f, grow) : AnimationCurve.Linear(0f, 1f, 1f, 0f));

            if (grow > 0f || material == _glow)
            {
                var fade = system.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            system.Play();
            return system;
        }

        /// <summary>A lump with flat sides. The colour comes from the particle.</summary>
        static Mesh ChipMesh()
        {
            var clay = new Sculpt().Paint(1f, 1f, 1f, 0.25f).Box(0f, 0f, 0f, 0.5f, 0.38f, 0.42f, 0.08f, 20f, 30f, 10f);
            return clay.Bake("Chip", 0.3f);
        }

        /// <summary>Throws particles out of a point.</summary>
        public void Burst(FxKind kind, Vector3 at, int count, Color colour, float speed, float size, float life,
                          float up = 0.5f, float spread = 0.1f)
        {
            var system = _systems[(int)kind];
            float dim = kind == FxKind.Sparks || kind == FxKind.Motes ? 1f / Boost : 1f;
            var p = new ParticleSystem.EmitParams();

            if (Lang.Sweet && kind == FxKind.Dust) colour = new Color(1f, 0.90f, 0.95f, colour.a);     // icing sugar
            for (int i = 0; i < count; i++)
            {
                if (Lang.Sweet && kind == FxKind.Sparks) colour = Color.HSVToRGB(Random.value, 0.6f, 1f) * 1.8f;
                if (Lang.Sweet && kind == FxKind.Chips) colour = Color.HSVToRGB(Random.value, 0.55f, 1f);     // sprinkles
                var way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.6f + up;
                float k = Random.Range(0.75f, 1.1f) * dim;

                p.position = at + Random.insideUnitSphere * spread;
                p.velocity = way * (speed * Random.Range(0.45f, 1.1f));
                p.startSize = size * Random.Range(0.55f, 1.25f);
                p.startLifetime = life * Random.Range(0.6f, 1.2f);
                p.startColor = new Color(colour.r * k, colour.g * k, colour.b * k, colour.a);
                p.rotation = kind == FxKind.Sparks || kind == FxKind.Ring ? 0f : Random.Range(0f, 360f);
                if (kind == FxKind.Chips) p.rotation3D = Random.insideUnitSphere * 360f;
                system.Emit(p, 1);
            }
        }

        public void Ring(Vector3 at, float size, Color colour, float life = 0.6f)
        {
            _systems[(int)FxKind.Ring].Emit(new ParticleSystem.EmitParams
            {
                position = at + Vector3.up * 0.06f,
                velocity = Vector3.zero,
                startSize = size,
                startLifetime = life,
                startColor = new Color(colour.r / Boost, colour.g / Boost, colour.b / Boost, colour.a),
            }, 1);
        }
    }

    /// <summary>Lands with a bounce, then gets out of the way.</summary>
    public class Pop : MonoBehaviour
    {
        Vector3 _scale;
        float _age;

        void Awake()
        {
            _scale = transform.localScale;
            transform.localScale = _scale * 0.01f;
        }

        void Update()
        {
            _age += Time.unscaledDeltaTime * 3.2f;
            float t = Mathf.Min(1f, _age) - 1f;
            float k = 1f + 2.7f * t * t * t + 1.7f * t * t;
            transform.localScale = new Vector3(_scale.x * k, _scale.y * k * k, _scale.z * k);
            if (_age >= 1f) Destroy(this);
        }
    }
}
