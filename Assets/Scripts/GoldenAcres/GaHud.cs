using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OrchardShift
{
    /// <summary>
    /// UGUI recreation of the farm_html HUD (index.css + App.tsx), adapted for
    /// first-person play: glass panels, objective card, heading compass, tool
    /// dock, circular minimap, landmark markers/details, map &amp; help dialogs,
    /// photo mode, toasts — plus a crosshair and contextual prompt.
    /// </summary>
    public sealed class GaHud : MonoBehaviour
    {
        // Callbacks assigned by GaGame.
        public Action OnExploreMode;
        public Action OnHarvestMode;
        public Action OnOpenMap;
        public Action OnOpenHelp;
        public Action OnPhotoToggle;
        public Action OnExitPhoto;
        public Action OnPhotoCapture;
        public Action OnResetView;
        public Action OnSoundToggle;
        public Action OnFullscreenToggle;
        public Action OnReseed;
        public Action OnDetailClosed;
        public Action<GaLandmark> OnVisitLandmark;
        public Action<GaLandmark> OnLandmarkAction;

        private static readonly Color Ink = new Color(1f, 248 / 255f, 233 / 255f);
        private static readonly Color Muted = new Color(0xd6 / 255f, 0xcb / 255f, 0xbb / 255f);
        private static readonly Color Gold = new Color(0xf4 / 255f, 0xca / 255f, 0x79 / 255f);
        private static readonly Color Line = new Color(1f, 234 / 255f, 191 / 255f, 0.19f);
        private static readonly Color GlassCol = new Color(33 / 255f, 29 / 255f, 21 / 255f, 0.87f);
        private static readonly Color DarkOnGold = new Color(0x39 / 255f, 0x2b / 255f, 0x17 / 255f);

        private Font dm;
        private Font serif;
        private Sprite[] icons;
        private readonly Dictionary<int, Sprite> roundedSprites = new Dictionary<int, Sprite>();
        private Sprite goldSprite12;
        private Sprite goldSprite8;
        private Sprite circleSprite;
        private Sprite ringSprite;
        private GaMapArt mapArt;

        private RectTransform canvasRect;
        private GameObject gameHud;
        private GameObject photoHud;
        private CanvasGroup fadeGroup;

        // Brand / heading
        private Text headingPrev;
        private Text headingCur;
        private Text headingNext;
        private Text headingDeg;
        private RectTransform headingNeedle;
        private GameObject headingRoot;

        // Top tools
        private GameObject weatherPill;
        private GameObject weatherTextBlock;
        private GameObject fullscreenButton;
        private Image soundIconOn;
        private Image soundIconOff;
        private Image soundBg;
        private Image fullscreenIconOn;
        private Image fullscreenIconOff;
        private Image fullscreenBg;

        // Objective
        private Text objectiveEyebrow;
        private Image objectiveIconTarget;
        private Image objectiveIconCheck;
        private Text objectiveTitle;
        private Text objectiveCopy;
        private Text objectiveCount;
        private RectTransform progressFill;
        private GameObject reseedButton;
        private float progressTrackWidth = 217f;

        // Control guide
        private GameObject controlGuide;
        private GameObject controlGuideCompact;

        // Bottom dock
        private Text hintText;
        private HudButton exploreButton;
        private HudButton harvestButton;
        private bool dockHarvestMode;

        // Minimap
        private RectTransform minimapFrame;
        private RectTransform minimapArrow;
        private Image minimapPlot;
        private GameObject minimapNorth;
        private float minimapSize = 147f;

        // Detail card
        private GameObject detailCard;
        private Image detailIcon;
        private Text detailKind;
        private Text detailTitle;
        private Text detailCopy;
        private Text detailActionLabel;
        private GaLandmark? detailId;

        // Toast
        private GameObject toastRoot;
        private CanvasGroup toastGroup;
        private Text toastMessage;
        private Text toastDetail;
        private Image toastIconWheat;
        private Image toastIconCheck;
        private float toastTimer;
        private float toastDuration = 2.53f;

        // Crosshair / prompt / start hint
        private GameObject crosshairRoot;
        private Image crosshairRing;
        private GameObject promptRoot;
        private Text promptText;
        private GameObject startHint;

        // Markers
        private sealed class Marker
        {
            public GameObject Root;
            public Image FaceBg;
            public Text Label;
        }
        private readonly Dictionary<GaLandmark, Marker> markers = new Dictionary<GaLandmark, Marker>();

        // Dialogs
        private GameObject dimmer;
        private GameObject mapDialog;
        private GameObject helpDialog;
        private Image mapPlotImage;
        private RectTransform mapArrow;
        private RectTransform mapWrap;
        private readonly Dictionary<GaLandmark, Image> mapPins = new Dictionary<GaLandmark, Image>();
        private readonly Dictionary<GaLandmark, Text> landmarkListLabels = new Dictionary<GaLandmark, Text>();
        private GameObject helpReseedButton;
        private GaLandmark? selectedLandmark;

        // Workbench shop
        private GameObject shopDialog;
        private Text shopBalance;
        private readonly List<ShopRowUi> shopRows = new List<ShopRowUi>();
        public Action<string> OnShopItem;

        private sealed class ShopRowUi
        {
            public string Id;
            public Text Price;
            public Text Subtitle;
            public Text ButtonLabel;
            public Button Button;
        }

        /// <summary>One shop row's display state, filled by GaGame.</summary>
        public sealed class ShopEntry
        {
            public string Subtitle = "";
            public string PriceText = "";
            public string ButtonText = "BUY";
            public bool CanBuy;
        }

        private int lastScreenW;
        private int lastScreenH;

        public bool IsDialogOpen => (mapDialog != null && mapDialog.activeSelf) || (helpDialog != null && helpDialog.activeSelf) || (shopDialog != null && shopDialog.activeSelf);
        public bool IsPhotoMode { get; private set; }

        public static GaIcon IconFor(GaLandmark id)
        {
            switch (id)
            {
                case GaLandmark.House: return GaIcon.House;
                case GaLandmark.Windmill: return GaIcon.Windmill;
                case GaLandmark.Barn: return GaIcon.Barn;
                case GaLandmark.Silo: return GaIcon.Silo;
                case GaLandmark.Tractor: return GaIcon.Tractor;
                case GaLandmark.Orchard: return GaIcon.Tree;
                case GaLandmark.Hay: return GaIcon.Boxes;
                case GaLandmark.Gate: return GaIcon.Fence;
                case GaLandmark.Trough: return GaIcon.Droplet;
                case GaLandmark.Shed: return GaIcon.Warehouse;
                case GaLandmark.Balloon: return GaIcon.Cloud;
                default: return GaIcon.Wheat;
            }
        }

        // ------------------------------------------------------------------
        // Texture / sprite generation
        // ------------------------------------------------------------------

        private static float RoundedBoxSdf(float x, float y, float half, float radius)
        {
            float qx = Mathf.Abs(x) - (half - radius);
            float qy = Mathf.Abs(y) - (half - radius);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private Sprite RoundedSprite(int radius)
        {
            if (roundedSprites.TryGetValue(radius, out Sprite found)) return found;
            const int size = 96;
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sdf = RoundedBoxSdf(x + 0.5f - half, y + 0.5f - half, half, radius);
                float a = Mathf.Clamp01(0.5f - sdf);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            roundedSprites[radius] = sprite;
            return sprite;
        }

        private Sprite GoldGradientSprite(int radius)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            var c0 = new Color32(0xf9, 0xd7, 0x93, 255);
            var c1 = new Color32(0xdc, 0x9e, 0x48, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float t = Mathf.Clamp01((x + (size - y)) / (2f * size));
                float sdf = RoundedBoxSdf(x + 0.5f - half, y + 0.5f - half, half, radius);
                float a = Mathf.Clamp01(0.5f - sdf);
                pixels[y * size + x] = new Color32(
                    (byte)Mathf.Lerp(c0.r, c1.r, t),
                    (byte)Mathf.Lerp(c0.g, c1.g, t),
                    (byte)Mathf.Lerp(c0.b, c1.b, t),
                    (byte)(a * 255f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CircleSprite()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - 32f) * (x + 0.5f - 32f) + (y + 0.5f - 32f) * (y + 0.5f - 32f)) - 31f;
                float a = Mathf.Clamp01(0.5f - d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f);
        }

        private static Sprite RingSprite()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(Mathf.Sqrt((x + 0.5f - 32f) * (x + 0.5f - 32f) + (y + 0.5f - 32f) * (y + 0.5f - 32f)) - 27f);
                float a = Mathf.Clamp01(2.5f - d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f);
        }

        private static Texture2D VignetteTexture()
        {
            const int size = 512;
            var pixels = new Color32[size * size];
            float[] stopsY = { 0f, 0.12f, 0.30f, 0.69f, 0.86f, 1f };
            float[] stopsA = { 0.28f, 0.08f, 0f, 0f, 0.22f, 0.51f };
            for (int y = 0; y < size; y++)
            {
                float v = 1f - y / (float)(size - 1); // 1 at top (texture row 0 is bottom after flip handling below)
                float topness = 1f - v;
                float lin = 0f;
                for (int i = 0; i < stopsY.Length - 1; i++)
                {
                    if (topness >= stopsY[i] && topness <= stopsY[i + 1])
                    {
                        float t = (topness - stopsY[i]) / Mathf.Max(stopsY[i + 1] - stopsY[i], 1e-5f);
                        lin = Mathf.Lerp(stopsA[i], stopsA[i + 1], t);
                        break;
                    }
                }
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float dx = (u - 0.49f) * 1.18f;
                    float dy = (v - 0.57f) * 1.18f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) / 1.18f;
                    float radial = 0.25f * Mathf.SmoothStep(0.65f, 1.18f, dist * 1.18f);
                    float a = 1f - (1f - lin) * (1f - radial);
                    pixels[y * size + x] = new Color32(16, 20, 17, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        // ------------------------------------------------------------------
        // Small builders
        // ------------------------------------------------------------------

        private static RectTransform MakeRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Image MakeImage(Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = MakeRect(parent, "Img");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        private Text MakeText(Transform parent, Font font, int size, Color color, string content, TextAnchor align = TextAnchor.UpperLeft)
        {
            var rt = MakeRect(parent, "Txt");
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = content;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Image MakeIcon(Transform parent, GaIcon icon, float size, Color color)
        {
            var img = MakeImage(parent, icons[(int)icon], color);
            img.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size);
            img.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            return img;
        }

        private static void AddShadow(Text text, float alpha = 0.5f)
        {
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(0f, -1f);
        }

        private sealed class HudButton
        {
            public GameObject Root;
            public Image Bg;
            public Image Icon;
            public Text Label;
            public Button Button;
        }

        private HudButton MakeGlassButton(Transform parent, int radius, float w, float h, bool raycastBorder = true)
        {
            var root = MakeRect(parent, "Btn");
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            var border = MakeImage(root, RoundedSprite(radius), Line, raycastBorder);
            Stretch(border.rectTransform, 0f);
            var bg = MakeImage(root, RoundedSprite(Mathf.Max(1, radius - 1)), GlassCol, true);
            Stretch(bg.rectTransform, 1f);
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Button.Transition.None;
            return new HudButton { Root = root.gameObject, Bg = bg, Button = btn };
        }

        private HudButton MakeDockButton(Transform parent, GaIcon icon, string label)
        {
            var root = MakeRect(parent, "DockBtn");
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 45f;
            le.minHeight = 45f;
            var row = MakeRect(root, "Row");
            Stretch(row);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 7f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var bg = MakeImage(root, goldSprite8, new Color(1f, 1f, 1f, 0f), true);
            Stretch(bg.rectTransform, 0f);
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Button.Transition.None;
            btn.targetGraphic = bg;
            var iconImg = MakeIcon(row, icon, 19f, new Color(0xf4 / 255f, 0xcd / 255f, 0x89 / 255f));
            var text = MakeText(row, dm, 12, new Color(0xf2 / 255f, 0xe8 / 255f, 0xd7 / 255f), label, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fle = text.gameObject.AddComponent<ContentSizeFitter>();
            fle.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fle.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            return new HudButton { Root = root.gameObject, Bg = bg, Icon = iconImg, Label = text, Button = btn };
        }

        private void StyleDockButton(HudButton b, bool pressed, bool hover)
        {
            if (b == null || b.Bg == null) return;
            if (pressed)
            {
                b.Bg.color = Color.white;
                if (b.Label != null) b.Label.color = DarkOnGold;
                if (b.Icon != null) b.Icon.color = DarkOnGold;
            }
            else if (hover)
            {
                b.Bg.color = new Color(1f, 1f, 1f, 0.13f);
                if (b.Label != null) b.Label.color = new Color(1f, 0xf5 / 255f, 0xdf / 255f);
                if (b.Icon != null) b.Icon.color = Gold;
            }
            else
            {
                b.Bg.color = new Color(1f, 1f, 1f, 0f);
                if (b.Label != null) b.Label.color = new Color(0xf2 / 255f, 0xe8 / 255f, 0xd7 / 255f);
                if (b.Icon != null) b.Icon.color = new Color(0xf4 / 255f, 0xcd / 255f, 0x89 / 255f);
            }
        }

        private void BindHover(HudButton b, Func<bool> isPressed, Action refresh)
        {
            var trigger = b.Root.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { StyleDockButton(b, isPressed(), true); refresh?.Invoke(); });
            trigger.triggers.Add(enter);
            var exit = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { StyleDockButton(b, isPressed(), false); refresh?.Invoke(); });
            trigger.triggers.Add(exit);
        }

        // A glass card: bordered panel with a padded vertical content group.
        private RectTransform MakeGlassCard(Transform parent, out RectTransform content, int radius = 13, int padding = 16, int spacing = 0)
        {
            var root = MakeRect(parent, "Card");
            var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var border = MakeImage(root, RoundedSprite(radius), Line);
            Stretch(border.rectTransform, 0f);
            var bg = MakeImage(root, RoundedSprite(Mathf.Max(1, radius - 1)), GlassCol);
            Stretch(bg.rectTransform, 1f);
            content = MakeRect(root, "Content");
            Stretch(content);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(padding, padding, padding, padding);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return root;
        }

        private static RectTransform EyebrowRow(Transform parent, int spacing = 7)
        {
            var row = MakeRect(parent, "Row");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 16f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        private Text Eyebrow(Transform parent, string content)
        {
            var t = MakeText(parent, dm, 10, Gold, content.ToUpperInvariant());
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fle = t.gameObject.AddComponent<ContentSizeFitter>();
            fle.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fle.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            return t;
        }

        // ------------------------------------------------------------------
        // Build
        // ------------------------------------------------------------------

        public static GaHud Build(Transform parent, GaMapArt art, Font dmFont, Font serifFont)
        {
            var go = new GameObject("GaHUD", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<GaHud>();
            hud.Init(art, dmFont, serifFont);
            return hud;
        }

        private void Init(GaMapArt art, Font dmFont, Font serifFont)
        {
            mapArt = art;
            dm = dmFont;
            serif = serifFont;
            icons = GaIcons.Generate();
            goldSprite12 = GoldGradientSprite(12);
            goldSprite8 = GoldGradientSprite(8);
            circleSprite = CircleSprite();
            ringSprite = RingSprite();
            canvasRect = (RectTransform)transform;

            // Vignette shade.
            var shadeTex = VignetteTexture();
            var shade = MakeImage(transform, Sprite.Create(shadeTex, new Rect(0, 0, shadeTex.width, shadeTex.height), new Vector2(0.5f, 0.5f)), Color.white);
            Stretch(shade.rectTransform);

            gameHud = new GameObject("GameHud", typeof(RectTransform));
            gameHud.transform.SetParent(transform, false);
            Stretch((RectTransform)gameHud.transform);
            gameHud.AddComponent<CanvasGroup>();

            BuildBrand(gameHud.transform);
            BuildHeading(gameHud.transform);
            BuildTopTools(gameHud.transform);
            BuildObjective(gameHud.transform);
            BuildControlGuide(gameHud.transform);
            BuildBottomDock(gameHud.transform);
            BuildMinimap(gameHud.transform);
            BuildDetailCard(gameHud.transform);
            BuildMarkers(gameHud.transform);
            BuildCrosshairAndPrompt(gameHud.transform);
            BuildToast(gameHud.transform);
            BuildStartHint(gameHud.transform);
            BuildPhotoHud(transform);
            BuildDialogs(transform);

            // Layout groups stack children by their preferred heights; force height
            // control everywhere so text blocks can never collapse to zero height.
            foreach (var hlgEach in GetComponentsInChildren<HorizontalLayoutGroup>(true)) hlgEach.childControlHeight = true;
            foreach (var vlgEach in GetComponentsInChildren<VerticalLayoutGroup>(true)) vlgEach.childControlHeight = true;

            // Intro fade.
            var fade = MakeImage(transform, RoundedSprite(1), new Color(0.05f, 0.05f, 0.04f, 1f), false);
            fade.sprite = null;
            Stretch(fade.rectTransform);
            fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;
            fade.raycastTarget = false;

            Layout(true);
        }

        private void BuildBrand(Transform parent)
        {
            var root = MakeRect(parent, "Brand");
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.sizeDelta = new Vector2(300f, 49f);
            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 13f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.UpperLeft;

            var mark = MakeImage(root, goldSprite12, Color.white);
            mark.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 49f);
            mark.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 49f);
            var mle = mark.gameObject.AddComponent<LayoutElement>();
            mle.preferredWidth = 49f;
            mle.preferredHeight = 49f;
            mle.minWidth = 49f;
            mle.minHeight = 49f;
            var wheat = MakeIcon(mark.transform, GaIcon.Wheat, 29f, new Color(0x35 / 255f, 0x27 / 255f, 0x14 / 255f));
            wheat.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            wheat.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            wheat.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            wheat.rectTransform.anchoredPosition = Vector2.zero;

            var textCol = MakeRect(root, "BrandText");
            var vle = textCol.gameObject.AddComponent<LayoutElement>();
            vle.preferredWidth = 220f;
            vle.minWidth = 220f;
            var vlg = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 1f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            var title = MakeText(textCol, serif, 31, Ink, "Golden Acres");
            title.lineSpacing = 1.06f;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var tle = title.gameObject.AddComponent<LayoutElement>();
            tle.preferredHeight = 37f;
            tle.minHeight = 37f;
            AddShadow(title, 0.45f);
            var sub = MakeText(textCol, dm, 9, new Color(1f, 0xf0 / 255f, 0xd0 / 255f), "INTERACTIVE FARM");
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sle = sub.gameObject.AddComponent<LayoutElement>();
            sle.preferredHeight = 12f;
            sle.minHeight = 12f;
            AddShadow(sub, 0.45f);
        }

        private void BuildHeading(Transform parent)
        {
            headingRoot = new GameObject("Heading", typeof(RectTransform));
            headingRoot.transform.SetParent(parent, false);
            var rt = (RectTransform)headingRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(170f, 56f);
            var vlg = headingRoot.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var pointsRow = MakeRect(rt, "Points");
            var ple = pointsRow.gameObject.AddComponent<LayoutElement>();
            ple.preferredHeight = 14f;
            pointsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            var hlg = pointsRow.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            headingPrev = MakeText(pointsRow, dm, 10, new Color(1f, 0xf1 / 255f, 0xed / 255f, 0.79f), "NW", TextAnchor.MiddleCenter);
            headingCur = MakeText(pointsRow, dm, 15, new Color(1f, 0xf4 / 255f, 0xd9 / 255f), "N", TextAnchor.MiddleCenter);
            headingNext = MakeText(pointsRow, dm, 10, new Color(1f, 0xf1 / 255f, 0xed / 255f, 0.79f), "NE", TextAnchor.MiddleCenter);
            foreach (var t in new[] { headingPrev, headingCur, headingNext })
            {
                AddShadow(t, 0.55f);
                var le = t.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 56f;
                le.minWidth = 56f;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
            }

            var ruler = MakeRect(rt, "Ruler");
            var rle = ruler.gameObject.AddComponent<LayoutElement>();
            rle.preferredHeight = 8f;
            var line = MakeImage(ruler, RoundedSprite(1), new Color(1f, 0xf3 / 255f, 0xd4 / 255f, 0.30f));
            line.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            for (int i = 0; i <= 16; i++)
            {
                var tick = MakeImage(ruler, RoundedSprite(1), new Color(1f, 0xf8 / 255f, 0xda / 255f, 0.42f));
                tick.rectTransform.anchorMin = new Vector2(i / 16f, 0.5f);
                tick.rectTransform.anchorMax = new Vector2(i / 16f, 0.5f);
                tick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                tick.rectTransform.sizeDelta = new Vector2(1f, 4f);
            }
            headingNeedle = MakeRect(ruler, "Needle");
            var needleImg = headingNeedle.gameObject.AddComponent<Image>();
            needleImg.sprite = RoundedSprite(1);
            needleImg.color = new Color(1f, 0xd9 / 255f, 0x81 / 255f);
            needleImg.raycastTarget = false;
            headingNeedle.anchorMin = new Vector2(0.5f, 0.5f);
            headingNeedle.anchorMax = new Vector2(0.5f, 0.5f);
            headingNeedle.pivot = new Vector2(0.5f, 0.5f);
            headingNeedle.sizeDelta = new Vector2(2f, 8f);

            headingDeg = MakeText(rt, dm, 9, new Color(1f, 0xf1 / 255f, 0xd7 / 255f, 0.65f), "000°", TextAnchor.UpperCenter);
            headingDeg.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddShadow(headingDeg, 0.55f);
        }

        private void BuildTopTools(Transform parent)
        {
            var root = MakeRect(parent, "TopTools");
            root.anchorMin = new Vector2(1f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.sizeDelta = new Vector2(260f, 49f);
            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.UpperRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.reverseArrangement = true;

            // Reverse arrangement: first child ends up rightmost (fullscreen), matching the web order.
            var fsBtn = MakeGlassButton(root, 10, 46f, 49f);
            fullscreenButton = fsBtn.Root;
            fullscreenBg = fsBtn.Bg;
            fullscreenIconOn = MakeIcon(fsBtn.Root.transform, GaIcon.Compress, 18f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            fullscreenIconOff = MakeIcon(fsBtn.Root.transform, GaIcon.Expand, 18f, fullscreenIconOn.color);
            CenterIcon(fullscreenIconOn);
            CenterIcon(fullscreenIconOff);
            fullscreenIconOn.gameObject.SetActive(false);
            fsBtn.Button.onClick.AddListener(() => OnFullscreenToggle?.Invoke());

            var sndBtn = MakeGlassButton(root, 10, 46f, 49f);
            soundBg = sndBtn.Bg;
            soundIconOn = MakeIcon(sndBtn.Root.transform, GaIcon.Speaker, 19f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            soundIconOff = MakeIcon(sndBtn.Root.transform, GaIcon.SpeakerX, 19f, soundIconOn.color);
            CenterIcon(soundIconOn);
            CenterIcon(soundIconOff);
            sndBtn.Button.onClick.AddListener(() => OnSoundToggle?.Invoke());

            // Weather pill.
            var pill = MakeRect(root, "Weather");
            var ple = pill.gameObject.AddComponent<LayoutElement>();
            ple.preferredWidth = 145f;
            ple.minWidth = 145f;
            ple.preferredHeight = 49f;
            ple.minHeight = 49f;
            var pBorder = MakeImage(pill, RoundedSprite(10), Line);
            Stretch(pBorder.rectTransform, 0f);
            var pBg = MakeImage(pill, RoundedSprite(9), GlassCol);
            Stretch(pBg.rectTransform, 1f);
            var row = MakeRect(pill, "Row");
            Stretch(row, 1f);
            var rhlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rhlg.padding = new RectOffset(13, 13, 0, 0);
            rhlg.spacing = 11f;
            rhlg.childAlignment = TextAnchor.MiddleLeft;
            rhlg.childControlWidth = false;
            rhlg.childControlHeight = false;
            rhlg.childForceExpandWidth = false;
            rhlg.childForceExpandHeight = false;
            MakeIcon(row, GaIcon.Sun, 24f, Gold);
            weatherTextBlock = new GameObject("WeatherText", typeof(RectTransform));
            weatherTextBlock.transform.SetParent(row, false);
            var wvlg = weatherTextBlock.AddComponent<VerticalLayoutGroup>();
            wvlg.spacing = 2f;
            wvlg.childControlWidth = false;
            wvlg.childControlHeight = false;
            wvlg.childForceExpandWidth = false;
            wvlg.childForceExpandHeight = false;
            var wTitle = MakeText(weatherTextBlock.transform, dm, 13, Ink, "Golden hour");
            wTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            var wSub = MakeText(weatherTextBlock.transform, dm, 9, Muted, "DAY 01 · 6:42 PM");
            wSub.horizontalOverflow = HorizontalWrapMode.Overflow;
            var wf = weatherTextBlock.AddComponent<ContentSizeFitter>();
            wf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            wf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            weatherPill = pill.gameObject;
            var wle = weatherPill.GetComponent<LayoutElement>();
            wle.minWidth = 145f;
        }

        private static void CenterIcon(Image icon)
        {
            icon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void BuildObjective(Transform parent)
        {
            var root = MakeGlassCard(parent, out var content, 13, 18, 0);
            root.name = "Objective";
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.sizeDelta = new Vector2(253f, 10f);

            var eyebrowRow = EyebrowRow(content);
            objectiveIconTarget = MakeIcon(eyebrowRow, GaIcon.Target, 16f, Gold);
            objectiveIconCheck = MakeIcon(eyebrowRow, GaIcon.Check, 16f, Gold);
            objectiveIconCheck.gameObject.SetActive(false);
            objectiveEyebrow = Eyebrow(eyebrowRow, "CURRENT OBJECTIVE");

            objectiveTitle = MakeText(content, serif, 23, Ink, "Harvest the wheat");
            objectiveTitle.lineSpacing = 1.11f;
            var tsp = objectiveTitle.gameObject.AddComponent<LayoutElement>();
            tsp.preferredHeight = 30f;
            tsp.minHeight = 30f;
            // Top margin via spacer.
            AddSpacer(content, 10f);

            objectiveCopy = MakeText(content, dm, 12, Muted, "Aim at golden heads, hold E, and pull them out one by one.");
            objectiveCopy.lineSpacing = 1.43f;
            AddSpacer(content, 7f);

            var metaRow = MakeRect(content, "Meta");
            var mle = metaRow.gameObject.AddComponent<LayoutElement>();
            mle.preferredHeight = 16f;
            var mh = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mh.childAlignment = TextAnchor.MiddleLeft;
            mh.childControlWidth = false;
            mh.childControlHeight = false;
            mh.childForceExpandWidth = false;
            mh.childForceExpandHeight = false;
            var metaLabel = MakeText(metaRow, dm, 11, new Color(0xe2 / 255f, 0xd6 / 255f, 0xc1 / 255f), "Wheat collected");
            metaLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            var mSpacer = MakeRect(metaRow, "Spacer");
            var sle = mSpacer.gameObject.AddComponent<LayoutElement>();
            sle.preferredWidth = 8f;
            var grower = mSpacer.gameObject.AddComponent<HorizontalLayoutGroup>();
            grower.childAlignment = TextAnchor.MiddleRight;
            objectiveCount = MakeText(metaRow, dm, 13, Gold, "0 / 120");
            objectiveCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddSpacer(content, 17f);
            // Rebuild meta row spacing via a spacer element above the track instead.

            var track = MakeRect(content, "Track");
            var tle = track.gameObject.AddComponent<LayoutElement>();
            tle.preferredHeight = 5f;
            var trackBg = MakeImage(track, RoundedSprite(3), new Color(0xe9 / 255f, 0xd3 / 255f, 0xa1 / 255f, 0.17f));
            Stretch(trackBg.rectTransform, 0f);
            progressFill = MakeRect(track, "Fill");
            progressFill.anchorMin = new Vector2(0f, 0f);
            progressFill.anchorMax = new Vector2(0f, 1f);
            progressFill.pivot = new Vector2(0f, 0.5f);
            progressFill.sizeDelta = new Vector2(0f, 5f);
            var fillImg = progressFill.gameObject.AddComponent<Image>();
            fillImg.sprite = goldSprite8;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;
            AddSpacer(content, 7f);

            // Reseed button (visible when complete).
            var reseed = MakeRect(content, "Reseed");
            var rle = reseed.gameObject.AddComponent<LayoutElement>();
            rle.preferredHeight = 18f;
            var rh = reseed.gameObject.AddComponent<HorizontalLayoutGroup>();
            rh.spacing = 6f;
            rh.childControlWidth = false;
            rh.childControlHeight = false;
            rh.childForceExpandWidth = false;
            rh.childForceExpandHeight = false;
            rh.childAlignment = TextAnchor.MiddleLeft;
            MakeIcon(rh.transform, GaIcon.Reset, 13f, Gold);
            var rText = MakeText(rh.transform, dm, 12, Gold, "Reseed the field");
            rText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rBtn = reseed.gameObject.AddComponent<Button>();
            rBtn.transition = Button.Transition.None;
            var rHit = MakeImage(reseed, RoundedSprite(6), new Color(1f, 1f, 1f, 0f), true);
            Stretch(rHit.rectTransform, 0f);
            rBtn.targetGraphic = rHit;
            rBtn.onClick.AddListener(() => OnReseed?.Invoke());
            reseedButton = reseed.gameObject;
            reseedButton.SetActive(false);
        }

        private static void AddSpacer(Transform parent, float height)
        {
            var spacer = MakeRect(parent, "Spacer");
            var le = spacer.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleHeight = 0f;
        }

        private void BuildControlGuide(Transform parent)
        {
            var root = MakeGlassCard(parent, out var content, 12, 14, 8);
            root.name = "ControlGuide";
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(0f, 0f);
            root.pivot = new Vector2(0f, 0f);
            root.sizeDelta = new Vector2(162f, 10f);
            controlGuide = root.gameObject;

            var headBtn = MakeRect(content, "GuideHead");
            var hle = headBtn.gameObject.AddComponent<LayoutElement>();
            hle.preferredHeight = 16f;
            var hh = headBtn.gameObject.AddComponent<HorizontalLayoutGroup>();
            hh.childAlignment = TextAnchor.MiddleLeft;
            hh.childControlWidth = false;
            hh.childControlHeight = false;
            hh.childForceExpandWidth = false;
            hh.childForceExpandHeight = false;
            var hText = MakeText(headBtn, dm, 10, new Color(0xf4 / 255f, 0xdd / 255f, 0xad / 255f), "CONTROLS");
            hText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var hIcon = MakeIcon(headBtn, GaIcon.Help, 15f, new Color(0xe8 / 255f, 0xd1 / 255f, 0xa3 / 255f, 0.65f));
            var hBtn = headBtn.gameObject.AddComponent<Button>();
            hBtn.transition = Button.Transition.None;
            var hHit = MakeImage(headBtn, RoundedSprite(6), new Color(1f, 1f, 1f, 0f), true);
            Stretch(hHit.rectTransform, 0f);
            hBtn.targetGraphic = hHit;
            hBtn.onClick.AddListener(() => OnOpenHelp?.Invoke());

            GuideRow(content, GaIcon.Move, "WASD to walk");
            GuideRow(content, GaIcon.Mouse, "Mouse to look");
            GuideRow(content, GaIcon.Pointer, "Hold E to harvest");

            // Compact variant (small screens): just a help button.
            controlGuideCompact = new GameObject("ControlGuideCompact", typeof(RectTransform));
            controlGuideCompact.transform.SetParent(parent, false);
            var crt = (RectTransform)controlGuideCompact.transform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0f, 0f);
            crt.sizeDelta = new Vector2(39f, 39f);
            var cBtn = MakeGlassButton(crt, 10, 39f, 39f);
            Stretch(cBtn.Root.GetComponent<RectTransform>());
            var cIcon = MakeIcon(cBtn.Root.transform, GaIcon.Help, 17f, new Color(0xe8 / 255f, 0xd1 / 255f, 0xa3 / 255f, 0.65f));
            CenterIcon(cIcon);
            cBtn.Button.onClick.AddListener(() => OnOpenHelp?.Invoke());
            controlGuideCompact.SetActive(false);
        }

        private void GuideRow(Transform parent, GaIcon icon, string label)
        {
            var row = MakeRect(parent, "GuideRow");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 16f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 9f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            MakeIcon(row, icon, 15f, new Color(0xdb / 255f, 0xbd / 255f, 0x85 / 255f));
            var t = MakeText(row, dm, 11, new Color(0xe7 / 255f, 0xdd / 255f, 0xc8 / 255f), label);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildBottomDock(Transform parent)
        {
            var root = MakeRect(parent, "BottomCenter");
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(520f, 10f);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 9f;
            vlg.childAlignment = TextAnchor.LowerCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Hint pill.
            var hint = MakeRect(root, "DockHint");
            var hle = hint.gameObject.AddComponent<LayoutElement>();
            hle.preferredHeight = 30f;
            hle.minHeight = 30f;
            var hFit = hint.gameObject.AddComponent<ContentSizeFitter>();
            hFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var hBorder = MakeImage(hint, RoundedSprite(6), new Color(1f, 0xe2 / 255f, 0xab / 255f, 0.13f));
            Stretch(hBorder.rectTransform, 0f);
            var hBg = MakeImage(hint, RoundedSprite(5), new Color(0x27 / 255f, 0x21 / 255f, 0x19 / 255f, 0.62f));
            Stretch(hBg.rectTransform, 1f);
            var hintRow = MakeRect(hint, "Row");
            Stretch(hintRow, 0f);
            var hhlg = hintRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhlg.padding = new RectOffset(11, 11, 0, 0);
            hhlg.spacing = 6f;
            hhlg.childAlignment = TextAnchor.MiddleLeft;
            hhlg.childControlWidth = false;
            hhlg.childControlHeight = false;
            hhlg.childForceExpandWidth = false;
            hhlg.childForceExpandHeight = false;
            MakeIcon(hintRow, GaIcon.Pointer, 13f, Gold);
            hintText = MakeText(hintRow, dm, 11, new Color(1f, 0xf3 / 255f, 0xdb / 255f), "Walk the farm");
            hintText.horizontalOverflow = HorizontalWrapMode.Overflow;
            hintText.verticalOverflow = VerticalWrapMode.Truncate;
            var htFit = hintText.gameObject.AddComponent<ContentSizeFitter>();
            htFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            htFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Tool dock.
            var dock = MakeRect(root, "ToolDock");
            var dle = dock.gameObject.AddComponent<LayoutElement>();
            dle.preferredHeight = 58f;
            dle.minHeight = 58f;
            var dFit = dock.gameObject.AddComponent<ContentSizeFitter>();
            dFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            dFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var dBorder = MakeImage(dock, RoundedSprite(13), Line);
            Stretch(dBorder.rectTransform, 0f);
            var dBg = MakeImage(dock, RoundedSprite(12), GlassCol);
            Stretch(dBg.rectTransform, 1f);
            var dockRow = MakeRect(dock, "Row");
            Stretch(dockRow, 0f);
            var dhlg = dockRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.padding = new RectOffset(5, 5, 5, 5);
            dhlg.spacing = 3f;
            dhlg.childAlignment = TextAnchor.MiddleCenter;
            dhlg.childControlWidth = false;
            dhlg.childControlHeight = false;
            dhlg.childForceExpandWidth = false;
            dhlg.childForceExpandHeight = false;

            exploreButton = MakeDockButton(dockRow, GaIcon.Compass, "Explore");
            exploreButton.Button.onClick.AddListener(() => OnExploreMode?.Invoke());
            harvestButton = MakeDockButton(dockRow, GaIcon.Wheat, "Harvest");
            harvestButton.Button.onClick.AddListener(() => OnHarvestMode?.Invoke());
            var mapBtn = MakeDockButton(dockRow, GaIcon.Map, "Map");
            mapBtn.Button.onClick.AddListener(() => OnOpenMap?.Invoke());
            var photoBtn = MakeDockButton(dockRow, GaIcon.Camera, "Photo");
            photoBtn.Button.onClick.AddListener(() => OnPhotoToggle?.Invoke());

            var divider = MakeImage(dockRow, RoundedSprite(1), new Color(0xf4 / 255f, 0xca / 255f, 0x79 / 255f, 0.16f));
            divider.rectTransform.sizeDelta = new Vector2(1f, 25f);
            var divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.preferredWidth = 1f;
            divLe.minWidth = 1f;
            divLe.preferredHeight = 25f;

            var resetBtnRoot = MakeRect(dockRow, "ResetBtn");
            var rle = resetBtnRoot.gameObject.AddComponent<LayoutElement>();
            rle.preferredWidth = 38f;
            rle.minWidth = 38f;
            rle.preferredHeight = 45f;
            rle.minHeight = 45f;
            var rBg = MakeImage(resetBtnRoot, RoundedSprite(8), new Color(1f, 1f, 1f, 0f), true);
            Stretch(rBg.rectTransform, 0f);
            var rBtn = resetBtnRoot.gameObject.AddComponent<Button>();
            rBtn.transition = Button.Transition.None;
            rBtn.targetGraphic = rBg;
            var rIcon = MakeIcon(resetBtnRoot, GaIcon.Reset, 17f, new Color(0xf2 / 255f, 0xe8 / 255f, 0xd7 / 255f));
            CenterIcon(rIcon);
            rBtn.onClick.AddListener(() => OnResetView?.Invoke());

            BindHover(exploreButton, () => !dockHarvestMode, () => { });
            BindHover(harvestButton, () => dockHarvestMode, () => { });
            exploreButton.Button.onClick.AddListener(() => RefreshDock(false));
            harvestButton.Button.onClick.AddListener(() => RefreshDock(true));
            RefreshDock(false);
        }

        private void RefreshDock(bool harvestMode)
        {
            dockHarvestMode = harvestMode;
            StyleDockButton(exploreButton, !harvestMode, false);
            StyleDockButton(harvestButton, harvestMode, false);
        }

        public void SetMode(bool harvestMode)
        {
            RefreshDock(harvestMode);
        }

        private void BuildMinimap(Transform parent)
        {
            var root = MakeRect(parent, "MiniMap");
            root.anchorMin = new Vector2(1f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.sizeDelta = new Vector2(160f, 10f);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 7f;
            vlg.childAlignment = TextAnchor.LowerRight;
            vlg.childControlWidth = false;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            minimapFrame = MakeRect(root, "Frame");
            var fle = minimapFrame.gameObject.AddComponent<LayoutElement>();
            fle.preferredWidth = 147f;
            fle.preferredHeight = 147f;
            fle.minWidth = 147f;
            fle.minHeight = 147f;

            var frameBg = MakeImage(minimapFrame, circleSprite, new Color(0x30 / 255f, 0x28 / 255f, 0x19 / 255f, 0.92f), true);
            Stretch(frameBg.rectTransform, 0f);
            var frameRing = MakeImage(minimapFrame, ringSprite, new Color(0xea / 255f, 0xd6 / 255f, 0xa6 / 255f, 0.71f));
            Stretch(frameRing.rectTransform, 0f);
            var mapImg = MakeImage(minimapFrame, Sprite.Create(mapArt.MapCircleTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f)), Color.white);
            Stretch(mapImg.rectTransform, 3f);
            minimapPlot = MakeImage(minimapFrame, Sprite.Create(mapArt.PlotCircleTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f)), Color.white);
            Stretch(minimapPlot.rectTransform, 3f);
            minimapArrow = MakeRect(minimapFrame, "Arrow");
            minimapArrow.anchorMin = new Vector2(0.5f, 0.5f);
            minimapArrow.anchorMax = new Vector2(0.5f, 0.5f);
            minimapArrow.pivot = new Vector2(0.5f, 0.5f);
            minimapArrow.sizeDelta = new Vector2(50f, 50f);
            var arrowImg = minimapArrow.gameObject.AddComponent<Image>();
            arrowImg.sprite = Sprite.Create(mapArt.ArrowTexture, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
            arrowImg.raycastTarget = false;

            var btn = minimapFrame.gameObject.AddComponent<Button>();
            btn.transition = Button.Transition.None;
            btn.targetGraphic = frameBg;
            btn.onClick.AddListener(() => OnOpenMap?.Invoke());

            // North badge.
            minimapNorth = new GameObject("North", typeof(RectTransform));
            minimapNorth.transform.SetParent(minimapFrame, false);
            var nrt = (RectTransform)minimapNorth.transform;
            nrt.anchorMin = new Vector2(0.5f, 1f);
            nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.pivot = new Vector2(0.5f, 0.5f);
            nrt.sizeDelta = new Vector2(20f, 20f);
            var nBg = MakeImage(nrt, circleSprite, new Color(0x32 / 255f, 0x2a / 255f, 0x1c / 255f));
            Stretch(nBg.rectTransform, 0f);
            var nRing = MakeImage(nrt, ringSprite, new Color(0xe8 / 255f, 0xca / 255f, 0x8c / 255f, 0.67f));
            Stretch(nRing.rectTransform, 0f);
            var nText = MakeText(nrt, dm, 10, new Color(1f, 0xe8 / 255f, 0xb6 / 255f), "N", TextAnchor.MiddleCenter);
            Stretch(nText.rectTransform, 0f);

            // Caption.
            var caption = MakeRect(root, "Caption");
            var cle = caption.gameObject.AddComponent<LayoutElement>();
            cle.preferredHeight = 14f;
            var chl = caption.gameObject.AddComponent<HorizontalLayoutGroup>();
            chl.spacing = 5f;
            chl.childAlignment = TextAnchor.MiddleCenter;
            chl.childControlWidth = false;
            chl.childControlHeight = false;
            chl.childForceExpandWidth = false;
            chl.childForceExpandHeight = false;
            MakeIcon(caption, GaIcon.Pin, 11f, new Color(0xf7 / 255f, 0xd7 / 255f, 0x99 / 255f));
            var capText = MakeText(caption, dm, 9, new Color(1f, 0xed / 255f, 0xc6 / 255f), "FARM MAP");
            capText.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddShadow(capText, 0.7f);
            MakeIcon(caption, GaIcon.ArrowUpRight, 11f, new Color(0xf7 / 255f, 0xd7 / 255f, 0x99 / 255f));
        }

        private void BuildDetailCard(Transform parent)
        {
            var root = MakeGlassCard(parent, out var content, 13, 16, 0);
            root.name = "LandmarkDetail";
            root.anchorMin = new Vector2(1f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.sizeDelta = new Vector2(278f, 10f);
            detailCard = root.gameObject;
            detailCard.SetActive(false);

            var headRow = MakeRect(content, "Head");
            var hle = headRow.gameObject.AddComponent<LayoutElement>();
            hle.preferredHeight = 34f;
            var hhlg = headRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhlg.spacing = 9f;
            hhlg.childAlignment = TextAnchor.MiddleLeft;
            hhlg.childControlWidth = false;
            hhlg.childControlHeight = false;
            hhlg.childForceExpandWidth = false;
            hhlg.childForceExpandHeight = false;

            var iconBox = MakeRect(headRow, "IconBox");
            var ile = iconBox.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 35f;
            ile.minWidth = 35f;
            ile.preferredHeight = 34f;
            ile.minHeight = 34f;
            var ibBorder = MakeImage(iconBox, RoundedSprite(8), new Color(0xf4 / 255f, 0xca / 255f, 0x79 / 255f, 0.25f));
            Stretch(ibBorder.rectTransform, 0f);
            var ibBg = MakeImage(iconBox, RoundedSprite(7), new Color(0xf4 / 255f, 0xca / 255f, 0x79 / 255f, 0.07f));
            Stretch(ibBg.rectTransform, 1f);
            detailIcon = MakeIcon(iconBox, GaIcon.House, 20f, Gold);
            CenterIcon(detailIcon);

            detailKind = Eyebrow(headRow, "FARM LANDMARK");
            var spacer = MakeRect(headRow, "Spacer");
            var sle = spacer.gameObject.AddComponent<LayoutElement>();
            sle.preferredWidth = 30f;
            sle.minWidth = 30f;
            sle.flexibleWidth = 1f;

            var closeBtn = MakeGlassButton(headRow, 8, 31f, 31f);
            var closeIcon = MakeIcon(closeBtn.Root.transform, GaIcon.Close, 17f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            CenterIcon(closeIcon);
            closeBtn.Button.onClick.AddListener(() =>
            {
                detailCard.SetActive(false);
                detailId = null;
                OnDetailClosed?.Invoke();
            });

            AddSpacer(content, 10f);
            detailTitle = MakeText(content, serif, 27, Ink, "Landmark");
            detailTitle.lineSpacing = 1.11f;
            var dtLe = detailTitle.gameObject.AddComponent<LayoutElement>();
            dtLe.preferredHeight = 34f;
            dtLe.minHeight = 34f;
            AddSpacer(content, 7f);
            detailCopy = MakeText(content, dm, 12, Muted, "");
            detailCopy.lineSpacing = 1.52f;
            AddSpacer(content, 15f);

            var actions = MakeRect(content, "Actions");
            var ale = actions.gameObject.AddComponent<LayoutElement>();
            ale.preferredHeight = 38f;
            var ahlg = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 8f;
            ahlg.childAlignment = TextAnchor.MiddleLeft;
            ahlg.childControlWidth = false;
            ahlg.childControlHeight = false;
            ahlg.childForceExpandWidth = false;
            ahlg.childForceExpandHeight = false;

            var accent = MakeRect(actions, "AccentBtn");
            var accLe = accent.gameObject.AddComponent<LayoutElement>();
            accLe.preferredHeight = 38f;
            accLe.minHeight = 38f;
            accLe.flexibleWidth = 1f;
            var accBg = MakeImage(accent, RoundedSprite(8), new Color(0xef / 255f, 0xc6 / 255f, 0x7d / 255f), true);
            Stretch(accBg.rectTransform, 0f);
            var accBtn = accent.gameObject.AddComponent<Button>();
            accBtn.transition = Button.Transition.None;
            accBtn.targetGraphic = accBg;
            var accRow = MakeRect(accent, "Row");
            Stretch(accRow, 0f);
            var accHlg = accRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            accHlg.padding = new RectOffset(12, 12, 0, 0);
            accHlg.spacing = 8f;
            accHlg.childAlignment = TextAnchor.MiddleCenter;
            accHlg.childControlWidth = false;
            accHlg.childControlHeight = false;
            accHlg.childForceExpandWidth = false;
            accHlg.childForceExpandHeight = false;
            detailActionLabel = MakeText(accRow, dm, 12, new Color(0x35 / 255f, 0x27 / 255f, 0x15 / 255f), "Interact");
            detailActionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            MakeIcon(accRow, GaIcon.ArrowUpRight, 15f, new Color(0x35 / 255f, 0x27 / 255f, 0x15 / 255f));
            accBtn.onClick.AddListener(() =>
            {
                if (detailId.HasValue) OnLandmarkAction?.Invoke(detailId.Value);
            });

            var focusBtn = MakeGlassButton(actions, 8, 38f, 38f);
            var focusIcon = MakeIcon(focusBtn.Root.transform, GaIcon.Crosshair, 17f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            CenterIcon(focusIcon);
            focusBtn.Button.onClick.AddListener(() =>
            {
                if (detailId.HasValue) OnVisitLandmark?.Invoke(detailId.Value);
            });
        }

        private void BuildMarkers(Transform parent)
        {
            foreach (var id in GaData.Markers)
            {
                var root = MakeRect(parent, "Marker-" + id);
                root.anchorMin = new Vector2(0.5f, 0.5f);
                root.anchorMax = new Vector2(0.5f, 0.5f);
                root.pivot = new Vector2(0.5f, 1f);
                root.sizeDelta = new Vector2(150f, 34f);
                var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = false;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 0f;

                bool wheat = id == GaLandmark.Wheat;
                var face = MakeRect(root, "Face");
                var fle = face.gameObject.AddComponent<LayoutElement>();
                fle.preferredHeight = 26f;
                var fFit = face.gameObject.AddComponent<ContentSizeFitter>();
                fFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
                face.gameObject.AddComponent<HorizontalLayoutGroup>();
                var fhlg = face.GetComponent<HorizontalLayoutGroup>();
                fhlg.padding = new RectOffset(9, 9, 5, 5);
                fhlg.spacing = 6f;
                fhlg.childAlignment = TextAnchor.MiddleCenter;
                fhlg.childControlWidth = false;
                fhlg.childControlHeight = false;
                fhlg.childForceExpandWidth = false;
                fhlg.childForceExpandHeight = false;
                var faceBg = MakeImage(face, RoundedSprite(7), wheat ? new Color(0xef / 255f, 0xd1 / 255f, 0x8d / 255f, 0.94f) : new Color(0x27 / 255f, 0x23 / 255f, 0x1b / 255f, 0.83f));
                Stretch(faceBg.rectTransform, 0f);
                faceBg.transform.SetAsFirstSibling();
                var iconColor = wheat ? new Color(0x69 / 255f, 0x49 / 255f, 0x1a / 255f) : Gold;
                MakeIcon(face, IconFor(id), 14f, iconColor);
                var label = MakeText(face, dm, 11, wheat ? new Color(0x3c / 255f, 0x2b / 255f, 0x14 / 255f) : new Color(1f, 0xf5 / 255f, 0xdf / 255f), GaData.Info(id).Name);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;

                var stem = MakeImage(root, RoundedSprite(1), new Color(1f, 0xe3 / 255f, 0xaa / 255f, 0.67f));
                stem.rectTransform.sizeDelta = new Vector2(1f, 7f);
                var stemLe = stem.gameObject.AddComponent<LayoutElement>();
                stemLe.preferredWidth = 1f;
                stemLe.preferredHeight = 7f;
                var dot = MakeImage(root, circleSprite, new Color(1f, 0xf0 / 255f, 0xc2 / 255f));
                dot.rectTransform.sizeDelta = new Vector2(6f, 6f);
                var dotLe = dot.gameObject.AddComponent<LayoutElement>();
                dotLe.preferredWidth = 6f;
                dotLe.preferredHeight = 6f;

                root.gameObject.SetActive(false);
                markers[id] = new Marker { Root = root.gameObject, FaceBg = faceBg, Label = label };
            }
        }

        private void BuildCrosshairAndPrompt(Transform parent)
        {
            crosshairRoot = new GameObject("Crosshair", typeof(RectTransform));
            crosshairRoot.transform.SetParent(parent, false);
            var crt = (RectTransform)crosshairRoot.transform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(34f, 34f);
            crosshairRing = MakeImage(crt, ringSprite, new Color(1f, 1f, 1f, 0.85f));
            Stretch(crosshairRing.rectTransform, 0f);
            var dot = MakeImage(crt, circleSprite, new Color(1f, 1f, 1f, 0.9f));
            dot.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dot.rectTransform.sizeDelta = new Vector2(3f, 3f);
            crosshairRoot.SetActive(false);

            promptRoot = new GameObject("Prompt", typeof(RectTransform));
            promptRoot.transform.SetParent(parent, false);
            var prt = (RectTransform)promptRoot.transform;
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -96f);
            prt.sizeDelta = new Vector2(320f, 30f);
            var pBorder = MakeImage(prt, RoundedSprite(7), new Color(1f, 0xe2 / 255f, 0xab / 255f, 0.22f));
            Stretch(pBorder.rectTransform, 0f);
            var pBg = MakeImage(prt, RoundedSprite(6), new Color(0x27 / 255f, 0x21 / 255f, 0x19 / 255f, 0.78f));
            Stretch(pBg.rectTransform, 1f);
            promptText = MakeText(prt, dm, 12, Ink, "", TextAnchor.MiddleCenter);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(promptText.rectTransform, 0f);
            promptRoot.SetActive(false);
        }

        private void BuildToast(Transform parent)
        {
            toastRoot = new GameObject("Toast", typeof(RectTransform));
            toastRoot.transform.SetParent(parent, false);
            var rt = (RectTransform)toastRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(340f, 44f);
            toastGroup = toastRoot.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            var hFit = toastRoot.AddComponent<ContentSizeFitter>();
            hFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var border = MakeImage(rt, RoundedSprite(9), Line);
            Stretch(border.rectTransform, 0f);
            var bg = MakeImage(rt, RoundedSprite(8), GlassCol);
            Stretch(bg.rectTransform, 1f);
            var row = MakeRect(rt, "Row");
            Stretch(row, 0f);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(13, 13, 9, 9);
            hlg.spacing = 9f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            toastIconWheat = MakeIcon(row, GaIcon.Wheat, 19f, Gold);
            toastIconCheck = MakeIcon(row, GaIcon.Check, 18f, Gold);
            toastIconCheck.gameObject.SetActive(false);
            var col = MakeRect(row, "Col");
            var vle = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vle.spacing = 2f;
            vle.childControlWidth = false;
            vle.childControlHeight = true;
            vle.childForceExpandWidth = false;
            vle.childForceExpandHeight = false;
            var cFit = col.gameObject.AddComponent<ContentSizeFitter>();
            cFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            cFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            toastMessage = MakeText(col, dm, 12, Ink, "");
            toastMessage.horizontalOverflow = HorizontalWrapMode.Overflow;
            var tmLe = toastMessage.gameObject.AddComponent<LayoutElement>();
            tmLe.preferredHeight = 16f;
            tmLe.minHeight = 16f;
            toastDetail = MakeText(col, dm, 11, Muted, "");
            toastDetail.horizontalOverflow = HorizontalWrapMode.Overflow;
            var tdLe = toastDetail.gameObject.AddComponent<LayoutElement>();
            tdLe.preferredHeight = 15f;
            tdLe.minHeight = 15f;
            toastRoot.SetActive(false);
        }

        private void BuildStartHint(Transform parent)
        {
            startHint = new GameObject("StartHint", typeof(RectTransform));
            startHint.transform.SetParent(parent, false);
            var rt = (RectTransform)startHint.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 150f);
            rt.sizeDelta = new Vector2(340f, 46f);
            var border = MakeImage(rt, RoundedSprite(10), Line);
            Stretch(border.rectTransform, 0f);
            var bg = MakeImage(rt, RoundedSprite(9), GlassCol);
            Stretch(bg.rectTransform, 1f);
            var row = MakeRect(rt, "Row");
            Stretch(row, 0f);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 0, 0);
            hlg.spacing = 9f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            MakeIcon(row, GaIcon.Pointer, 16f, Gold);
            var t = MakeText(row, dm, 13, Ink, "Click to look around the farm");
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildPhotoHud(Transform parent)
        {
            photoHud = new GameObject("PhotoHud", typeof(RectTransform));
            photoHud.transform.SetParent(parent, false);
            Stretch((RectTransform)photoHud.transform);

            // Label (top center).
            var label = MakeRect(photoHud.transform, "PhotoLabel");
            label.anchorMin = new Vector2(0.5f, 1f);
            label.anchorMax = new Vector2(0.5f, 1f);
            label.pivot = new Vector2(0.5f, 1f);
            label.sizeDelta = new Vector2(180f, 42f);
            var lBorder = MakeImage(label, RoundedSprite(9), Line);
            Stretch(lBorder.rectTransform, 0f);
            var lBg = MakeImage(label, RoundedSprite(8), GlassCol);
            Stretch(lBg.rectTransform, 1f);
            var lRow = MakeRect(label, "Row");
            Stretch(lRow, 0f);
            var lhlg = lRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            lhlg.padding = new RectOffset(14, 14, 0, 0);
            lhlg.spacing = 9f;
            lhlg.childAlignment = TextAnchor.MiddleCenter;
            lhlg.childControlWidth = false;
            lhlg.childControlHeight = false;
            lhlg.childForceExpandWidth = false;
            lhlg.childForceExpandHeight = false;
            MakeIcon(lRow, GaIcon.Camera, 19f, Gold);
            var lt = MakeText(lRow, dm, 13, Ink, "Photo mode");
            lt.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Actions (bottom center).
            var actions = MakeRect(photoHud.transform, "PhotoActions");
            actions.anchorMin = new Vector2(0.5f, 0f);
            actions.anchorMax = new Vector2(0.5f, 0f);
            actions.pivot = new Vector2(0.5f, 0f);
            actions.sizeDelta = new Vector2(300f, 48f);
            var aBorder = MakeImage(actions, RoundedSprite(11), Line);
            Stretch(aBorder.rectTransform, 0f);
            var aBg = MakeImage(actions, RoundedSprite(10), GlassCol);
            Stretch(aBg.rectTransform, 1f);
            var aRow = MakeRect(actions, "Row");
            Stretch(aRow, 0f);
            var ahlg = aRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.padding = new RectOffset(5, 5, 5, 5);
            ahlg.spacing = 5f;
            ahlg.childAlignment = TextAnchor.MiddleCenter;
            ahlg.childControlWidth = false;
            ahlg.childControlHeight = false;
            ahlg.childForceExpandWidth = false;
            ahlg.childForceExpandHeight = false;

            var capture = MakeRect(aRow, "CaptureBtn");
            var cle = capture.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 170f;
            cle.minWidth = 170f;
            cle.preferredHeight = 38f;
            var capBg = MakeImage(capture, RoundedSprite(8), new Color(0xef / 255f, 0xc6 / 255f, 0x7d / 255f), true);
            Stretch(capBg.rectTransform, 0f);
            var capBtn = capture.gameObject.AddComponent<Button>();
            capBtn.transition = Button.Transition.None;
            capBtn.targetGraphic = capBg;
            var capRow = MakeRect(capture, "Row");
            Stretch(capRow, 0f);
            var capHlg = capRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            capHlg.padding = new RectOffset(12, 12, 0, 0);
            capHlg.spacing = 8f;
            capHlg.childAlignment = TextAnchor.MiddleCenter;
            capHlg.childControlWidth = false;
            capHlg.childControlHeight = false;
            capHlg.childForceExpandWidth = false;
            capHlg.childForceExpandHeight = false;
            MakeIcon(capRow, GaIcon.Camera, 17f, new Color(0x35 / 255f, 0x27 / 255f, 0x15 / 255f));
            var capText = MakeText(capRow, dm, 12, new Color(0x35 / 255f, 0x27 / 255f, 0x15 / 255f), "Capture photo");
            capText.horizontalOverflow = HorizontalWrapMode.Overflow;
            capBtn.onClick.AddListener(() => OnPhotoCapture?.Invoke());

            var exitBtn = MakeGlassButton(aRow, 8, 38f, 38f);
            var exitIcon = MakeIcon(exitBtn.Root.transform, GaIcon.Close, 17f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            CenterIcon(exitIcon);
            exitBtn.Button.onClick.AddListener(() => OnExitPhoto?.Invoke());

            photoHud.SetActive(false);
        }

        private void BuildDialogs(Transform parent)
        {
            // Dimmer.
            dimmer = new GameObject("Dimmer", typeof(RectTransform));
            dimmer.transform.SetParent(parent, false);
            Stretch((RectTransform)dimmer.transform);
            var dimImg = dimmer.AddComponent<Image>();
            dimImg.color = new Color(0.10f, 0.10f, 0.09f, 0.58f);
            dimImg.raycastTarget = true;
            var dimBtn = dimmer.AddComponent<Button>();
            dimBtn.transition = Button.Transition.None;
            dimBtn.targetGraphic = dimImg;
            dimBtn.onClick.AddListener(CloseDialogsAction);
            dimmer.SetActive(false);

            mapDialog = BuildMapDialog(parent);
            helpDialog = BuildHelpDialog(parent);
            shopDialog = BuildShopDialog(parent);
            RefreshPlots();
        }

        private GameObject DialogShell(Transform parent, out RectTransform content, float width)
        {
            var shell = new GameObject("Dialog", typeof(RectTransform));
            shell.transform.SetParent(parent, false);
            var srt = (RectTransform)shell.transform;
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(width, 10f);
            var fitter = shell.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var border = MakeImage(shell.transform, RoundedSprite(16), new Color(1f, 234 / 255f, 191 / 255f, 0.22f));
            Stretch(border.rectTransform, 0f);
            var bg = MakeImage(shell.transform, RoundedSprite(15), new Color(0x28 / 255f, 0x25 / 255f, 0x1d / 255f, 0.93f));
            Stretch(bg.rectTransform, 1f);
            content = MakeRect(shell.transform, "Content");
            Stretch(content);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 24, 24);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            shell.SetActive(false);
            return shell;
        }

        private void DialogHeader(RectTransform content, string kicker, string title, string description, Action onClose)
        {
            var head = MakeRect(content, "Head");
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.preferredHeight = 96f;
            hle.minHeight = 96f;
            var hhlg = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhlg.childAlignment = TextAnchor.UpperLeft;
            hhlg.childControlWidth = false;
            hhlg.childControlHeight = false;
            hhlg.childForceExpandWidth = false;
            hhlg.childForceExpandHeight = false;
            hhlg.spacing = 12f;

            var textCol = MakeRect(head, "TextCol");
            var tle = textCol.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 1f;
            tle.minWidth = 10f;
            var tvlg = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tvlg.spacing = 2f;
            tvlg.childControlWidth = true;
            tvlg.childControlHeight = true;
            tvlg.childForceExpandWidth = false;
            tvlg.childForceExpandHeight = false;
            Eyebrow(textCol, kicker);
            var titleText = MakeText(textCol, serif, 34, Ink, title);
            titleText.lineSpacing = 1.11f;
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var titleLe = titleText.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 40f;
            titleLe.minHeight = 40f;
            if (!string.IsNullOrEmpty(description))
            {
                var desc = MakeText(textCol, dm, 13, Muted, description);
                desc.lineSpacing = 1.4f;
                var descLe = desc.gameObject.AddComponent<LayoutElement>();
                descLe.minHeight = 18f;
                descLe.flexibleHeight = 1f;
            }
            var tFit = textCol.gameObject.AddComponent<ContentSizeFitter>();
            tFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            tFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var closeBtn = MakeGlassButton(head, 8, 35f, 35f);
            var closeIcon = MakeIcon(closeBtn.Root.transform, GaIcon.Close, 17f, new Color(0xf1 / 255f, 0xe7 / 255f, 0xd2 / 255f));
            CenterIcon(closeIcon);
            closeBtn.Button.onClick.AddListener(() => onClose?.Invoke());
        }

        private GameObject BuildMapDialog(Transform parent)
        {
            var dialog = DialogShell(parent, out var content, 650f);
            dialog.name = "MapDialog";
            DialogHeader(content, "GOLDEN ACRES", "Farm map", "Choose a landmark to travel there.", CloseDialogsAction);
            AddSpacer(content, 18f);

            var body = MakeRect(content, "Body");
            var ble = body.gameObject.AddComponent<LayoutElement>();
            ble.preferredHeight = 410f;
            var bhlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhlg.spacing = 17f;
            bhlg.childAlignment = TextAnchor.UpperLeft;
            bhlg.childControlWidth = false;
            bhlg.childControlHeight = false;
            bhlg.childForceExpandWidth = false;
            bhlg.childForceExpandHeight = false;

            // Large map.
            mapWrap = MakeRect(body, "LargeMap");
            var mle = mapWrap.gameObject.AddComponent<LayoutElement>();
            mle.preferredWidth = 410f;
            mle.preferredHeight = 410f;
            mle.minWidth = 410f;
            mle.minHeight = 410f;
            var mapBorder = MakeImage(mapWrap, RoundedSprite(10), new Color(1f, 0xe1 / 255f, 0xa7 / 255f, 0.42f));
            Stretch(mapBorder.rectTransform, 0f);
            var mapImg = MakeImage(mapWrap, Sprite.Create(mapArt.MapTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f)), Color.white);
            Stretch(mapImg.rectTransform, 1f);
            mapPlotImage = MakeImage(mapWrap, Sprite.Create(mapArt.PlotTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f)), Color.white);
            Stretch(mapPlotImage.rectTransform, 1f);

            mapArrow = MakeRect(mapWrap, "Arrow");
            mapArrow.anchorMin = new Vector2(0.5f, 0.5f);
            mapArrow.anchorMax = new Vector2(0.5f, 0.5f);
            mapArrow.pivot = new Vector2(0.5f, 0.5f);
            mapArrow.sizeDelta = new Vector2(140f, 140f);
            var mapArrowImg = mapArrow.gameObject.AddComponent<Image>();
            mapArrowImg.sprite = Sprite.Create(mapArt.ArrowTexture, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
            mapArrowImg.raycastTarget = false;

            // North marker.
            var northWrap = MakeRect(mapWrap, "North");
            northWrap.anchorMin = new Vector2(1f, 1f);
            northWrap.anchorMax = new Vector2(1f, 1f);
            northWrap.pivot = new Vector2(1f, 1f);
            northWrap.anchoredPosition = new Vector2(-11f, -9f);
            northWrap.sizeDelta = new Vector2(20f, 28f);
            var triangle = MakeImage(northWrap, Sprite.Create(MapTriangleTexture(), new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f)), Color.white);
            triangle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            triangle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            triangle.rectTransform.pivot = new Vector2(0.5f, 1f);
            triangle.rectTransform.sizeDelta = new Vector2(9f, 12f);
            var nText = MakeText(northWrap, dm, 9, new Color(1f, 0xeb / 255f, 0xbc / 255f), "N", TextAnchor.UpperCenter);
            nText.rectTransform.anchorMin = new Vector2(0f, 0f);
            nText.rectTransform.anchorMax = new Vector2(1f, 0.55f);
            nText.rectTransform.offsetMin = Vector2.zero;
            nText.rectTransform.offsetMax = Vector2.zero;

            // Pins over the map.
            var pinIds = new[]
            {
                GaLandmark.House, GaLandmark.Windmill, GaLandmark.Barn, GaLandmark.Silo, GaLandmark.Tractor,
                GaLandmark.Orchard, GaLandmark.Hay, GaLandmark.Trough, GaLandmark.Shed, GaLandmark.Wheat
            };
            foreach (var id in pinIds)
            {
                var info = GaData.Info(id);
                bool main = id == GaLandmark.House || id == GaLandmark.Windmill || id == GaLandmark.Barn || id == GaLandmark.Wheat;
                float size = main ? 13f : 11f;
                var pin = MakeRect(mapWrap, "Pin-" + id);
                pin.anchorMin = new Vector2(0f, 1f);
                pin.anchorMax = new Vector2(0f, 1f);
                pin.pivot = new Vector2(0.5f, 0.5f);
                pin.sizeDelta = new Vector2(size, size);
                float fx = (100f + info.X * 2.5f) / 200f;
                float fy = (100f + info.Z * 2.5f) / 200f;
                pin.anchoredPosition = new Vector2(fx * 408f, -fy * 408f);
                var pinBg = MakeImage(pin, circleSprite, new Color(0x3b / 255f, 0x31 / 255f, 0x22 / 255f), true);
                Stretch(pinBg.rectTransform, 0f);
                var pinRing = MakeImage(pin, ringSprite, new Color(0xef / 255f, 0xcf / 255f, 0x88 / 255f));
                Stretch(pinRing.rectTransform, 0f);
                var pinBtn = pin.gameObject.AddComponent<Button>();
                pinBtn.transition = Button.Transition.None;
                pinBtn.targetGraphic = pinBg;
                var captured = id;
                pinBtn.onClick.AddListener(() => OnVisitLandmark?.Invoke(captured));
                mapPins[id] = pinRing;
            }

            // Landmark list.
            var list = MakeRect(body, "LandmarkList");
            var lle = list.gameObject.AddComponent<LayoutElement>();
            lle.preferredWidth = 168f;
            lle.minWidth = 168f;
            var lvlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            lvlg.spacing = 4f;
            lvlg.childControlWidth = true;
            lvlg.childControlHeight = false;
            lvlg.childForceExpandWidth = true;
            lvlg.childForceExpandHeight = false;
            foreach (var info in GaData.Landmarks)
            {
                var rowBtn = LandmarkListRow(list, info);
                landmarkListLabels[info.Id] = rowBtn;
            }

            AddSpacer(content, 12f);
            // Legend.
            var legend = MakeRect(content, "Legend");
            var lgle = legend.gameObject.AddComponent<LayoutElement>();
            lgle.preferredHeight = 16f;
            var lghlg = legend.gameObject.AddComponent<HorizontalLayoutGroup>();
            lghlg.spacing = 7f;
            lghlg.childAlignment = TextAnchor.MiddleLeft;
            lghlg.childControlWidth = false;
            lghlg.childControlHeight = false;
            lghlg.childForceExpandWidth = false;
            lghlg.childForceExpandHeight = false;
            var legendArrow = MakeImage(legend, Sprite.Create(mapArt.ArrowTexture, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f)), Color.white);
            legendArrow.rectTransform.sizeDelta = new Vector2(12f, 12f);
            var lle2 = legendArrow.gameObject.AddComponent<LayoutElement>();
            lle2.preferredWidth = 12f;
            lle2.preferredHeight = 12f;
            var lt1 = MakeText(legend, dm, 11, Muted, "Your position");
            lt1.horizontalOverflow = HorizontalWrapMode.Overflow;
            var legendPin = MakeImage(legend, ringSprite, new Color(0xf4 / 255f, 0xca / 255f, 0x79 / 255f));
            legendPin.rectTransform.sizeDelta = new Vector2(9f, 9f);
            var lle3 = legendPin.gameObject.AddComponent<LayoutElement>();
            lle3.preferredWidth = 9f;
            lle3.preferredHeight = 9f;
            var lt2 = MakeText(legend, dm, 11, Muted, "Landmark");
            lt2.horizontalOverflow = HorizontalWrapMode.Overflow;
            return dialog;
        }

        private static Texture2D MapTriangleTexture()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float half = 0.5f * v;
                float a = (u > 0.5f - half && u < 0.5f + half) ? 1f : 0f;
                pixels[y * size + x] = new Color32(0xf5, 0xd9, 0x91, (byte)(a * 255f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private Text LandmarkListRow(Transform parent, GaLandmarkInfo info)
        {
            var row = MakeRect(parent, "LandmarkRow");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 30f;
            le.minHeight = 30f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 0, 0);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var bg = MakeImage(row, RoundedSprite(6), new Color(1f, 1f, 1f, 0f), true);
            Stretch(bg.rectTransform, 0f);
            var btn = row.gameObject.AddComponent<Button>();
            btn.transition = Button.Transition.None;
            btn.targetGraphic = bg;
            MakeIcon(row, IconFor(info.Id), 17f, Gold);
            var label = MakeText(row, dm, 12, new Color(0xf1 / 255f, 0xe6 / 255f, 0xd1 / 255f), info.Name);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var spacer = MakeRect(row, "Spacer");
            var sle = spacer.gameObject.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            sle.minWidth = 4f;
            MakeIcon(row, GaIcon.ChevronRight, 14f, new Color(0xca / 255f, 0xbe / 255f, 0xa6 / 255f));
            var captured = info.Id;
            btn.onClick.AddListener(() => OnVisitLandmark?.Invoke(captured));
            return label;
        }

        private GameObject BuildHelpDialog(Transform parent)
        {
            var dialog = DialogShell(parent, out var content, 405f);
            dialog.name = "HelpDialog";
            DialogHeader(content, "FIELD GUIDE", "Farm controls", "Take your time and look around the valley.", CloseDialogsAction);
            AddSpacer(content, 17f);

            HelpRow(content, GaIcon.Move, "Move around the farm", "W A S D");
            HelpRow(content, GaIcon.Mouse, "Look around", "Mouse");
            HelpRow(content, GaIcon.Pointer, "Interact with landmarks", "E / Click");
            HelpRow(content, GaIcon.Wheat, "Pull wheat ears one by one", "Hold E");
            HelpRow(content, GaIcon.Target, "Tool Shed workbench - upgrades and vehicles", "E at the shed");
            HelpRow(content, GaIcon.Wheat, "Gather wheat ears", "Aim + E");
            HelpRow(content, GaIcon.Compass, "Sprint", "Shift");
            HelpRow(content, GaIcon.ArrowUpRight, "Jump", "Space");
            HelpRow(content, GaIcon.Map, "Open farm map", "M");
            HelpRow(content, GaIcon.Camera, "Photo mode", "P");
            HelpRow(content, GaIcon.Reset, "Return to the yard", "R");

            helpReseedButton = new GameObject("HelpReseed", typeof(RectTransform));
            helpReseedButton.transform.SetParent(content, false);
            var hrt = (RectTransform)helpReseedButton.transform;
            var hle = hrt.gameObject.AddComponent<LayoutElement>();
            hle.preferredHeight = 20f;
            var hh = hrt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hh.spacing = 8f;
            hh.childAlignment = TextAnchor.MiddleLeft;
            hh.childControlWidth = false;
            hh.childControlHeight = false;
            hh.childForceExpandWidth = false;
            hh.childForceExpandHeight = false;
            MakeIcon(hrt, GaIcon.Wheat, 15f, Gold);
            var hrText = MakeText(hrt, dm, 12, Gold, "Reseed the field");
            hrText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var hrBtn = hrt.gameObject.AddComponent<Button>();
            hrBtn.transition = Button.Transition.None;
            var hrHit = MakeImage(hrt, RoundedSprite(6), new Color(1f, 1f, 1f, 0f), true);
            Stretch(hrHit.rectTransform, 0f);
            hrBtn.targetGraphic = hrHit;
            hrBtn.onClick.AddListener(() => OnReseed?.Invoke());
            helpReseedButton.SetActive(false);
            return dialog;
        }

        private GameObject BuildShopDialog(Transform parent)
        {
            var dialog = DialogShell(parent, out var content, 520f);
            dialog.name = "ShopDialog";
            DialogHeader(content, "WORKSHOP", "Farm workbench", "Spend your grain on upgrades and machinery.", CloseDialogsAction);
            AddSpacer(content, 8f);

            var balRow = MakeRect(content, "BalanceRow");
            var ble = balRow.gameObject.AddComponent<LayoutElement>();
            ble.preferredHeight = 22f;
            var blg = balRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            blg.spacing = 8f;
            blg.childAlignment = TextAnchor.MiddleLeft;
            blg.childControlWidth = false;
            blg.childControlHeight = false;
            blg.childForceExpandWidth = false;
            blg.childForceExpandHeight = false;
            MakeIcon(balRow, GaIcon.Wheat, 16f, Gold);
            shopBalance = MakeText(balRow, dm, 13, Gold, "0 grain");

            AddSpacer(content, 10f);
            ShopRow(content, "boots", GaIcon.Move, "Swift Boots");
            ShopRow(content, "arm", GaIcon.Pointer, "Strong Arms");
            ShopRow(content, "sickle", GaIcon.Wheat, "Wide Sickle");
            ShopRow(content, "basket", GaIcon.Boxes, "Grain Basket");
            ShopRow(content, "tractor", GaIcon.Tractor, "Tractor");
            ShopRow(content, "combine", GaIcon.Tractor, "Combine Harvester");
            return dialog;
        }

        private void ShopRow(RectTransform parent, string id, GaIcon icon, string title)
        {
            var row = MakeRect(parent, "ShopRow");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 58f;
            le.minHeight = 58f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            MakeIcon(row, icon, 24f, Gold);

            var col = MakeRect(row, "Col");
            var cle = col.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 210f;
            cle.minWidth = 0f;
            cle.flexibleWidth = 1f;
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var titleText = MakeText(col, dm, 14, Ink, title);
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tle = titleText.gameObject.AddComponent<LayoutElement>();
            tle.preferredHeight = 19f;
            tle.minHeight = 19f;
            tle.flexibleWidth = 1f;
            var sub = MakeText(col, dm, 11, new Color(0.78f, 0.74f, 0.66f), "");
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            var sle2 = sub.gameObject.AddComponent<LayoutElement>();
            sle2.preferredHeight = 16f;
            sle2.minHeight = 16f;
            sle2.flexibleWidth = 1f;

            var spacer = MakeRect(row, "Spacer");
            var sle = spacer.gameObject.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            sle.minWidth = 4f;

            var price = MakeText(row, dm, 13, Gold, "");
            price.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ple = price.gameObject.AddComponent<LayoutElement>();
            ple.preferredWidth = 52f;
            ple.minWidth = 52f;

            var btn = MakeGlassButton(row, 8, 92f, 32f);
            var btnText = MakeText(btn.Root.transform, dm, 12, Ink, "BUY", TextAnchor.MiddleCenter);
            Stretch(btnText.rectTransform, 0f);
            btnText.horizontalOverflow = HorizontalWrapMode.Wrap;
            string capturedId = id;
            btn.Button.onClick.AddListener(() => OnShopItem?.Invoke(capturedId));

            shopRows.Add(new ShopRowUi
            {
                Id = id,
                Price = price,
                Subtitle = sub,
                ButtonLabel = btnText,
                Button = btn.Button
            });
        }

        private void HelpRow(RectTransform parent, GaIcon icon, string label, string value)
        {
            var row = MakeRect(parent, "HelpRow");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 37f;
            le.minHeight = 37f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 9f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            MakeIcon(row, icon, 18f, Gold);
            var lt = MakeText(row, dm, 12, Ink, label);
            lt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var lle = lt.gameObject.AddComponent<LayoutElement>();
            lle.flexibleWidth = 1f;
            lle.minWidth = 0f;
            var spacer = MakeRect(row, "Spacer");
            var sle = spacer.gameObject.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            sle.minWidth = 4f;
            // Key chip.
            var chip = MakeRect(row, "Chip");
            var cle = chip.gameObject.AddComponent<LayoutElement>();
            cle.preferredHeight = 20f;
            cle.minHeight = 20f;
            var cFit = chip.gameObject.AddComponent<ContentSizeFitter>();
            cFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            cFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var cBorder = MakeImage(chip, RoundedSprite(4), new Color(0xeb / 255f, 0xd1 / 255f, 0x9b / 255f, 0.25f));
            Stretch(cBorder.rectTransform, 0f);
            var cBg = MakeImage(chip, RoundedSprite(3), new Color(0xff / 255f, 0xdb / 255f, 0x9d / 255f, 0.08f));
            Stretch(cBg.rectTransform, 1f);
            var ct = MakeText(chip, dm, 11, new Color(0xe6 / 255f, 0xd7 / 255f, 0xb6 / 255f), value, TextAnchor.MiddleCenter);
            ct.rectTransform.anchorMin = new Vector2(0f, 0f);
            ct.rectTransform.anchorMax = new Vector2(1f, 1f);
            ct.rectTransform.offsetMin = new Vector2(6f, 0f);
            ct.rectTransform.offsetMax = new Vector2(-6f, 0f);
            ct.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Divider line.
            var divider = MakeImage(row, RoundedSprite(1), new Color(0xf1 / 255f, 0xd5 / 255f, 0x9d / 255f, 0.10f));
            divider.rectTransform.anchorMin = new Vector2(0f, 0f);
            divider.rectTransform.anchorMax = new Vector2(1f, 0f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0f);
            divider.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        // ------------------------------------------------------------------
        // Layout (responsive, mirrors the CSS breakpoints)
        // ------------------------------------------------------------------

        private void Layout(bool force)
        {
            if (canvasRect == null) return;
            int sw = Screen.width;
            int sh = Screen.height;
            if (!force && sw == lastScreenW && sh == lastScreenH) return;
            lastScreenW = sw;
            lastScreenH = sh;

            float w = canvasRect.rect.width;
            float h = canvasRect.rect.height;
            float edge = Mathf.Clamp(0.0243f * w, 12f, 41f);
            if (sw <= 340) edge = 12f;
            else if (sw <= 690) edge = Mathf.Max(16f, edge);
            if (sh <= 530 && sw >= 691) edge = 15f;

            bool compact = sw <= 690;
            bool tiny = sw <= 480;

            // Brand.
            var brand = transform.Find("GameHud/Brand") as RectTransform;
            if (brand != null) brand.anchoredPosition = new Vector2(edge, -edge);

            // Heading.
            if (headingRoot != null)
            {
                headingRoot.SetActive(!compact);
                var hrt = headingRoot.GetComponent<RectTransform>();
                hrt.anchoredPosition = new Vector2(0f, -(edge + 1f));
                hrt.sizeDelta = new Vector2(compact ? 133f : 170f, 56f);
            }

            var objective = transform.Find("GameHud/Objective") as RectTransform;
            if (objective != null)
            {
                float objW = sw <= 480 ? 222f : sw <= 850 ? 233f : 253f;
                float objTop = sw <= 690 ? edge + 59f : (sh <= 530 && sw >= 691 ? edge + 62f : edge + 76f);
                objective.anchoredPosition = new Vector2(edge, -objTop);
                objective.sizeDelta = new Vector2(objW, objective.sizeDelta.y);
                progressTrackWidth = objW - 36f;
            }

            var tools = transform.Find("GameHud/TopTools") as RectTransform;
            if (tools != null) tools.anchoredPosition = new Vector2(-edge, -edge);
            if (fullscreenButton != null) fullscreenButton.SetActive(sw > 690);
            if (weatherTextBlock != null) weatherTextBlock.SetActive(sw > 480);
            if (weatherPill != null)
            {
                var le = weatherPill.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.preferredWidth = sw <= 480 ? 42f : 145f;
                    le.minWidth = sw <= 480 ? 42f : 145f;
                }
            }

            var guide = transform.Find("GameHud/ControlGuide") as RectTransform;
            if (guide != null)
            {
                guide.anchoredPosition = new Vector2(edge, edge);
                guide.sizeDelta = new Vector2(sw <= 850 ? 139f : 162f, guide.sizeDelta.y);
            }
            if (controlGuide != null) controlGuide.SetActive(!compact);
            if (controlGuideCompact != null)
            {
                controlGuideCompact.SetActive(compact);
                var crt = (RectTransform)controlGuideCompact.transform;
                crt.anchoredPosition = new Vector2(edge, edge + (sw <= 480 ? 58f : 68f));
            }

            var bottom = transform.Find("GameHud/BottomCenter") as RectTransform;
            if (bottom != null) bottom.anchoredPosition = new Vector2(0f, edge);

            var minimap = transform.Find("GameHud/MiniMap") as RectTransform;
            if (minimap != null)
            {
                minimap.anchoredPosition = new Vector2(-edge, -(edge + (sw <= 480 ? 74f : sw <= 690 ? 83f : 0f)));
                minimapSize = sw <= 480 ? 94f : sw <= 690 ? 106f : sw <= 850 ? 124f : (sh <= 530 && sw >= 691 ? 107f : 147f);
                if (minimapFrame != null)
                {
                    var le = minimapFrame.GetComponent<LayoutElement>();
                    if (le != null)
                    {
                        le.preferredWidth = minimapSize;
                        le.preferredHeight = minimapSize;
                        le.minWidth = minimapSize;
                        le.minHeight = minimapSize;
                    }
                    minimapArrow.sizeDelta = new Vector2(minimapSize * 0.34f, minimapSize * 0.34f);
                }
            }

            if (detailCard != null)
            {
                var drt = detailCard.GetComponent<RectTransform>();
                float detailW = sw <= 690 ? Mathf.Min(275f, w - 2f * edge) : 278f;
                drt.sizeDelta = new Vector2(detailW, drt.sizeDelta.y);
                if (sw <= 690)
                {
                    drt.anchorMin = new Vector2(0f, 0f);
                    drt.anchorMax = new Vector2(0f, 0f);
                    drt.pivot = new Vector2(0f, 0f);
                    drt.anchoredPosition = new Vector2(edge, edge + 117f);
                }
                else
                {
                    drt.anchorMin = new Vector2(1f, 0f);
                    drt.anchorMax = new Vector2(1f, 0f);
                    drt.pivot = new Vector2(1f, 0f);
                    float above = sh <= 530 ? 133f : 183f;
                    float mm = sw <= 850 ? 155f : above;
                    drt.anchoredPosition = new Vector2(-edge, edge + mm);
                }
            }

            if (toastRoot != null)
            {
                var trt = (RectTransform)toastRoot.transform;
                trt.anchoredPosition = new Vector2(0f, edge + 102f);
            }

            // Dialogs: clamp width to the canvas.
            if (mapDialog != null)
            {
                var drt = mapDialog.GetComponent<RectTransform>();
                drt.sizeDelta = new Vector2(Mathf.Min(650f, w - 32f), drt.sizeDelta.y);
            }
            if (helpDialog != null)
            {
                var drt = helpDialog.GetComponent<RectTransform>();
                drt.sizeDelta = new Vector2(Mathf.Min(405f, w - 32f), drt.sizeDelta.y);
            }
            if (shopDialog != null)
            {
                var drt = shopDialog.GetComponent<RectTransform>();
                drt.sizeDelta = new Vector2(Mathf.Min(520f, w - 32f), drt.sizeDelta.y);
            }

            UpdateProgressVisual();
        }

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        private static readonly string[] Winds = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private float lastHeading = -999f;

        public void SetHeading(float headingDeg)
        {
            if (headingCur == null) return;
            if (Mathf.Abs(Mathf.DeltaAngle(headingDeg, lastHeading)) < 0.01f && lastHeading > -900f) return;
            lastHeading = headingDeg;
            int degrees = Mathf.RoundToInt(headingDeg);
            degrees = ((degrees % 360) + 360) % 360;
            int index = Mathf.RoundToInt(degrees / 45f) % 8;
            headingPrev.text = Winds[(index + 7) % 8];
            headingCur.text = Winds[index];
            headingNext.text = Winds[(index + 1) % 8];
            headingDegText(degrees);
            if (headingNeedle != null)
            {
                float offset = Mathf.Sin(headingDeg * Mathf.Deg2Rad * 4f) * 11f;
                headingNeedle.anchoredPosition = new Vector2(offset, 0f);
            }
        }

        private void headingDegText(int degrees)
        {
            if (headingDeg != null) headingDeg.text = degrees.ToString("000") + "°";
        }

        private int progressCollected;
        private int progressGoal = 120;
        private bool progressComplete;

        /// <summary>Groups thousands with spaces, like Intl.NumberFormat('ru-RU').</summary>
        private static string FormatNumber(int value)
        {
            string digits = value.ToString();
            var sb = new System.Text.StringBuilder(digits.Length + digits.Length / 3);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return sb.ToString();
        }

        public void SetProgress(int collected, int goal, bool complete)
        {
            progressCollected = collected;
            progressGoal = Mathf.Max(1, goal);
            progressComplete = complete;
            UpdateProgressVisual();
        }

        private void UpdateProgressVisual()
        {
            if (objectiveCount != null)
                objectiveCount.text = FormatNumber(progressCollected) + " / " + FormatNumber(progressGoal);
            if (progressFill != null)
            {
                float f = Mathf.Clamp01(progressCollected / (float)progressGoal);
                progressFill.sizeDelta = new Vector2(Mathf.Max(2f, progressTrackWidth * f), 5f);
            }
            if (objectiveEyebrow != null)
                objectiveEyebrow.text = progressComplete ? "OBJECTIVE COMPLETE" : "CURRENT OBJECTIVE";
            if (objectiveTitle != null)
                objectiveTitle.text = progressComplete ? "Harvest complete" : "Harvest the wheat";
            if (objectiveCopy != null)
                objectiveCopy.text = progressComplete
                    ? "Every sheaf is safely stored in the silo."
                    : "Aim at golden heads, hold E, and pull them out one by one.";
            if (objectiveIconTarget != null) objectiveIconTarget.gameObject.SetActive(!progressComplete);
            if (objectiveIconCheck != null) objectiveIconCheck.gameObject.SetActive(progressComplete);
            if (reseedButton != null) reseedButton.SetActive(progressComplete);
            if (helpReseedButton != null) helpReseedButton.SetActive(progressCollected > 0);
        }

        public void SetHint(string text)
        {
            if (hintText != null) hintText.text = text;
        }

        public void SetPrompt(string text)
        {
            if (promptRoot == null) return;
            if (string.IsNullOrEmpty(text))
            {
                promptRoot.SetActive(false);
            }
            else
            {
                promptRoot.SetActive(true);
                promptText.text = text;
            }
        }

        public void SetCrosshair(bool visible, bool active)
        {
            if (crosshairRoot != null) crosshairRoot.SetActive(visible && !IsPhotoMode);
            if (crosshairRing != null)
                crosshairRing.color = active ? new Color(0xf7 / 255f, 0xd7 / 255f, 0x99 / 255f, 0.98f) : new Color(1f, 1f, 1f, 0.75f);
        }

        public void SetStarted()
        {
            if (startHint != null) startHint.SetActive(false);
        }

        public void SetSoundPressed(bool pressed)
        {
            if (soundIconOn != null) soundIconOn.gameObject.SetActive(pressed);
            if (soundIconOff != null) soundIconOff.gameObject.SetActive(!pressed);
            if (soundBg != null && pressed) soundBg.color = new Color(0x51 / 255f, 0x41 / 255f, 0x2b / 255f, 0.91f);
            else if (soundBg != null) soundBg.color = GlassCol;
        }

        public void SetFullscreenPressed(bool pressed)
        {
            if (fullscreenIconOn != null) fullscreenIconOn.gameObject.SetActive(pressed);
            if (fullscreenIconOff != null) fullscreenIconOff.gameObject.SetActive(!pressed);
            if (fullscreenBg != null && pressed) fullscreenBg.color = new Color(0x51 / 255f, 0x41 / 255f, 0x2b / 255f, 0.91f);
            else if (fullscreenBg != null) fullscreenBg.color = GlassCol;
        }

        public void ShowToast(string message, string detail, bool wheat)
        {
            if (toastRoot == null) return;
            toastRoot.SetActive(true);
            toastMessage.text = message;
            toastDetail.text = detail ?? "";
            toastDetail.gameObject.SetActive(!string.IsNullOrEmpty(detail));
            toastIconWheat.gameObject.SetActive(wheat);
            toastIconCheck.gameObject.SetActive(!wheat);
            toastDuration = !string.IsNullOrEmpty(detail) ? 3.85f : 2.53f;
            toastTimer = toastDuration;
            toastGroup.alpha = 1f;
        }

        public void SetMarker(GaLandmark id, Vector2 localPos, bool visible)
        {
            if (!markers.TryGetValue(id, out var marker)) return;
            marker.Root.SetActive(visible);
            if (visible)
            {
                var rt = (RectTransform)marker.Root.transform;
                rt.anchoredPosition = localPos;
            }
        }

        public void SetMarkerSelected(GaLandmark? id)
        {
            foreach (var pair in markers)
            {
                bool selected = id.HasValue && pair.Key == id.Value;
                pair.Value.FaceBg.color = pair.Key == GaLandmark.Wheat
                    ? new Color(0xef / 255f, 0xd1 / 255f, 0x8d / 255f, 0.94f)
                    : selected ? new Color(0x46 / 255f, 0x35 / 255f, 0x1c / 255f, 1f) : new Color(0x27 / 255f, 0x23 / 255f, 0x1b / 255f, 0.83f);
            }
        }

        public void ShowDetail(GaLandmarkInfo info, string actionLabel)
        {
            if (detailCard == null) return;
            detailId = info.Id;
            selectedLandmark = info.Id;
            detailIcon.sprite = icons[(int)IconFor(info.Id)];
            detailKind.text = info.Kind.ToUpperInvariant();
            detailTitle.text = info.Name;
            detailCopy.text = info.Description;
            detailActionLabel.text = actionLabel;
            detailCard.SetActive(true);
            HighlightLandmarkList();
        }

        public void HideDetail()
        {
            if (detailCard != null) detailCard.SetActive(false);
            detailId = null;
            selectedLandmark = null;
            HighlightLandmarkList();
        }

        public bool IsDetailVisibleFor(GaLandmark id) => detailId.HasValue && detailId.Value == id;

        private void HighlightLandmarkList()
        {
            foreach (var pair in landmarkListLabels)
            {
                bool active = selectedLandmark.HasValue && pair.Key == selectedLandmark.Value;
                pair.Value.color = active ? Gold : new Color(0xf1 / 255f, 0xe6 / 255f, 0xd1 / 255f);
            }
            foreach (var pair in mapPins)
            {
                bool active = selectedLandmark.HasValue && pair.Key == selectedLandmark.Value;
                pair.Value.color = active
                    ? new Color(0xf3 / 255f, 0xcc / 255f, 0x7f / 255f)
                    : new Color(0xef / 255f, 0xcf / 255f, 0x88 / 255f);
            }
        }

        public void UpdateMapView(float x, float z, float headingDeg)
        {
            float fx = (100f + x * 2.5f) / 200f;
            float fy = (100f + z * 2.5f) / 200f;
            if (minimapArrow != null)
            {
                Vector2 offset = new Vector2((fx - 0.5f) * minimapSize, (0.5f - fy) * minimapSize);
                float maxLen = minimapSize * 0.43f;
                if (offset.magnitude > maxLen) offset = offset.normalized * maxLen;
                minimapArrow.anchoredPosition = offset;
                minimapArrow.rotation = Quaternion.Euler(0f, 0f, -headingDeg);
            }
            if (mapArrow != null && mapWrap != null)
            {
                float w = mapWrap.rect.width;
                Vector2 offset = new Vector2((fx - 0.5f) * w, (0.5f - fy) * w);
                mapArrow.anchoredPosition = offset;
                mapArrow.rotation = Quaternion.Euler(0f, 0f, -headingDeg);
                float s = w * 0.34f;
                mapArrow.sizeDelta = new Vector2(s, s);
            }
        }

        public void RefreshPlots()
        {
            if (minimapPlot != null)
                minimapPlot.sprite = Sprite.Create(mapArt.PlotCircleTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f));
            if (mapPlotImage != null)
                mapPlotImage.sprite = Sprite.Create(mapArt.PlotTexture, new Rect(0, 0, 1024, 1024), new Vector2(0.5f, 0.5f));
        }

        public void OpenMapDialog()
        {
            if (mapDialog == null) return;
            mapDialog.SetActive(true);
            if (dimmer != null) dimmer.SetActive(true);
            HighlightLandmarkList();
        }

        public void OpenShopDialog()
        {
            if (shopDialog == null) return;
            shopDialog.SetActive(true);
            if (dimmer != null) dimmer.SetActive(true);
        }

        /// <summary>Updates balance + rows (entries in BuildShopDialog order).</summary>
        public void RefreshShop(int grain, List<ShopEntry> entries)
        {
            if (shopBalance != null) shopBalance.text = FormatNumber(grain) + " grain";
            for (int i = 0; i < shopRows.Count && i < entries.Count; i++)
            {
                var row = shopRows[i];
                var e = entries[i];
                row.Subtitle.text = e.Subtitle;
                row.Price.text = e.PriceText;
                row.ButtonLabel.text = e.ButtonText;
                row.Button.interactable = e.CanBuy;
            }
        }

        public void OpenHelpDialog()
        {
            if (helpDialog == null) return;
            helpDialog.SetActive(true);
            if (dimmer != null) dimmer.SetActive(true);
        }

        /// <summary>Void-returning wrapper for button listeners (UnityAction).</summary>
        public void CloseDialogsAction()
        {
            CloseDialogs();
        }

        public bool CloseDialogs()
        {
            bool any = IsDialogOpen;
            if (mapDialog != null) mapDialog.SetActive(false);
            if (helpDialog != null) helpDialog.SetActive(false);
            if (shopDialog != null) shopDialog.SetActive(false);
            if (dimmer != null) dimmer.SetActive(false);
            return any;
        }

        public void SetPhotoMode(bool on)
        {
            IsPhotoMode = on;
            if (gameHud != null) gameHud.SetActive(!on);
            if (photoHud != null) photoHud.SetActive(on);
            if (on && crosshairRoot != null) crosshairRoot.SetActive(false);
        }

        private void Update()
        {
            Layout(false);
            if (fadeGroup != null && fadeGroup.alpha > 0f)
            {
                fadeGroup.alpha = Mathf.Max(0f, fadeGroup.alpha - Time.deltaTime / 0.9f);
                if (fadeGroup.alpha <= 0f) fadeGroup.gameObject.SetActive(false);
            }
            if (toastRoot != null && toastRoot.activeSelf)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer < 0.3f && toastGroup != null)
                    toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.3f);
                if (toastTimer <= 0f)
                {
                    toastRoot.SetActive(false);
                    if (toastGroup != null) toastGroup.alpha = 0f;
                }
            }
        }
    }
}
