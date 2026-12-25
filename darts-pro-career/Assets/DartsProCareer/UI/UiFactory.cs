using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DartsProCareer
{
    public static class UiFactory
    {
        public static readonly Color Background = new Color(0.008f,0.006f,0.012f,0.97f);
        public static readonly Color Card = new Color(0.012f,0.010f,0.018f,0.94f);
        public static readonly Color CardLight = new Color(0.055f,0.018f,0.028f,0.96f);
        public static readonly Color Gold = new Color(0.98f,0.70f,0.14f);
        public static readonly Color GoldLight = new Color(1f,0.85f,0.40f);
        public static readonly Color Accent = new Color(0.78f,0.62f,0.28f);
        public static readonly Color TextColor = new Color(0.96f,0.98f,1f);
        public static readonly Color Muted = new Color(0.72f,0.70f,0.66f);
        public static readonly Color Green = new Color(0.16f,0.90f,0.55f);
        public static readonly Color Red = new Color(0.85f,0.05f,0.10f);
        public static readonly Color Crimson = new Color(0.72f,0.03f,0.08f);
        static Sprite roundedSprite;
        public static Sprite Rounded
        {
            get
            {
                if (roundedSprite != null) return roundedSprite;
                const int size = 64, radius = 18;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    float shade = 0.92f + 0.08f * (y / (float)size);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
                tex.Apply();
                roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius));
                return roundedSprite;
            }
        }
        static Sprite circleSprite;
        public static Sprite Circle
        {
            get
            {
                if (circleSprite != null) return circleSprite;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size/2f, size/2f)) / (size/2f);
                    float alpha = Mathf.Clamp01((1f - d) * size / 2f);
                    float shade = 0.85f + 0.15f * (y / (float)size);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
                tex.Apply();
                circleSprite = Sprite.Create(tex, new Rect(0,0,size,size), new Vector2(0.5f,0.5f), 100f);
                return circleSprite;
            }
        }
        static Sprite heroSprite;
        // Procedural full-screen arena backdrop: dark hall, spotlight cones, big board.
        public static Sprite HeroBackground
        {
            get
            {
                if (heroSprite != null) return heroSprite;
                // Menu arena art ships as base64 text so it can travel
                // through text-only repository pushes.
                var artText = Resources.Load<TextAsset>("Textures/MenuBackgroundB64");
                if (artText != null)
                {
                    var art = new Texture2D(2, 2, TextureFormat.RGB24, false);
                    // ImageConversion module is not referenced by default
                    // assemblies here, so call LoadImage via reflection.
                    var loadImage = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
                        ?.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) });
                    bool loaded = loadImage != null && (bool)loadImage.Invoke(null,
                        new object[] { art, Convert.FromBase64String(artText.text) });
                    if (loaded)
                    {
                        art.wrapMode = TextureWrapMode.Clamp;
                        heroSprite = Sprite.Create(art, new Rect(0,0,art.width,art.height),
                            new Vector2(0.5f,0.5f), 100f);
                        return heroSprite;
                    }
                }
                const int w = 512, h = 1024;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var boardC = new Vector2(w * 0.78f, h * 0.80f);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)h;
                    var col = Color.Lerp(new Color(0.01f,0.01f,0.03f), new Color(0.05f,0.07f,0.14f), v);
                    // spotlight cones from top corners toward board
                    float coneL = Mathf.Clamp01(1f - Mathf.Abs(x - Mathf.Lerp(40f, boardC.x, v)) / (30f + 130f*(1f-v)));
                    float coneR = Mathf.Clamp01(1f - Mathf.Abs(x - Mathf.Lerp(w-40f, boardC.x, v)) / (30f + 130f*(1f-v)));
                    col += new Color(0.30f,0.24f,0.10f) * Mathf.Max(coneL, coneR) * v;
                    // crowd dots in lower third
                    if (v < 0.30f && ((x*7 + y*13) % 29) == 0) col += new Color(0.10f,0.09f,0.08f);
                    // big dartboard top-right
                    float d = Vector2.Distance(new Vector2(x,y), boardC);
                    if (d < 150f)
                    {
                        float ang = Mathf.Atan2(y-boardC.y, x-boardC.x);
                        int sector = Mathf.FloorToInt((ang + Mathf.PI) / (Mathf.PI*2f) * 20f);
                        bool black = sector % 2 == 0;
                        if (d < 12f) col = new Color(0.85f,0.10f,0.12f);
                        else if (d < 26f) col = new Color(0.05f,0.55f,0.25f);
                        else if (d > 128f && d < 142f) col = black ? new Color(0.85f,0.10f,0.12f) : new Color(0.05f,0.55f,0.25f);
                        else if (d > 74f && d < 88f) col = black ? new Color(0.85f,0.10f,0.12f) : new Color(0.05f,0.55f,0.25f);
                        else if (d > 142f) col = new Color(0.02f,0.02f,0.02f);
                        else col = black ? new Color(0.05f,0.05f,0.06f) : new Color(0.92f,0.85f,0.68f);
                        col *= 0.55f + 0.45f * v;
                    }
                    // gold floor line
                    if (Mathf.Abs(y - h*0.30f) < 2f) col = new Color(0.98f,0.70f,0.14f);
                    tex.SetPixel(x, y, col);
                }
                tex.Apply();
                heroSprite = Sprite.Create(tex, new Rect(0,0,w,h), new Vector2(0.5f,0.5f), 100f);
                return heroSprite;
            }
        }
        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return font;
            }
        }

        public static RectTransform Rect(GameObject go, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
            return rect;
        }
        public static Image Panel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Rect(go,parent,anchorMin,anchorMax,offsetMin,offsetMax);
            var image = go.GetComponent<Image>(); image.color = color;
            image.sprite = Rounded; image.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.98f, 0.70f, 0.14f, 0.55f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return image;
        }
        public static Text Label(string name, Transform parent, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent,false);
            var label = go.GetComponent<Text>();
            label.font = Font; label.text = text; label.fontSize = size; label.color = color;
            label.alignment = anchor; label.fontStyle = style;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }
        public static Button Button(string name, Transform parent, string text, Color background, Color foreground, Action onClick, int fontSize = 20)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent,false);
            var image = go.GetComponent<Image>(); image.color = background;
            image.sprite = Rounded; image.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.98f, 0.70f, 0.14f, 0.80f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.18f);
            colors.disabledColor = new Color(background.r,background.g,background.b,0.35f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            var label = Label("Text",go.transform,text,fontSize,foreground,TextAnchor.MiddleCenter,FontStyle.Bold);
            Rect(label.gameObject,go.transform,Vector2.zero,Vector2.one,new Vector2(8,4),new Vector2(-8,-4));
            return button;
        }
        public static void SetRect(Component component, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = component.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }
        public static GameObject VerticalGroup(string name, Transform parent, float spacing = 12f, int padding = 16)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            go.transform.SetParent(parent,false);
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding,padding,padding,padding);
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = go.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }
        public static LayoutElement Layout(Component component, float preferredHeight = -1, float flexibleWidth = -1)
        {
            var layout = component.gameObject.GetComponent<LayoutElement>() ?? component.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight > 0) layout.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0) layout.flexibleWidth = flexibleWidth;
            return layout;
        }
    }

    // Keeps a full-screen UI root inside the display safe area (notch /
    // punch-hole camera / gesture bar on modern Android phones).
    public class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rect;
        Rect lastSafeArea;
        Vector2Int lastScreen;
        void Awake() { rect = transform as RectTransform; Apply(); }
        void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                lastScreen.x != Screen.width || lastScreen.y != Screen.height)
                Apply();
        }
        void Apply()
        {
            if (rect == null || Screen.width <= 0 || Screen.height <= 0) return;
            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            Vector2 min = lastSafeArea.position;
            Vector2 max = lastSafeArea.position + lastSafeArea.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Vector2 Value { get; private set; }
        public RectTransform knob;
        public float radius = 62f;
        public float deadZone = 0.05f;
        int pointerId = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerId = eventData.pointerId;
            OnDrag(eventData);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId) return;
            RectTransform rect = transform as RectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,eventData.position,eventData.pressEventCamera,out Vector2 local)) return;
            Vector2 clamped = Vector2.ClampMagnitude(local, radius);
            Vector2 raw = clamped / radius;
            float magnitude = raw.magnitude;
            Value = magnitude < deadZone ? Vector2.zero : raw.normalized * ((magnitude - deadZone) / (1f - deadZone));
            if (knob != null) knob.anchoredPosition = clamped;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId) return;
            Reset();
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            // Keep tracking while dragging outside the base (IDrag still
            // fires); only a cancel/up resets. Exit alone must not stick.
        }
        void OnDisable() => Reset();
        public void Reset()
        {
            pointerId = int.MinValue; Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }
    }

    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onDown, onUp;
        bool held;
        int pointerId = int.MinValue;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (held) return;
            held = true; pointerId = eventData.pointerId; onDown?.Invoke();
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == pointerId) Release();
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            // Sliding off the button must not throw: only lifting the
            // finger releases the dart.
        }
        void OnDisable() => Release();
        void Release()
        {
            if (!held) return;
            held = false; pointerId = int.MinValue; onUp?.Invoke();
        }
    }
}
