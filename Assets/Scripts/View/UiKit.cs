using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DK
{
    /// <summary>The look of the interface: carved panels, two typefaces and one kind of button.</summary>
    public static class UiKit
    {
        public static readonly Color Gold = new Color(1f, 0.80f, 0.38f);
        public static readonly Color Bone = new Color(0.90f, 0.85f, 0.76f);
        public static readonly Color Ash = new Color(0.74f, 0.67f, 0.60f);
        public static readonly Color Blood = new Color(0.86f, 0.16f, 0.10f);

        static TMP_FontAsset _display, _text;
        static Sprite _panel, _slot, _bar;

        /// <summary>For titles and numbers.</summary>
        public static TMP_FontAsset Display => _display != null ? _display : _display = Face("Fonts/Gloock-Regular");

        /// <summary>For everything that has to be read.</summary>
        public static TMP_FontAsset Text => _text != null ? _text : _text = Face("Fonts/CrimsonPro-Bold");

        static TMP_FontAsset Face(string path)
        {
            var font = Resources.Load<Font>(path);
            var asset = font != null ? TMP_FontAsset.CreateFontAsset(font) : null;
            if (asset == null) return TMP_Settings.defaultFontAsset;

            asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return asset;
        }

        /// <summary>See <see cref="Models.Forget"/>.</summary>
        public static void Forget() => _panel = _slot = null;

        public static Sprite Panel => _panel != null ? _panel : _panel = Carve(64, 12f, 5f, true);

        public static Sprite Slot => _slot != null ? _slot : _slot = Carve(64, 9f, 3f, false);

        public static Sprite Bar => _bar != null ? _bar : _bar = Pill();

        /// <summary>
        /// A slab with bevelled edges. White is full tint, so one sprite serves for stone and
        /// for a gold selection alike; the rim is kept bright and the face dark and mottled.
        /// </summary>
        static Sprite Carve(int size, float corner, float rim, bool raised)
        {
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half), py = Mathf.Abs(y + 0.5f - half);
                float qx = Mathf.Max(px - (half - 1f - corner), 0f), qy = Mathf.Max(py - (half - 1f - corner), 0f);
                float inside = corner - Mathf.Sqrt(qx * qx + qy * qy);
                inside = Mathf.Min(inside, half - 1f - Mathf.Max(px, py));

                float grain = 0.90f + 0.20f * DetailTextures.Hash(x, y, 71);
                float vertical = y / (float)size;
                Color c;
                if (inside < rim)
                {
                    // Lit from above: the top lip catches it, the bottom one does not.
                    float lip = Mathf.Sin(Mathf.Clamp01(inside / rim) * Mathf.PI);
                    float light = Mathf.Lerp(0.42f, 1f, raised ? vertical : 1f - vertical) * (0.45f + 0.55f * lip);
                    c = (Lang.Sweet ? new Color(1f, 0.60f, 0.78f) : new Color(0.78f, 0.58f, 0.32f)) * light * grain;
                }
                else
                {
                    float shade = Mathf.Lerp(0.30f, 1f, Mathf.Clamp01((inside - rim) / 5f)) * Mathf.Lerp(0.8f, 1.15f, vertical);
                    c = (Lang.Sweet ? new Color(0.36f, 0.13f, 0.28f) : new Color(0.115f, 0.085f, 0.075f)) * shade * grain;
                }

                c.a = Mathf.Clamp01(inside + 0.5f) * (inside < rim ? 1f : 0.93f);
                pixels[y * size + x] = c;
            }

            return Make(pixels, size, size, Vector4.one * (corner + rim + 3f));
        }

        static Sprite Pill()
        {
            const int W = 16, H = 16;
            var pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float shine = Mathf.Lerp(0.55f, 1f, Mathf.Pow(y / (H - 1f), 0.8f));
                pixels[y * W + x] = new Color(shine, shine, shine, 1f);
            }

            return Make(pixels, W, H, new Vector4(2f, 2f, 2f, 2f));
        }

        static Sprite Make(Color[] pixels, int w, int h, Vector4 border)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                                       SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>A rectangle hung from one point of its parent; the pivot is the same point.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Fill(Transform parent, string name, float inset = 0f)
        {
            var rect = Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return rect;
        }

        public static Image Paint(RectTransform rect, Sprite sprite, Color colour, bool blocksMouse = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = colour;
            image.raycastTarget = blocksMouse;
            return image;
        }

        public static TextMeshProUGUI Label(RectTransform rect, string value, float size, Color colour,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool display = false)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = display ? Display : Text;
            text.fontSize = size;
            text.color = colour;
            text.alignment = align;
            text.text = value;
            // Otherwise the full-width lines swallow every click aimed at the map.
            text.raycastTarget = false;
            return text;
        }

        /// <summary>A drop shadow, for text that lies straight on the dungeon.</summary>
        public static T Shadowed<T>(T graphic, float distance = 2f) where T : Graphic
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(distance, -distance);
            return graphic;
        }

        public static UiButton Button(RectTransform rect, string label, float size, Action click)
        {
            var image = Paint(rect, Panel, Color.white, true);
            var button = rect.gameObject.AddComponent<UiButton>();
            button.Face = image;
            button.Clicked = click;
            if (label != null)
                button.Caption = Label(Fill(rect, "Label", 6f), label, size, Bone, TextAlignmentOptions.Center, true);
            return button;
        }
    }

    /// <summary>A button that lights up under the mouse and says so.</summary>
    public class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        /// <summary>Raised for every button there is, so clicks can be heard.</summary>
        public static Action AnyClicked;

        public Action Clicked;
        public Image Face;
        public TextMeshProUGUI Caption;
        public bool Hovered { get; private set; }

        /// <summary>Above one in any channel means picked: an image cannot be brighter than its picture, so that is a glow over it.</summary>
        public Color Tint = Color.white;

        Image _glow;
        float _lit;

        public void OnPointerEnter(PointerEventData _) => Hovered = true;

        public void OnPointerExit(PointerEventData _) => Hovered = false;

        public void OnPointerClick(PointerEventData _)
        {
            AnyClicked?.Invoke();
            Clicked?.Invoke();
        }

        void OnDisable() => Hovered = false;

        void Update()
        {
            _lit = Mathf.MoveTowards(_lit, Hovered ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            Face.color = Tint * (0.82f + 0.18f * _lit) + new Color(0f, 0f, 0f, 1f);

            float over = Tint.maxColorComponent;
            if (over > 1.5f && _glow == null)
            {
                _glow = UiKit.Paint(UiKit.Fill(transform, "Glow", 5f), null, Color.clear);
                _glow.transform.SetAsFirstSibling();
            }

            if (_glow != null) _glow.color = over > 1.5f ? new Color(Tint.r / over, Tint.g / over, Tint.b / over, 0.07f) : Color.clear;
            transform.localScale = Vector3.one * (1f + 0.035f * _lit);
            if (Caption != null) Caption.color = Color.Lerp(UiKit.Bone, UiKit.Gold, _lit);
        }
    }
}
