using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What the mouse currently does to the tile under it.</summary>
    public enum PlayerTool
    {
        Dig,
        BuildTreasury,
        BuildLair,
        BuildHatchery,
        BuildTrainingRoom,
        BuildLibrary,
        BuildWorkshop,
        BuildGuardPost,
        Sell,
        WoodDoor,
        IronDoor,
        SpikeTrap,
        FireTrap,
        Lightning,
        Heal,
        Rally,
        SummonImp,

        /// <summary>After the spells only by number; the tool bar has it with the rooms.</summary>
        BuildBridge,
        BuildPrison,
        Possess,

        /// <summary>On no tool bar: it is taken off the shelf, see <see cref="OutingPages"/>.</summary>
        PlaceOrnament,
    }

    /// <summary>
    /// The player's pointer. Works out which tile and which creature the mouse is over and
    /// applies the selected tool to them. Dragging paints, like the original game, and
    /// right-drag always undoes whatever the left button does. With the pick in hand the same
    /// pointer lifts, drops and slaps.
    /// </summary>
    public class PlayerTools : MonoBehaviour
    {
        /// <summary>How near the cursor has to pass to a creature to mean it, in tiles.</summary>
        const float Reach = 0.36f;

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _resources;
        Spellbook _spells;
        Defences _defences;
        Research _research;
        Exploration _fog;
        DungeonLight _light;
        Camera _camera;

        Vector2Int _cell;
        bool _dragPrimary, _dragSecondary;

        public PlayerTool CurrentTool { get; private set; } = PlayerTool.Dig;

        public EvilHand Hand { get; private set; }

        public bool HasHover { get; private set; }

        /// <summary>Where in the world the cursor is resting.</summary>
        public Vector3 HoverPoint { get; private set; }

        /// <summary>The creature or imp under the cursor, when the hand could take it.</summary>
        public IGrabbable HoverTarget { get; private set; }

        /// <summary>Whoever is under the cursor, theirs or ours, whether or not they can be lifted.</summary>
        public ActorView HoverActor { get; private set; }

        /// <summary>Why the hovered tile refuses the current tool, or null when it accepts it.</summary>
        public string HoverRefusal { get; private set; }

        /// <summary>One key per tool, in the order of <see cref="PlayerTool"/>.</summary>
        public static readonly KeyCode[] Keys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7,
            KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.T, KeyCode.Y, KeyCode.G, KeyCode.H, KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V,
            KeyCode.B, KeyCode.N, KeyCode.F, KeyCode.O,
        };

        public MapPlan Plan { private get; set; }

        public Prison Prison { private get; set; }

        public Possession Possession { private get; set; }

        public Ornaments Ornaments { private get; set; }

        /// <summary>What <see cref="PlayerTool.PlaceOrnament"/> puts down.</summary>
        public Ornament CurrentOrnament { get; private set; }

        public event Action<PlayerTool> ToolChanged;

        /// <summary>Raised when something has been turned back into gold.</summary>
        public event Action Sold;

        /// <summary>
        /// Set by the HUD: true while the pointer sits over a panel or a menu. Without it a
        /// click on "Treasury" would also paint the tile the button happens to cover.
        /// </summary>
        public Func<bool> PointerOverUi;

        static readonly Color DigColour = new Color(1.1f, 0.62f, 0.22f);
        static readonly Color FloorColour = new Color(0.16f, 0.14f, 0.12f);
        static readonly Color BuildColour = new Color(0.25f, 1.0f, 0.35f);
        static readonly Color BlockedColour = new Color(1.1f, 0.13f, 0.08f);
        static readonly Color SellColour = new Color(1.2f, 0.80f, 0.15f);
        static readonly Color LightningColour = new Color(0.45f, 0.85f, 1.7f);
        static readonly Color SummonColour = new Color(1.4f, 0.45f, 0.15f);

        // Picking is two maths-plane raycasts — no colliders anywhere in the scene.
        // Blocks stand a unit tall, so from an angled camera the top plane is what the
        // cursor is really over; the floor plane catches everything already dug out.
        static readonly Plane FloorPlane = new Plane(Vector3.up, Vector3.zero);
        static readonly Plane BlockTopPlane = new Plane(Vector3.up, new Vector3(0f, GridManager.BlockHeight, 0f));

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager resources, EvilHand hand,
                              Spellbook spells, Defences defences, Research research, Exploration fog, DungeonLight light, Camera camera)
        {
            _grid = grid;
            _rooms = rooms;
            _resources = resources;
            _spells = spells;
            _defences = defences;
            _research = research;
            _fog = fog;
            _light = light;
            _camera = camera;
            Hand = hand;
        }

        void Update()
        {
            HasHover = false;
            HoverRefusal = null;
            HoverTarget = null;
            HoverActor = null;

            // From inside there is nothing to point at.
            if (Possession.IsActive)
            {
                _dragPrimary = _dragSecondary = false;
                _light.SetHover(default, 0f, false, Color.clear);
                return;
            }

            // Ahead of the pointer check: the keys work with the cursor resting on the tool bar.
            if (!GameHud.MenuOpen)
                for (int i = 0; i < Keys.Length; i++)
                    if (Input.GetKeyDown(Keys[i]) && !IsBanned((PlayerTool)i, Plan) && !IsLocked((PlayerTool)i, out _) && ((PlayerTool)i != PlayerTool.PlaceOrnament || HasOrnament())) SelectTool((PlayerTool)i);

            if (PointerOverUi != null && PointerOverUi())
            {
                _dragPrimary = _dragSecondary = false;
                _light.SetHover(default, 0f, false, Color.clear);
                return;
            }

            // Asked every frame and not only over the map, or letting go outside it would be missed
            // and the tool would go on painting by itself.
            if (!Input.GetMouseButton(0)) _dragPrimary = false;
            if (!Input.GetMouseButton(1)) _dragSecondary = false;

            FindHover();
            ShowHover();
            if (HasHover) HandleButtons();
        }

        // ---------------------------------------------------------------- tools

        public void SelectTool(PlayerTool tool)
        {
            if (CurrentTool == tool) return;

            CurrentTool = tool;
            ToolChanged?.Invoke(tool);
        }

        /// <summary>For the key, which names no ornament: whichever there is, if the last one chosen is gone.</summary>
        bool HasOrnament()
        {
            if (Ornaments.InStock(CurrentOrnament) > 0) return true;

            foreach (var ornament in OutingCatalog.Ornaments)
                if (Ornaments.InStock(ornament) > 0)
                {
                    CurrentOrnament = ornament;
                    return true;
                }

            return false;
        }

        public void SelectOrnament(Ornament ornament)
        {
            CurrentOrnament = ornament;
            SelectTool(PlayerTool.PlaceOrnament);
        }

        /// <summary>The room a build tool places, or None for tools that build nothing.</summary>
        public static RoomType RoomOf(PlayerTool tool)
        {
            switch (tool)
            {
                case PlayerTool.BuildTreasury: return RoomType.Treasury;
                case PlayerTool.BuildLair: return RoomType.Lair;
                case PlayerTool.BuildTrainingRoom: return RoomType.TrainingRoom;
                case PlayerTool.BuildHatchery: return RoomType.Hatchery;
                case PlayerTool.BuildLibrary: return RoomType.Library;
                case PlayerTool.BuildWorkshop: return RoomType.Workshop;
                case PlayerTool.BuildGuardPost: return RoomType.GuardPost;
                case PlayerTool.BuildBridge: return RoomType.Bridge;
                case PlayerTool.BuildPrison: return RoomType.Prison;
                default: return RoomType.None;
            }
        }

        /// <summary>What <see cref="MapPlan.Banned"/> leaves out, doors and traps going with the workshop.</summary>
        public static bool IsBanned(PlayerTool tool, MapPlan plan) => plan.Banned.Contains(RoomOf(tool)) || tool == PlayerTool.PlaceOrnament && !plan.Outings ||
            IsDefence(tool, out _) && plan.Banned.Contains(RoomType.Workshop);

        public static bool IsSpell(PlayerTool tool, out Spell spell)
        {
            spell = tool == PlayerTool.Lightning ? Spell.Lightning
                  : tool == PlayerTool.Heal ? Spell.Heal
                  : tool == PlayerTool.Rally ? Spell.Rally : Spell.SummonImp;
            return tool >= PlayerTool.Lightning && tool <= PlayerTool.SummonImp;
        }

        public static bool IsDefence(PlayerTool tool, out DefenceKind kind)
        {
            kind = tool == PlayerTool.WoodDoor ? DefenceKind.WoodDoor
                 : tool == PlayerTool.IronDoor ? DefenceKind.IronDoor
                 : tool == PlayerTool.SpikeTrap ? DefenceKind.SpikeTrap
                 : tool == PlayerTool.FireTrap ? DefenceKind.FireTrap : DefenceKind.None;
            return kind != DefenceKind.None;
        }

        /// <summary>True while the library still has to work this tool out, with what to read for it.</summary>
        public bool IsLocked(PlayerTool tool, out Topic topic)
        {
            bool needs = IsSpell(tool, out var spell) ? Research.Needs(spell, out topic)
                       : IsDefence(tool, out var kind) ? Research.Needs(kind, out topic)
                       : Research.Needs(RoomOf(tool), out topic);
            return needs && !_research.Knows(topic);
        }

        // ---------------------------------------------------------------- hover

        void FindHover()
        {
            var ray = _camera.ScreenPointToRay(Input.mousePosition);

            // A hit on the top plane only counts if that cell looks like it still has a block
            // standing. Unseen caverns look like rock, and must not give themselves away here.
            if (TryPick(ray, BlockTopPlane, out var cell, out var point) && _light.LooksSolid(cell.x, cell.y)
                || TryPick(ray, FloorPlane, out cell, out point))
            {
                _cell = cell;
                // Seen through a dug tile, the face of the rock behind it is hit at floor level: lift
                // the point onto that rock, or the hand ends up inside it.
                if (_light.LooksSolid(cell.x, cell.y)) point.y = GridManager.BlockHeight;
                HoverPoint = point;
                HasHover = true;
            }

            if (!HasHover) return;

            HoverActor = ActorUnder(ray, false);
            if (CurrentTool == PlayerTool.Dig || CurrentTool == PlayerTool.Possess || !Hand.IsEmpty) HoverTarget = ActorUnder(ray, true)?.Source as IGrabbable;
        }

        bool TryPick(Ray ray, Plane plane, out Vector2Int cell, out Vector3 point)
        {
            cell = default;
            point = default;
            if (!plane.Raycast(ray, out float distance)) return false;

            point = ray.GetPoint(distance);
            cell = _grid.WorldToCell(point);
            return _grid.InBounds(cell.x, cell.y);
        }

        ActorView ActorUnder(Ray ray, bool toGrab)
        {
            ActorView best = null;
            float nearest = Reach;

            foreach (var view in ActorView.All)
            {
                if (view.Source == null || view.Hidden || toGrab && !(view.Source is IGrabbable target && target.CanBeGrabbed)) continue;
                if (!_fog.IsExplored(_grid.WorldToCell(view.transform.position))) continue;

                float distance = Vector3.Cross(ray.direction, view.Chest - ray.origin).magnitude;
                if (distance >= nearest) continue;

                nearest = distance;
                best = view;
            }

            return best;
        }

        void ShowHover()
        {
            if (!HasHover)
            {
                _light.SetHover(default, 0f, false, Color.clear);
                return;
            }

            var centre = _grid.CellToWorld(_cell);

            if (!Hand.IsEmpty)
            {
                bool room = Hand.CanDropAt(_cell);
                if (!room) HoverRefusal = T("the hand can only let go over floor joined to the heart", "stwora można upuścić tylko na podłogę połączoną z sercem");
                _light.SetHover(centre, 0.42f, true, room ? BuildColour : BlockedColour);
                return;
            }

            if (CurrentTool == PlayerTool.Possess)
            {
                bool willing = Possession.CanEnter(HoverTarget as IPossessable);
                if (!willing)
                    HoverRefusal = HoverTarget is IPossessable
                        ? T("it takes " + Possession.LeastGold + " gold to begin with", "na początek potrzeba " + Possession.LeastGold + " szt. złota")
                        : T("point at one of your creatures or imps", "wskaż jednego ze swoich stworów albo chochlika");
                _light.SetHover(willing ? ((Component)HoverTarget).transform.position : centre, 0.42f, true, willing ? SummonColour : BlockedColour);
                return;
            }

            if (HoverTarget != null)
            {
                _light.SetHover(((Component)HoverTarget).transform.position, 0.40f, true, BuildColour);
                return;
            }

            if (IsSpell(CurrentTool, out var spell))
            {
                bool ready = _spells.CanCast(spell, _cell, out var why);
                HoverRefusal = why;
                float radius = spell == Spell.Heal ? 2.5f : spell == Spell.Lightning ? 1.5f : spell == Spell.Rally ? 0.8f : 0.45f;
                _light.SetHover(centre, radius, true, !ready ? BlockedColour
                    : spell == Spell.Heal ? BuildColour : spell == Spell.Lightning ? LightningColour : SummonColour);
                return;
            }

            _light.SetHover(centre, 0.48f, false, TileColour());
        }

        /// <summary>Tints the tile for the active tool, and records why it said no.</summary>
        Color TileColour()
        {
            switch (CurrentTool)
            {
                case PlayerTool.Dig:
                    return _light.LooksSolid(_cell.x, _cell.y) ? DigColour : FloorColour;

                case PlayerTool.Sell:
                    if (Prison.CaptiveAt(_cell) != null || _defences.At(_cell) != null || Ornaments.At(_cell) != null || _rooms.CanSell(_cell.x, _cell.y)) return SellColour;
                    HoverRefusal = T("nothing to sell here", "nie ma tu nic na sprzedaż");
                    return BlockedColour;

                default:
                    string why;
                    if (!_fog.IsExplored(_cell)) HoverRefusal = T("cannot see into the dark", "ciemność niczego nie zdradza");
                    else if (IsDefence(CurrentTool, out var kind))
                    {
                        if (_defences.CanPlace(kind, _cell, out why)) return BuildColour;
                        HoverRefusal = why;
                    }
                    else if (CurrentTool == PlayerTool.PlaceOrnament)
                    {
                        if (Ornaments.CanPlace(CurrentOrnament, _cell, out why)) return BuildColour;
                        HoverRefusal = why;
                    }
                    else if (_rooms.CanBuild(_cell.x, _cell.y, RoomOf(CurrentTool), out why)) return BuildColour;
                    else HoverRefusal = why;
                    return BlockedColour;
            }
        }

        // ---------------------------------------------------------------- buttons

        void HandleButtons()
        {
            if (Input.GetMouseButtonDown(0) && !PressPrimary()) _dragPrimary = true;
            if (Input.GetMouseButtonDown(1) && !PressSecondary()) _dragSecondary = true;

            if (_dragPrimary) PaintPrimary();
            if (_dragSecondary) PaintSecondary();
        }

        /// <summary>One-shot uses of the left button. False when it should paint instead.</summary>
        bool PressPrimary()
        {
            if (CurrentTool == PlayerTool.Possess && Hand.IsEmpty)
            {
                if (Possession.Enter(HoverTarget as IPossessable)) SelectTool(PlayerTool.Dig);
                return true;
            }

            // Another one first, if there is room in the fist; otherwise let go.
            if (HoverTarget != null && Hand.TryGrab(HoverTarget)) return true;

            if (!Hand.IsEmpty)
            {
                Hand.TryDrop(_cell);
                return true;
            }

            // One to a click, or a drag would ransom them and then sell the floor they sat on.
            if (CurrentTool == PlayerTool.Sell && Prison.Ransom(_cell))
            {
                Sold?.Invoke();
                return true;
            }

            // One to a click as well: a drag would empty the shelf in a row. With the last one gone, back to the pick.
            if (CurrentTool == PlayerTool.PlaceOrnament)
            {
                if (_fog.IsExplored(_cell) && Ornaments.Place(CurrentOrnament, _cell) && Ornaments.InStock(CurrentOrnament) == 0) SelectTool(PlayerTool.Dig);
                return true;
            }

            if (!IsSpell(CurrentTool, out var spell)) return false;

            _spells.Cast(spell, _cell);
            return true;
        }

        bool PressSecondary()
        {
            if (!Hand.IsEmpty)
            {
                Hand.TryDrop(_cell);
                return true;
            }

            if (HoverTarget != null && CurrentTool != PlayerTool.Possess) return Hand.TrySlap(HoverTarget);

            if (!IsSpell(CurrentTool, out _) && CurrentTool != PlayerTool.Possess) return false;

            SelectTool(PlayerTool.Dig);
            return true;
        }

        void PaintPrimary()
        {
            switch (CurrentTool)
            {
                case PlayerTool.Dig:
                    if (!_grid.MarkForDigging(_cell.x, _cell.y)) _fog.SetFalseMark(_cell, true);
                    break;

                case PlayerTool.Sell:
                    Sell();
                    break;

                default:
                    if (!_fog.IsExplored(_cell)) break;
                    if (IsDefence(CurrentTool, out var kind)) _defences.Place(kind, _cell);
                    else _rooms.Build(_cell.x, _cell.y, RoomOf(CurrentTool));
                    break;
            }
        }

        /// <summary>Right-drag undoes the left: unmark while digging, tear out while building.</summary>
        void PaintSecondary()
        {
            if (IsDefence(CurrentTool, out _) && _defences.At(_cell) == null) return;
            if (CurrentTool != PlayerTool.Dig) Sell();
            else if (!_grid.UnmarkForDigging(_cell.x, _cell.y)) _fog.SetFalseMark(_cell, false);
        }

        void Sell()
        {
            if (Prison.CaptiveAt(_cell) != null || Ornaments.Take(_cell) || CurrentTool == PlayerTool.PlaceOrnament) return;

            // What stands on the floor goes before the floor does.
            int lost;
            bool sold = _defences.At(_cell) != null ? _defences.Sell(_cell, out lost) : _rooms.Sell(_cell.x, _cell.y, out lost);
            if (!sold) return;

            _resources.ReportSpill(lost);
            Sold?.Invoke();
        }
    }
}
