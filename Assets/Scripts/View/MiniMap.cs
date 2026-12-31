using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DK
{
    /// <summary>
    /// The dungeon as far as it has been seen, with everybody in it. Click to go there. The
    /// portal is hinted at before it is found; the hero gate is not.
    /// </summary>
    public class MiniMap : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        const int Scale = 5;

        GameBootstrap _game;
        Texture2D _texture;
        Color32[] _pixels;
        RawImage _image;
        RectTransform _view;
        float _timer;
        int _w, _h;

        static readonly Color32 Unknown = new Color32(10, 7, 8, 255);
        static readonly Color32 Rock = new Color32(66, 50, 43, 255);
        static readonly Color32 Seam = new Color32(214, 158, 46, 255);
        static readonly Color32 Gems = new Color32(80, 214, 255, 255);
        static readonly Color32 Marked = new Color32(214, 104, 40, 255);
        static readonly Color32 Floor = new Color32(134, 116, 100, 255);
        static readonly Color32 Water = new Color32(38, 92, 128, 255);
        static readonly Color32 Lava = new Color32(255, 96, 24, 255);
        static readonly Color32 Granite = new Color32(34, 34, 42, 255);

        public static MiniMap Create(RectTransform rect, GameBootstrap game)
        {
            var map = rect.gameObject.AddComponent<MiniMap>();
            map._game = game;
            map._w = game.Grid.Width * Scale;
            map._h = game.Grid.Depth * Scale;
            map._pixels = new Color32[map._w * map._h];
            map._texture = new Texture2D(map._w, map._h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            map._image = rect.gameObject.AddComponent<RawImage>();
            map._image.texture = map._texture;

            map._view = UiKit.Rect(rect, "View", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 32f));
            map._view.anchorMin = map._view.anchorMax = Vector2.zero;
            foreach (var side in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                var edge = UiKit.Rect(map._view, "Edge", (side + Vector2.one) * 0.5f, Vector2.zero, Vector2.zero);
                edge.anchorMin = side.x == 0f ? new Vector2(0f, (side.y + 1f) * 0.5f) : new Vector2((side.x + 1f) * 0.5f, 0f);
                edge.anchorMax = side.x == 0f ? new Vector2(1f, (side.y + 1f) * 0.5f) : new Vector2((side.x + 1f) * 0.5f, 1f);
                edge.sizeDelta = side.x == 0f ? new Vector2(0f, 2f) : new Vector2(2f, 0f);
                UiKit.Paint(edge, null, new Color(1f, 0.9f, 0.7f, 0.8f));
            }

            return map;
        }

        void OnDestroy() => Destroy(_texture);

        public void OnPointerDown(PointerEventData e) => Go(e);

        public void OnDrag(PointerEventData e) => Go(e);

        void Go(PointerEventData e)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, null, out var at)) return;
            var t = Rect.PointToNormalized(rect.rect, at);
            _game.Rig.LookAt(new Vector3(t.x * _game.Grid.Width, 0f, t.y * _game.Grid.Depth) * GridManager.TileSize);
        }

        void LateUpdate()
        {
            var size = ((RectTransform)transform).rect.size;
            var at = _game.Rig.transform.position / GridManager.TileSize;
            _view.anchoredPosition = new Vector2(at.x / _game.Grid.Width * size.x, at.z / _game.Grid.Depth * size.y);
            _view.localRotation = Quaternion.Euler(0f, 0f, -_game.Rig.Yaw);
            _view.sizeDelta = new Vector2(1.25f, 0.85f) * (_game.Rig.Distance / _game.Grid.Width * size.x);

            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            // Four times the ground on the largest map, so half as often.
            _timer = _pixels.Length > 60000 ? 0.25f : 0.12f;
            Draw();
        }

        void Draw()
        {
            var grid = _game.Grid;
            bool blink = Time.unscaledTime % 0.6f < 0.4f;

            for (int x = 0; x < grid.Width; x++)
            for (int z = 0; z < grid.Depth; z++)
                Block(x * Scale, z * Scale, Scale, Colour(x, z));

            // Somewhere over there. The square is a zone round the portal, not the portal.
            var rooms = _game.Rooms;
            if (rooms.HasPortal && !_game.Fog.IsExplored(rooms.PortalCell))
            {
                var hint = Color32.Lerp(Unknown, new Color32(150, 60, 220, 255), 0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 2.5f));
                int px = rooms.PortalCell.x / 6 * 6, pz = rooms.PortalCell.y / 6 * 6;
                for (int x = px; x < px + 6; x++)
                for (int z = pz; z < pz + 6; z++)
                    if (grid.InBounds(x, z) && !_game.Fog.IsExplored(x, z)) Block(x * Scale, z * Scale, Scale, hint);
            }

            // Where the heart has to go, and where it is by now.
            if (_game.Heart.Destination is Vector2Int refuge)
            {
                if (blink) Block((refuge.x - 1) * Scale, (refuge.y - 1) * Scale, 3 * Scale, new Color32(255, 214, 120, 255));
                if (_game.Heart.IsMoving) Block(_game.Heart.Cell.x * Scale - 2, _game.Heart.Cell.y * Scale - 2, Scale + 4, new Color32(255, 40, 30, 255));
            }

            var castle = _game.Dungeon.Fortress;
            if (castle != null && _game.Fog.IsExplored(castle.Bell.Cell)) Block((castle.Bell.Cell.x - 1) * Scale, (castle.Bell.Cell.y - 1) * Scale, 3 * Scale, new Color32(255, 214, 120, 255));
            // The way in that everybody knows about, until somebody has been through it.
            else if (castle != null && blink) Block((castle.Gate.x - 1) * Scale, (castle.Gate.y - 1) * Scale, 3 * Scale, new Color32(90, 160, 240, 255));

            foreach (var view in ActorView.All)
            {
                if (view.Source == null || view.Source is CaptiveBody || view.Hidden) continue;
                bool hero = view.Source is HeroAI, imp = view.Source is ImpAI, rival = view.Source is ICombatant who && who.Side == Side.Rival;
                if ((hero || rival) && !blink) continue;

                var at = view.transform.position / GridManager.TileSize * Scale;
                int size = hero ? 5 : 3;
                Block((int)at.x - size / 2, (int)at.z - size / 2, size, hero ? new Color32(110, 190, 255, 255) : rival ? new Color32(235, 90, 255, 255)
                    : imp ? new Color32(255, 140, 80, 255) : new Color32(120, 235, 90, 255));
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        Color32 Colour(int x, int z)
        {
            var colour = Ground(x, z);
            // What everybody looks for stays as bright as it was.
            if (Lang.Sweet && colour.Equals(Seam)) return new Color32(255, 176, 0, 255);
            // The same map through pink glasses.
            return Lang.Sweet ? Color32.Lerp(colour, new Color32(255, 205, 232, 255), _game.Fog.IsExplored(x, z) ? 0.45f : 0.30f) : colour;
        }

        Color32 Ground(int x, int z)
        {
            if (_game.Fog.LooksMarked(x, z)) return Marked;
            if (!_game.Fog.IsExplored(x, z)) return Unknown;
            if (!_game.Grid.IsWalkable(x, z)) 
            {
                var state = _game.Grid.GetTileState(x, z);
                return state == TileState.GoldSeam ? Seam : state == TileState.GemSeam ? Gems : state == TileState.Water ? Water
                     : state == TileState.Lava ? Lava : state == TileState.Granite ? Granite : Rock;
            }

            var piece = _game.Defences.At(new Vector2Int(x, z));
            if (piece != null) return piece.IsDoor ? new Color32(236, 226, 206, 255) : new Color32(255, 84, 60, 255);

            // One colour for all of it: whose it is matters more than what it is.
            var theirs = _game.Dungeon.Rival;
            if (theirs != null && theirs.Rooms.GetRoom(x, z) != RoomType.None)
                return theirs.Rooms.GetRoom(x, z) == RoomType.DungeonHeart ? new Color32(214, 60, 255, 255) : new Color32(120, 52, 150, 255);

            switch (_game.Rooms.GetRoom(x, z))
            {
                case RoomType.DungeonHeart: return new Color32(214, 38, 30, 255);
                case RoomType.Treasury: return new Color32(240, 200, 90, 255);
                case RoomType.Lair: return new Color32(74, 132, 78, 255);
                case RoomType.TrainingRoom: return new Color32(186, 100, 58, 255);
                case RoomType.Hatchery: return new Color32(150, 170, 70, 255);
                case RoomType.Library: return new Color32(78, 96, 190, 255);
                case RoomType.Workshop: return new Color32(128, 134, 148, 255);
                case RoomType.GuardPost: return new Color32(160, 52, 52, 255);
                case RoomType.Portal: return new Color32(168, 78, 240, 255);
                case RoomType.HeroGate: return new Color32(90, 160, 240, 255);
                case RoomType.Bridge: return new Color32(150, 104, 62, 255);
                case RoomType.Prison: return new Color32(104, 88, 128, 255);
                default: return Floor;
            }
        }

        void Block(int x0, int y0, int size, Color32 colour)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(_h, y0 + size); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(_w, x0 + size); x++)
                _pixels[y * _w + x] = colour;
        }
    }
}
