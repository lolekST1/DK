using UnityEngine;

namespace DK
{
    /// <summary>
    /// Strategy camera: WASD/arrows or screen-edge to pan, wheel to zoom, Q/E to swing the rig
    /// around to any angle, pivot clamped to the grid so you cannot lose the dungeon
    /// off-screen. Leans over as it pulls back, so close up you look at the creatures and far
    /// out you look at the map.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public float NearPitch = 43f;
        public float FarPitch = 62f;
        /// <summary>Degrees per second while Q or E is held.</summary>
        public float RotationDegreesPerSecond = 100f;

        /// <summary>How quickly the rig catches up with what the input has asked for.</summary>
        public float Snap = 12f;
        public float PanSpeed = 15f;
        public float EdgePanMargin = 12f;
        public float MinDistance = 6f;
        public float MaxDistance = 36f;
        public bool EdgePanEnabled = true;

        /// <summary>Behind the title screen: ignores the player and circles slowly.</summary>
        public bool Orbiting;

        /// <summary>Set while the camera is in somebody's head, and whoever set it is moving it.</summary>
        public bool Lent;

        /// <summary>Set while a menu is up.</summary>
        public bool Locked;

        Bounds _panBounds;
        float _distance = 12f, _targetDistance = 12f;
        float _yaw, _targetYaw;
        Vector3 _target;
        float _shake;

        public Camera Camera { get; private set; }

        /// <summary>How far back the camera is sitting right now.</summary>
        public float Distance => _distance;

        public float Yaw => _yaw;

        public void Configure(Camera camera, GridManager grid)
        {
            Camera = camera;
            _panBounds = new Bounds(grid.Center, new Vector3(grid.Width, 0f, grid.Depth) * GridManager.TileSize);
            _target = transform.position = grid.CellToWorld(grid.BaseCell);
            Camera.transform.SetParent(transform, false);
            Apply();
        }

        /// <summary>Glides over to a spot on the map.</summary>
        public void LookAt(Vector3 at) => _target = Clamp(at);

        /// <summary>Rattles the picture. Overlapping knocks do not add up past the largest.</summary>
        public void Shake(float strength) => _shake = Mathf.Max(_shake, strength);

        void Update()
        {
            if (Camera == null) return;

            // Unscaled: the player may still look round a dungeon that has stopped.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (Orbiting)
            {
                _targetYaw += dt * 3.5f;
                _targetDistance = 10.5f;
            }
            else if (!Locked && !Lent)
            {
                if (Input.GetKey(KeyCode.Q)) _targetYaw -= RotationDegreesPerSecond * dt;
                if (Input.GetKey(KeyCode.E)) _targetYaw += RotationDegreesPerSecond * dt;

                float scroll = Mathf.Clamp(Input.mouseScrollDelta.y, -3f, 3f);
                _targetDistance = Mathf.Clamp(_targetDistance * Mathf.Exp(-scroll * 0.11f), MinDistance, MaxDistance);
                Pan(dt);
            }

            float k = 1f - Mathf.Exp(-Snap * dt);
            _yaw = Mathf.Lerp(_yaw, _targetYaw, k);
            _distance = Mathf.Lerp(_distance, _targetDistance, k);
            transform.position = Vector3.Lerp(transform.position, _target, k);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.7f);
            Apply();
        }

        void Pan(float dt)
        {
            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

            if (EdgePanEnabled && Application.isFocused)
            {
                var mouse = Input.mousePosition;
                if (mouse.x >= 0f && mouse.x <= Screen.width && mouse.y >= 0f && mouse.y <= Screen.height)
                {
                    if (mouse.x <= EdgePanMargin) input.x -= 1f;
                    if (mouse.x >= Screen.width - EdgePanMargin) input.x += 1f;
                    if (mouse.y <= EdgePanMargin) input.y -= 1f;
                    if (mouse.y >= Screen.height - EdgePanMargin) input.y += 1f;
                }
            }

            if (input.sqrMagnitude < 0.0001f) return;
            input = Vector2.ClampMagnitude(input, 1f);

            // In the rig's own yaw, so "up" always means "away from the camera", and
            // proportional to zoom, so it feels the same close up and far out.
            float speed = PanSpeed * dt * Mathf.Lerp(0.55f, 1.7f, Mathf.InverseLerp(MinDistance, MaxDistance, _distance));
            _target = Clamp(_target + (transform.forward * input.y + transform.right * input.x) * speed);
        }

        Vector3 Clamp(Vector3 at) => new Vector3(
            Mathf.Clamp(at.x, _panBounds.min.x, _panBounds.max.x), 0f,
            Mathf.Clamp(at.z, _panBounds.min.z, _panBounds.max.z));

        /// <summary>Where to be, at once, when the camera comes back.</summary>
        public void Follow(Vector3 at, float yaw)
        {
            _target = transform.position = Clamp(at);
            _yaw = _targetYaw = yaw;
        }

        void Apply()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            float pitch = Mathf.Lerp(NearPitch, FarPitch, Mathf.InverseLerp(MinDistance, MaxDistance, _distance));
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            float t = Time.unscaledTime * 31f;
            var knock = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * _shake;
            if (Lent) return;
            Camera.transform.localRotation = rotation;
            Camera.transform.localPosition = rotation * (Vector3.back * _distance + knock);
        }
    }
}
