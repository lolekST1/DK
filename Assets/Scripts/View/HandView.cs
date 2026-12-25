using UnityEngine;

namespace DK
{
    /// <summary>The Hand of Evil as the player sees it: hovers, points, grips and slaps.</summary>
    // Before the bodies it is holding, which follow it in the same frame.
    [DefaultExecutionOrder(-10)]
    public class HandView : MonoBehaviour
    {
        PlayerTools _tools;
        CameraRig _rig;
        Material _material;
        Transform _palm;
        readonly Transform[] _fingers = new Transform[5];

        float _slap = 1f, _grip, _point, _bob;
        Vector3 _at;

        public void Configure(PlayerTools tools, EvilHand hand, CameraRig rig)
        {
            _tools = tools;
            _rig = rig;
            _material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));
            // It carries its own light: the hand has to be found again after looking away.
            _material.SetFloat("_Lit", 0.55f);

            _palm = Put(Models.HandPalm, transform, Vector3.zero, Quaternion.identity, 1f);
            for (int i = 0; i < 4; i++)
                _fingers[i] = Put(Models.HandFinger, _palm, new Vector3(-0.115f + i * 0.077f, 0.012f, 0.145f),
                                  Quaternion.identity, i == 0 || i == 3 ? 0.86f : 1f);
            _fingers[4] = Put(Models.HandFinger, _palm, new Vector3(-0.14f, -0.01f, -0.03f), Quaternion.identity, 0.88f);

            hand.Slapped += _ => _slap = 0f;
            hand.Grabbed += held =>
            {
                _grip = 1.35f;
                var view = ActorView.Of(held);
                if (view != null) view.HeldAt = view.Top;
            };
            hand.Dropped += (_, __) => _grip = -0.25f;
        }

        void OnDestroy()
        {
            Destroy(_material);
            Cursor.visible = true;
        }

        Transform Put(Mesh mesh, Transform parent, Vector3 at, Quaternion turn, float scale)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = _material;
            return go.transform;
        }

        void LateUpdate()
        {
            bool shown = _tools.HasHover && !GameHud.MenuOpen;
            if (_palm.gameObject.activeSelf != shown) _palm.gameObject.SetActive(shown);
            Cursor.visible = !shown;
            if (!shown) return;

            float dt = Time.unscaledDeltaTime;
            _bob += dt;
            _slap = Mathf.Min(1f, _slap + dt * 3.6f);

            bool holding = !_tools.Hand.IsEmpty;
            bool over = _tools.HoverTarget != null;
            _grip = Mathf.Lerp(_grip, holding ? 0.95f : over ? 0.12f : 0.34f, 1f - Mathf.Exp(-12f * dt));
            _point = Mathf.Lerp(_point, holding || over ? 0f : 1f, 1f - Mathf.Exp(-12f * dt));

            // The fingertip marks the spot, so the hand sits behind and above it.
            float scale = Mathf.Clamp(_rig.Distance / 7.5f, 1f, 4f);
            var turn = Quaternion.Euler(0f, _rig.Yaw - 28f, 0f);
            float strike = Mathf.Sin(Mathf.Clamp01(_slap) * Mathf.PI);
            var lift = Vector3.up * ((holding ? 0.95f : 0.34f) * scale - strike * 0.45f + Mathf.Sin(_bob * 1.7f) * 0.03f);
            var goal = _tools.HoverPoint + lift - turn * Vector3.forward * (0.50f * scale);

            _at = Vector3.Lerp(_at, goal, 1f - Mathf.Exp(-34f * dt));
            _palm.position = _at;
            _palm.rotation = turn * Quaternion.Euler(-20f - strike * 36f + _grip * 8f, strike * 46f, 10f + strike * 50f);
            _palm.localScale = Vector3.one * scale;

            for (int i = 0; i < 4; i++)
            {
                // While pointing, only the index finger stays out.
                float curl = _grip * 62f + (i == 1 ? -16f : 20f) * _point + Mathf.Sin(_bob * 2.3f + i * 0.8f) * 4f;
                _fingers[i].localRotation = Quaternion.Euler(curl * (1f - strike), (i - 1.5f) * 7f, 0f);
            }

            _fingers[4].localRotation = Quaternion.Euler(22f + _grip * 34f, -62f + _grip * 40f, 0f);

            for (int i = 0; i < _tools.Hand.Held.Count; i++)
            {
                var view = ActorView.Of(_tools.Hand.Held[i]);
                if (view == null) continue;

                var spread = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * (_tools.Hand.Held.Count > 1 ? 0.20f : 0f);
                view.HeldAt = _palm.TransformPoint(new Vector3(0f, -0.24f, 0.16f)) + spread;
                view.transform.rotation = turn * Quaternion.Euler(0f, 180f + i * 40f, 0f);
            }
        }
    }
}
