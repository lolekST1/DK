using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>What <see cref="Ornaments"/> has standing on the floor, and the light some of it gives.</summary>
    public class OrnamentView : MonoBehaviour
    {
        GridManager _grid;
        Ornaments _ornaments;
        DungeonLight _light;
        Material _material;
        readonly Dictionary<OrnamentPiece, GameObject> _standing = new Dictionary<OrnamentPiece, GameObject>();

        public void Configure(GridManager grid, Ornaments ornaments, DungeonLight light, Soundscape sound)
        {
            _grid = grid;
            _ornaments = ornaments;
            _light = light;
            _material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));
            Refresh();
            ornaments.Changed += () =>
            {
                int before = _standing.Count;
                Refresh();
                if (_standing.Count > before) sound.Play(Sfx.Build, 0.7f);
            };
        }

        void OnDestroy() => Destroy(_material);

        void Refresh()
        {
            foreach (var piece in new List<OrnamentPiece>(_standing.Keys))
            {
                if (_ornaments.At(piece.Cell) == piece) continue;

                Destroy(_standing[piece]);
                _standing.Remove(piece);
                if (GlowOf(piece.Kind) != null) _light.RemoveLamp(_grid.CellToWorld(piece.Cell));
            }

            foreach (var piece in _ornaments.Pieces)
            {
                if (_standing.ContainsKey(piece)) continue;

                var go = new GameObject(piece.Kind.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = _grid.CellToWorld(piece.Cell);
                // Facing the camera as it stands at the start, like the rest of the furniture.
                go.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
                go.GetComponent<MeshFilter>().sharedMesh = Models.Of(piece.Kind);
                go.GetComponent<MeshRenderer>().sharedMaterial = _material;
                go.AddComponent<Pop>();
                _standing[piece] = go;
                if (GlowOf(piece.Kind) is Color glow) _light.AddLamp(_grid.CellToWorld(piece.Cell), glow, 4f);
            }
        }

        // ponytail: on the map without torches a lantern lights the view and not the rules.
        static Color? GlowOf(Ornament kind) => kind == Ornament.Lantern ? new Color(2.4f, 1.5f, 0.6f)
            : kind == Ornament.Fountain ? new Color(0.25f, 0.6f, 0.9f) : (Color?)null;
    }
}
