using UnityEngine;

namespace DK
{
    /// <summary>
    /// Something in the air between somebody who hits from afar and whoever they hit. The blow
    /// has already landed as far as the rules go; this is only so that it can be seen coming.
    /// </summary>
    public class Missile : MonoBehaviour
    {
        const float Speed = 13f;

        Vector3 _from, _to;
        float _age, _life;
        Fx _fx;
        Color _colour;
        bool _solid;

        public static void Throw(ModelKind who, Vector3 from, Vector3 to, Transform parent, Fx fx)
        {
            var missile = new GameObject("Missile").AddComponent<Missile>();
            missile.transform.SetParent(parent, false);
            missile._from = from;
            missile._to = to;
            missile._fx = fx;
            missile._life = Mathf.Max(0.05f, (to - from).magnitude / Speed);
            missile._solid = who == ModelKind.Archer || who == ModelKind.Huntress;
            missile._colour = who == ModelKind.Drake ? new Color(3f, 0.9f, 0.15f)
                            : who == ModelKind.Wizard ? new Color(0.6f, 1.3f, 3.2f)
                            : who == ModelKind.Scribe ? new Color(1.7f, 0.5f, 2.8f) : new Color(1.8f, 1.6f, 1.1f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Min(1f, _age / _life);
            var at = Vector3.Lerp(_from, _to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * (_solid ? 0.18f : 0.05f));

            if (_solid) _fx.Burst(FxKind.Sparks, at, 1, _colour, 0.2f, 0.035f, 0.10f, 0f, 0.01f);
            else _fx.Burst(FxKind.Motes, at, 2, _colour, 0.25f, 0.13f, 0.28f, 0f, 0.03f);

            if (t < 1f) return;
            if (!_solid) _fx.Burst(FxKind.Motes, _to, 12, _colour, 1.2f, 0.10f, 0.4f, 0.3f, 0.08f);
            Destroy(gameObject);
        }
    }
}
