using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Doors and traps as they look on the floor. A door drops out of the way for whoever lives
    /// here and stays shut in a hero's face; a trap shows whether it is loaded.
    /// </summary>
    public class DefenceView : MonoBehaviour
    {
        class Piece
        {
            public Defence Rule;
            public Transform Root, Moving;
            public int Health, Sprung;
            public float Open, Jolt;
        }

        readonly List<Piece> _pieces = new List<Piece>();
        Material _material;
        Fx _fx;
        DungeonLight _light;
        Soundscape _sound;
        Defences _defences;

        public void Configure(Defences defences, DungeonLight light, Fx fx, Soundscape sound)
        {
            _defences = defences;
            _light = light;
            _fx = fx;
            _sound = sound;
            _material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));

            defences.Placed += OnPlaced;
            defences.Triggered += OnTriggered;
            defences.Removed += OnRemoved;
            foreach (var piece in defences.Pieces) Build(piece);
        }

        void OnDestroy()
        {
            _defences.Placed -= OnPlaced;
            _defences.Triggered -= OnTriggered;
            _defences.Removed -= OnRemoved;
            Destroy(_material);
        }

        Transform Put(Mesh mesh, Transform parent)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = _material;
            return go.transform;
        }

        void OnPlaced(Defence rule)
        {
            Build(rule).gameObject.AddComponent<Pop>();
            _fx.Burst(FxKind.Dust, rule.Position + Vector3.up * 0.1f, 8, new Color(0.42f, 0.36f, 0.30f, 0.5f), 1f, 0.34f, 0.9f, 0.05f, 0.4f);
            _sound.Play(Sfx.Build, rule.Position, 0.9f);
        }

        Transform Build(Defence rule)
        {
            var root = new GameObject(rule.Kind.ToString()).transform;
            root.SetParent(transform, false);
            root.position = rule.Position;
            if (rule.AlongX) root.rotation = Quaternion.Euler(0f, 90f, 0f);

            Put(rule.IsDoor ? Models.DoorFrame : Models.TrapPlate(rule.Kind), root);
            var moving = rule.IsDoor ? Put(Models.Leaf(rule.Kind), root)
                       : rule.Kind == DefenceKind.SpikeTrap ? Put(Models.Spikes, root) : null;
            _pieces.Add(new Piece { Rule = rule, Root = root, Moving = moving, Health = rule.Health, Sprung = rule.Sprung });
            return root;
        }

        void OnTriggered(Defence trap)
        {
            var at = trap.Position;
            if (trap.Kind == DefenceKind.SpikeTrap)
            {
                _fx.Burst(FxKind.Sparks, at + Vector3.up * 0.15f, 10, new Color(2.2f, 2f, 1.6f), 2.2f, 0.035f, 0.35f);
                _sound.Play(Sfx.Trap, at);
                return;
            }

            if (Lang.Sweet)
            {
                // Pop.
                _fx.Burst(FxKind.Chips, at + Vector3.up * 0.2f, 45, Color.white, 3f, 0.11f, 1.2f, 1.2f, 0.3f);
                _fx.Burst(FxKind.Dust, at + Vector3.up * 0.3f, 8, Color.white, 0.8f, 0.4f, 1f, 0.8f, 0.3f);
                _sound.Play(Sfx.Build, at);
                return;
            }

            _light.Flash(at + Vector3.up * 0.5f, new Color(8f, 3f, 0.7f), 4.5f, 0.7f);
            _fx.Ring(at, 3f, new Color(3.5f, 1.3f, 0.3f, 1f), 0.5f);
            _fx.Burst(FxKind.Motes, at + Vector3.up * 0.1f, 36, new Color(3f, 1f, 0.18f, 1f), 2.2f, 0.18f, 0.8f, 1.3f, 0.35f);
            _fx.Burst(FxKind.Dust, at + Vector3.up * 0.3f, 8, new Color(0.1f, 0.08f, 0.08f, 0.6f), 0.8f, 0.5f, 1.5f, 0.8f, 0.3f);
            _sound.Play(Sfx.Fire, at);
        }

        void OnRemoved(Defence rule, bool byHero)
        {
            int i = _pieces.FindIndex(p => p.Rule == rule);
            if (i < 0) return;

            Destroy(_pieces[i].Root.gameObject);
            _pieces.RemoveAt(i);
            var at = rule.Position + Vector3.up * 0.4f;
            var stuff = rule.Kind == DefenceKind.WoodDoor ? new Color(0.40f, 0.22f, 0.10f, 1f) : new Color(0.34f, 0.35f, 0.40f, 1f);
            _fx.Burst(FxKind.Chips, at, byHero ? 22 : 8, stuff, 2.6f, 0.11f, 1.1f, 0.5f, 0.35f);
            _fx.Burst(FxKind.Dust, at, 8, new Color(0.30f, 0.25f, 0.21f, 0.5f), 0.9f, 0.45f, 1.3f, 0.15f, 0.35f);
            _sound.Play(Sfx.Rubble, at, 0.9f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var piece in _pieces)
            {
                if (piece.Moving == null) continue;

                if (!piece.Rule.IsDoor)
                {
                    if (piece.Sprung != piece.Rule.Sprung)
                    {
                        piece.Sprung = piece.Rule.Sprung;
                        piece.Open = 1f;
                    }

                    // Up in an instant and down slowly. An empty one does not even show its tips.
                    piece.Open = Mathf.MoveTowards(piece.Open, 0f, dt * 1.1f);
                    float rest = piece.Rule.Charges > 0 ? -0.34f : -0.45f;
                    piece.Moving.localPosition = Vector3.up * Mathf.Lerp(rest, 0f, Mathf.Min(1f, piece.Open * 2f));
                    continue;
                }

                if (piece.Health != piece.Rule.Health)
                {
                    piece.Health = piece.Rule.Health;
                    piece.Jolt = 1f;
                }

                piece.Open = Mathf.MoveTowards(piece.Open, FriendNear(piece.Rule.Position) ? 1f : 0f, dt * 5f);
                piece.Jolt = Mathf.MoveTowards(piece.Jolt, 0f, dt * 5f);
                float hurt = 1f - piece.Rule.Health / (float)piece.Rule.MaxHealth;
                piece.Moving.localPosition = new Vector3(0f, -0.95f * piece.Open, Mathf.Sin(piece.Jolt * 18f) * 0.03f * piece.Jolt);
                piece.Moving.localRotation = Quaternion.Euler(hurt * 5f, 0f, hurt * 4f);
            }
        }

        static bool FriendNear(Vector3 at)
        {
            foreach (var view in ActorView.All)
                if (!(view.Source is HeroAI) && (view.transform.position - at).sqrMagnitude < 0.75f) return true;

            return false;
        }
    }
}
