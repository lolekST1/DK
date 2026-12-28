using UnityEngine;

namespace DK
{
    /// <summary>
    /// Behind the eyes of a creature: the camera at the height of its head, the mouse turning it,
    /// the keys walking it and the left button swinging whatever it swings. The body itself is not
    /// drawn, so its hands are held up in front of the camera instead.
    /// </summary>
    // After everybody has moved and before the menu could mistake the way out for a pause.
    [DefaultExecutionOrder(20)]
    public class PossessionView : MonoBehaviour
    {
        const float Fov = 66f, Near = 0.04f;

        GameBootstrap _game;
        GameHud _hud;
        Possession _inside;
        ActorView _body;
        Transform _right, _left;
        bool _bites;
        float _yaw, _pitch, _bob, _swing = 1f, _normalFov, _normalNear;
        int _swings;
        bool _wasLocked;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            _hud = hud;
            _inside = game.Dungeon.Possession;
            _inside.Changed += OnChanged;
            _normalFov = game.Rig.Camera.fieldOfView;
            _normalNear = game.Rig.Camera.nearClipPlane;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Otherwise Unity goes on saying Locked after the browser has let go, and Escape does nothing.
            WebGLInput.stickyCursorLock = false;
#endif
        }

        void OnDestroy() => Cursor.lockState = CursorLockMode.None;

        void OnChanged(bool entered)
        {
            var camera = _game.Rig.Camera;
            camera.fieldOfView = entered ? Fov : _normalFov;
            camera.nearClipPlane = entered ? Near : _normalNear;
            _game.Rig.Lent = entered;
            _hud.Inside = entered;
            Cursor.lockState = entered ? CursorLockMode.Locked : CursorLockMode.None;
            _wasLocked = false;

            if (!entered)
            {
                if (_body != null) _body.Hidden = false;
                _body = null;
                if (_right != null) Destroy(_right.gameObject);
                if (_left != null) Destroy(_left.gameObject);
                return;
            }

            _body = ActorView.Of(_inside.Body);
            if (_body != null)
            {
                _body.Hidden = true;
                TakeHands();
            }

            _yaw = ((Component)_inside.Body).transform.eulerAngles.y;
            _pitch = 6f;
            _swings = _inside.Body.Swings;
            _swing = 1f;
        }

        /// <summary>
        /// Drawn this much smaller and nearer, which looks the same and keeps them out of the wall:
        /// a body can stand closer to rock than its own arm is long.
        /// </summary>
        const float Shrink = 0.4f;

        void TakeHands()
        {
            var figure = Models.Get(_body.Kind);
            // Neither has a hand to raise. One has horns, the other a bite.
            _bites = _body.Kind == ModelKind.Beetle || _body.Kind == ModelKind.Fly;
            _right = Hold(_bites ? figure.Head.Mesh : figure.ArmR.Mesh);
            _left = _bites ? null : Hold(figure.ArmL.Mesh);
        }

        Transform Hold(Mesh mesh)
        {
            if (mesh == null) return null;

            var hand = new GameObject("Hand", typeof(MeshFilter), typeof(MeshRenderer));
            hand.transform.SetParent(_game.Rig.Camera.transform, false);
            hand.transform.localScale = Vector3.one * (Shrink * 0.55f / Mathf.Max(0.1f, mesh.bounds.size.magnitude));
            hand.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = hand.GetComponent<MeshRenderer>();
            // The body's own, so that they flash when it is hit and redden when it is angry.
            renderer.sharedMaterial = _body.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return hand.transform;
        }

        void PoseHands()
        {
            // Up quickly, down hard, and back without any hurry. 1 is the bottom of the blow.
            float blow = _swing < 0.2f ? -_swing / 0.2f
                       : _swing < 0.42f ? Mathf.Lerp(-1f, 1f, (_swing - 0.2f) / 0.22f)
                       : 1f - Mathf.SmoothStep(0f, 1f, (_swing - 0.42f) / 0.58f);
            float up = Mathf.Max(0f, -blow), down = Mathf.Max(0f, blow);
            var sway = new Vector3(Mathf.Sin(_bob) * 0.008f, Mathf.Abs(Mathf.Cos(_bob)) * 0.010f, 0f);

            if (_right != null && _bites)
            {
                _right.localPosition = (new Vector3(0f, -0.27f - up * 0.04f + down * 0.05f, 0.34f - up * 0.08f + down * 0.05f) + sway) * Shrink;
                _right.localRotation = Quaternion.Euler(up * 22f - down * 12f, 0f, 0f);
            }
            else if (_right != null)
            {
                _right.localPosition = (new Vector3(0.24f + down * 0.02f, -0.12f + up * 0.06f - down * 0.09f, 0.24f + down * 0.04f) + sway) * Shrink;
                _right.localRotation = Quaternion.Euler(-55f - up * 60f + down * 12f, -8f - down * 30f, 0f);
            }

            if (_left == null) return;
            _left.localPosition = (new Vector3(-0.26f, -0.16f, 0.24f) - sway) * Shrink;
            _left.localRotation = Quaternion.Euler(-50f + down * 14f, 8f, 0f);
        }

        void Update()
        {
            if (!_inside.IsActive) return;

            // A browser takes Escape for itself and only lets go of the mouse. That is the way out too.
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (GameHud.MenuOpen || _game.Director.Finished || _wasLocked && !locked || Input.GetMouseButtonDown(1))
            {
                _inside.Leave();
                return;
            }

            _wasLocked |= locked;

            float dt = Time.deltaTime;
            float turn = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
            _yaw += Input.GetAxisRaw("Mouse X") * 2.6f + turn * 130f * Time.unscaledDeltaTime;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * 2.2f, -15f, 55f);   // there is no ceiling to look at

            var move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            _inside.Body.Steer(move, _yaw, dt);
            if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)) _inside.Body.StrikeAhead(Possession.Force);

            _bob += Mathf.Min(1f, move.magnitude) * dt * 9f;
            if (_inside.Body.Swings != _swings) _swing = 0f;
            _swings = _inside.Body.Swings;
            _swing = Mathf.MoveTowards(_swing, 1f, dt / 0.42f);
        }

        void LateUpdate()
        {
            if (!_inside.IsActive || _inside.Body as Component == null) return;

            var at = ((Component)_inside.Body).transform.position;
            float eye = _body != null ? Mathf.Clamp(_body.EyeHeight, 0.34f, 0.85f) : 0.6f;
            _game.Rig.Follow(at, _yaw);
            _game.Rig.Camera.transform.SetPositionAndRotation(
                at + Vector3.up * (eye + Mathf.Sin(_bob * 2f) * 0.012f),
                Quaternion.Euler(_pitch + Mathf.Sin(_swing * Mathf.PI) * 3f, _yaw, Mathf.Sin(_bob) * 0.5f));
            PoseHands();
        }
    }
}
