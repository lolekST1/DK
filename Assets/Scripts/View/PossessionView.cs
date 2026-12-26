using UnityEngine;

namespace DK
{
    /// <summary>
    /// Behind the eyes of a creature: the camera at the height of its head, the mouse turning it,
    /// the keys walking it and the left button swinging whatever it swings.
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
        float _yaw, _pitch, _bob, _kick, _normalFov, _normalNear;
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
                return;
            }

            _body = ActorView.Of(_inside.Body);
            if (_body != null) _body.Hidden = true;
            _yaw = _inside.Body.transform.eulerAngles.y;
            _pitch = 6f;
            _swings = _inside.Body.Swings;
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
            if (_inside.Body.Swings != _swings) _kick = 1f;
            _swings = _inside.Body.Swings;
            _kick = Mathf.MoveTowards(_kick, 0f, dt * 4f);
        }

        void LateUpdate()
        {
            if (!_inside.IsActive || _inside.Body == null) return;

            var at = _inside.Body.transform.position;
            float eye = _body != null ? Mathf.Clamp(_body.EyeHeight, 0.34f, 0.85f) : 0.6f;
            _game.Rig.Follow(at, _yaw);
            _game.Rig.Camera.transform.SetPositionAndRotation(
                at + Vector3.up * (eye + Mathf.Sin(_bob * 2f) * 0.012f),
                Quaternion.Euler(_pitch + Mathf.Sin(_kick * Mathf.PI) * 7f, _yaw, Mathf.Sin(_bob) * 0.5f));
        }
    }
}
