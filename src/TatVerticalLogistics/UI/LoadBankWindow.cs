using System;
using TatVerticalLogistics.Machine;
using UnityEngine;
using UnityEngine.UI;

namespace TatVerticalLogistics.UI
{
    /// <summary>
    /// Standalone uGUI window created entirely from code. It deliberately does not reuse an
    /// assembler window, whose recipe/item slots could expose unrelated production actions.
    /// </summary>
    public sealed class LoadBankWindow
    {
        private GameObject root;
        private Text title;
        private Text targetText;
        private Text actualText;
        private Text hintText;
        private Slider slider;
        private InputField powerInput;
        private PlanetFactory factory;
        private int entityId;
        private bool suppress;
        private float lastRefresh;
        private bool visible;
        private Font gameFont;

        public void OpenForEntity(PlanetFactory factory, int entityId, bool ifCreated)
        {
            if (!LoadBankController.IsLoad(factory, entityId)) return;
            this.factory = factory;
            this.entityId = entityId;
            EnsureCreated();
            visible = true;
            root.SetActive(true);
            Refresh(true);
        }

        public void Close()
        {
            visible = false;
            if (root != null) root.SetActive(false);
            factory = null;
            entityId = 0;
        }

        public void DestroyWindow()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
        }

        public void UnityUpdate()
        {
            if (!visible || root == null || !root.activeSelf) return;
            if (Time.unscaledTime - lastRefresh > 0.12f) Refresh(false);
        }

        private void EnsureCreated()
        {
            if (root != null) return;
            var canvas = FindMainCanvas();
            if (canvas == null) return;
            try
            {
                var assembler = UIRoot.instance?.uiGame?.assemblerWindow;
                if (assembler != null && assembler.titleText != null) gameFont = assembler.titleText.font;
            }
            catch { }
            if (gameFont == null)
            {
                try
                {
                    var anyText = UnityEngine.Object.FindObjectOfType<Text>();
                    if (anyText != null) gameFont = anyText.font;
                }
                catch { }
            }
            if (gameFont == null) gameFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            root = new GameObject("TVL_LoadBankWindow", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(500, 310);
            rt.anchoredPosition = new Vector2(260, 40);
            var image = root.GetComponent<Image>();
            image.color = new Color(0.055f, 0.071f, 0.078f, 0.97f);
            image.raycastTarget = true;

            var border = root.AddComponent<Outline>();
            border.effectColor = new Color(0.12f, 0.65f, 0.76f, 0.8f);
            border.effectDistance = new Vector2(2, -2);

            title = MakeText("Title", "VERTICAL LOAD BANK / 垂直负载", 22, new Vector2(24, -20), new Vector2(452, 34), TextAnchor.MiddleLeft);
            title.color = new Color(0.66f, 0.95f, 1f);
            MakeButton("Close", "×", new Vector2(446, -20), new Vector2(32, 30), Close);

            targetText = MakeText("Target", "Target: 1.00 MW", 21, new Vector2(24, -70), new Vector2(452, 32), TextAnchor.MiddleLeft);
            actualText = MakeText("Actual", "Grid: --", 18, new Vector2(24, -108), new Vector2(452, 28), TextAnchor.MiddleLeft);
            actualText.color = new Color(0.68f, 0.78f, 0.8f);

            slider = MakeSlider(new Vector2(24, -150), new Vector2(350, 32));
            slider.onValueChanged.AddListener(OnSlider);
            powerInput = MakeInput(new Vector2(386, -154), new Vector2(88, 36));
            powerInput.onEndEdit.AddListener(OnManualInput);

            MakeButton("Min", "0", new Vector2(24, -202), new Vector2(64, 34), () => SetWatts(0));
            MakeButton("60W", "60 W", new Vector2(96, -202), new Vector2(76, 34), () => SetWatts(60));
            MakeButton("1MW", "1 MW", new Vector2(180, -202), new Vector2(86, 34), () => SetWatts(1_000_000));
            MakeButton("1GW", "1 GW", new Vector2(274, -202), new Vector2(86, 34), () => SetWatts(1_000_000_000));
            MakeButton("Max", "MAX", new Vector2(368, -202), new Vector2(106, 34), () => SetWatts(Plugin.Config.MaxPowerWatts.Value));

            hintText = MakeText("Hint", "Log scale · +/- fine tune · Enter W/kW/MW/GW/TW", 15, new Vector2(24, -254), new Vector2(452, 38), TextAnchor.UpperLeft);
            hintText.color = new Color(0.55f, 0.66f, 0.69f);

            var drag = root.AddComponent<WindowDrag>();
            drag.target = rt;
            drag.dragArea = new Rect(rt.rect.xMin, rt.rect.yMax - 58f, rt.rect.width, 58f);
            root.SetActive(false);
            ApplyScale();
        }

        private Canvas FindMainCanvas()
        {
            try
            {
                if (UIRoot.instance != null && UIRoot.instance.uiGame != null)
                    return UIRoot.instance.uiGame.GetComponentInParent<Canvas>();
            }
            catch { }
            var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>();
            Canvas best = null;
            foreach (var c in canvases)
            {
                if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                if (best == null || c.sortingOrder > best.sortingOrder) best = c;
            }
            return best;
        }

        private void Refresh(bool force)
        {
            if (!LoadBankController.IsLoad(factory, entityId))
            {
                Close();
                return;
            }
            lastRefresh = Time.unscaledTime;
            long watts = LoadBankController.TargetWatts(factory, entityId);
            float ratio = LoadBankController.SupplyRatio(factory, entityId, out long required, out float networkRatio);
            long actual = LoadBankController.ActualWatts(required, ratio);
            targetText.text = "目标 / Target: " + PowerMath.FormatWatts(watts) + "   (" + PowerMath.FormatJoulesPerTick(PowerMath.WattsToJoulesPerTick(watts)) + ")";
            actualText.text = "实际 / Demand: " + PowerMath.FormatWatts(actual) +
                              "   电网满足率 / Supply: " + (networkRatio * 100f).ToString("0.0") + "%";
            if (powerInput != null && !powerInput.isFocused) powerInput.text = watts.ToString();
            if (!suppress && slider != null)
            {
                suppress = true;
                slider.value = (float)PowerMath.LogPosition(watts, Plugin.Config.MinPowerWatts.Value, Plugin.Config.MaxPowerWatts.Value);
                suppress = false;
            }
            ApplyScale();
        }

        private void OnSlider(float value)
        {
            if (suppress) return;
            long watts = PowerMath.FromLogPosition(value, Plugin.Config.MinPowerWatts.Value, Plugin.Config.MaxPowerWatts.Value);
            SetWatts(watts, false);
        }

        private void OnManualInput(string text)
        {
            if (TryParsePower(text, out long watts)) SetWatts(watts);
            else if (factory != null) powerInput.text = LoadBankController.TargetWatts(factory, entityId).ToString();
        }

        public static bool TryParsePower(string text, out long watts)
        {
            watts = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().Replace(" ", "").Replace(",", "").ToLowerInvariant();
            double multiplier = 1;
            if (text.EndsWith("tw")) { multiplier = 1e12; text = text.Substring(0, text.Length - 2); }
            else if (text.EndsWith("gw")) { multiplier = 1e9; text = text.Substring(0, text.Length - 2); }
            else if (text.EndsWith("mw")) { multiplier = 1e6; text = text.Substring(0, text.Length - 2); }
            else if (text.EndsWith("kw")) { multiplier = 1e3; text = text.Substring(0, text.Length - 2); }
            else if (text.EndsWith("w")) { text = text.Substring(0, text.Length - 1); }
            if (!double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value) || value < 0) return false;
            if (value * multiplier > long.MaxValue) watts = PowerMath.HardMaxWatts;
            else watts = (long)Math.Round(value * multiplier, MidpointRounding.AwayFromZero);
            return true;
        }

        private void SetWatts(long watts, bool updateField = true)
        {
            if (!LoadBankController.IsLoad(factory, entityId)) return;
            watts = PowerMath.ClampWatts(watts, 0, Plugin.Config.MaxPowerWatts.Value);
            Plugin.Power.Set(factory.planet.id, entityId, watts);
            LoadBankController.Apply(factory, entityId);
            if (updateField && powerInput != null) powerInput.text = watts.ToString();
            Refresh(true);
        }

        private void ApplyScale()
        {
            if (root != null) root.transform.localScale = Vector3.one * Mathf.Clamp(Plugin.Config.UiScale.Value, 0.75f, 2f);
        }

        private Text MakeText(string name, string content, int size, Vector2 pos, Vector2 sizeDelta, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y); rt.sizeDelta = sizeDelta;
            var text = go.GetComponent<Text>();
            text.font = gameFont != null ? gameFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size; text.text = content; text.alignment = anchor;
            text.color = Color.white; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Button MakeButton(string name, string label, Vector2 pos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y); rt.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = new Color(0.13f, 0.22f, 0.25f, 1f);
            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(0.45f, 0.85f, 0.95f, 1f);
            colors.pressedColor = new Color(0.15f, 0.55f, 0.65f, 1f); button.colors = colors;
            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 17; text.text = label; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white;
            button.onClick.AddListener(() => onClick());
            return button;
        }

        private Slider MakeSlider(Vector2 pos, Vector2 size)
        {
            var go = new GameObject("PowerSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y); rt.sizeDelta = size;
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            Stretch(bg.GetComponent<RectTransform>()); bg.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.05f, 1f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fa = (RectTransform)fillArea.transform; fa.anchorMin = new Vector2(0, 0.25f); fa.anchorMax = new Vector2(1, 0.75f); fa.offsetMin = new Vector2(8, 0); fa.offsetMax = new Vector2(-8, 0);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>()); fill.GetComponent<Image>().color = new Color(0.1f, 0.72f, 0.86f, 1f);
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var ha = (RectTransform)handleArea.transform; ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = new Vector2(8, 0); ha.offsetMax = new Vector2(-8, 0);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hrt = handle.GetComponent<RectTransform>(); hrt.sizeDelta = new Vector2(22, 32);
            handle.GetComponent<Image>().color = new Color(0.72f, 0.96f, 1f, 1f);
            var s = go.GetComponent<Slider>(); s.fillRect = fill.GetComponent<RectTransform>(); s.handleRect = hrt;
            s.targetGraphic = handle.GetComponent<Image>(); s.minValue = 0; s.maxValue = 1; s.wholeNumbers = false; s.value = 0.5f;
            return s;
        }

        private InputField MakeInput(Vector2 pos, Vector2 size)
        {
            var go = new GameObject("WattsInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y); rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.025f, 0.04f, 0.045f, 1f);
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.GetComponent<RectTransform>(); Stretch(trt); trt.offsetMin = new Vector2(6, 2); trt.offsetMax = new Vector2(-6, -2);
            var text = textGo.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); text.fontSize = 15;
            text.alignment = TextAnchor.MiddleRight; text.color = Color.white; text.supportRichText = false;
            var input = go.GetComponent<InputField>(); input.textComponent = text; input.contentType = InputField.ContentType.Standard;
            return input;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private sealed class WindowDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerUpHandler
        {
            public RectTransform target;
            public Rect dragArea;
            private Vector2 offset;
            private bool dragging;
            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
            {
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(target, eventData.position, eventData.pressEventCamera, out local)) return;
                if (!dragArea.Contains(local)) return;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(target.parent as RectTransform,
                    eventData.position, eventData.pressEventCamera, out local)) return;
                dragging = true;
                offset = target.anchoredPosition - local;
            }
            public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
            {
                if (!dragging) return;
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(target.parent as RectTransform,
                    eventData.position, eventData.pressEventCamera, out local))
                    target.anchoredPosition = local + offset;
            }
            public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => dragging = false;
        }
    }
}
