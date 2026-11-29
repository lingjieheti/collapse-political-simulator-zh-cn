using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class PlayerGainMenu
{
    private const string CanvasName = "PlayerGainCanvas";
    private const float MinRate = 1f;
    private const float MaxRate = 1000f;
    private static InputField rateField;
    private static Font fallbackFont;

    internal static void Attach(GameSelectController controller)
    {
        if (controller == null || GameObject.Find(CanvasName) != null) return;
        Camera camera = Camera.main;
        if (camera == null) camera = UnityEngine.Object.FindObjectOfType(typeof(Camera)) as Camera;
        EnsureEventSystem(controller.gameObject.scene);

        GameObject root = CreateRect(CanvasName, null);
        root.SetActive(false);
        MoveToScene(root, controller.gameObject.scene);
        var canvas = (Canvas)root.AddComponent(typeof(Canvas));
        canvas.renderMode = camera == null ? RenderMode.ScreenSpaceOverlay : RenderMode.ScreenSpaceCamera;
        if (camera != null)
        {
            canvas.worldCamera = camera;
            canvas.planeDistance = Mathf.Max(1f, camera.nearClipPlane + 0.25f);
        }
        canvas.sortingOrder = 50;
        var scaler = (CanvasScaler)root.AddComponent(typeof(CanvasScaler));
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent(typeof(GraphicRaycaster));

        var frame = CreateRect("PlayerGainPanel", root.transform);
        PlacePanel((RectTransform)frame.transform, controller, camera);
        AddImage(frame, new Color(0.45f, 0.27f, 0.28f, 0.98f), false);
        var body = CreateRect("Background", frame.transform);
        Stretch((RectTransform)body.transform, 0f, 0f, 1f, 1f);
        ((RectTransform)body.transform).offsetMin = new Vector2(1f, 1f);
        ((RectTransform)body.transform).offsetMax = new Vector2(-1f, -1f);
        AddImage(body, new Color(0.16f, 0.10f, 0.12f, 0.96f), false);

        bool chinese = IsChinese();
        bool russian = !chinese && LanguageManager.inst != null && (int)LanguageManager.inst.language == 30;
        Font font = GetFont(controller, chinese);
        AddToggle(body.transform, font, chinese ? "玩家收益增益" : russian ? "Бонус игрока" : "Player gain boost");
        AddLabel("RateLabel", body.transform, font, chinese ? "倍数" : russian ? "Множ." : "Rate",
            TextAnchor.MiddleRight, 0.57f, 0.13f, 0.69f, 0.87f, 20);
        AddRateField(body.transform, font);
        AddLabel("MultiplierSign", body.transform, font, "×",
            TextAnchor.MiddleLeft, 0.941f, 0.13f, 0.985f, 0.87f, 23);
        root.SetActive(true);
    }

    private static void EnsureEventSystem(Scene scene)
    {
        var system = EventSystem.current;
        if (system == null)
            system = UnityEngine.Object.FindObjectOfType(typeof(EventSystem)) as EventSystem;
        if (system == null)
        {
            var systemObject = new GameObject("PlayerGainEventSystem");
            MoveToScene(systemObject, scene);
            system = (EventSystem)systemObject.AddComponent(typeof(EventSystem));
        }
        if (system.GetComponent(typeof(BaseInputModule)) == null)
            system.gameObject.AddComponent(typeof(StandaloneInputModule));
    }

    private static void MoveToScene(GameObject item, Scene scene)
    {
        if (scene.IsValid() && item.scene != scene)
            SceneManager.MoveGameObjectToScene(item, scene);
    }

    private static void PlacePanel(RectTransform panel, GameSelectController controller, Camera camera)
    {
        if (camera != null && controller.ach_button != null)
        {
            var collider = controller.ach_button.GetComponent(typeof(BoxCollider2D)) as BoxCollider2D;
            if (collider != null)
            {
                Bounds bounds = collider.bounds;
                Vector3 top = camera.WorldToViewportPoint(
                    new Vector3(bounds.min.x, bounds.min.y - 0.12f, bounds.center.z));
                Vector3 lower = camera.WorldToViewportPoint(
                    new Vector3(bounds.max.x, bounds.min.y - 0.92f, bounds.center.z));
                float width = lower.x - top.x;
                // SizeScript can run after the controller and will normalize horizontal positions.
                if (width > 0.305f && width < 0.335f && top.x > 0.02f && lower.x < 0.40f && top.y > lower.y)
                {
                    Stretch(panel, top.x, lower.y, lower.x, top.y);
                    return;
                }
            }
        }
        Stretch(panel, 0.052f, 0.158f, 0.371f, 0.238f);
    }

    private static void AddToggle(Transform parent, Font font, string title)
    {
        var item = CreateRect("PlayerGainToggle", parent);
        Stretch((RectTransform)item.transform, 0.04f, 0.13f, 0.56f, 0.87f);
        AddImage(item, new Color(0f, 0f, 0f, 0.01f), true);
        var box = CreateRect("Checkbox", item.transform);
        var boxRect = (RectTransform)box.transform;
        boxRect.anchorMin = boxRect.anchorMax = new Vector2(0f, 0.5f);
        boxRect.pivot = new Vector2(0f, 0.5f);
        boxRect.anchoredPosition = Vector2.zero;
        boxRect.sizeDelta = new Vector2(24f, 24f);
        var background = AddImage(box, new Color(0.42f, 0.25f, 0.26f, 1f), false);
        var check = CreateRect("Checked", box.transform);
        Stretch((RectTransform)check.transform, 0.18f, 0.18f, 0.82f, 0.82f);
        var mark = AddImage(check, new Color(0.87f, 0.72f, 0.44f, 1f), false);
        var label = AddLabel("ToggleLabel", item.transform, font, title,
            TextAnchor.MiddleLeft, 0f, 0f, 1f, 1f, 21);
        label.rectTransform.offsetMin = new Vector2(34f, 0f);

        var toggle = (Toggle)item.AddComponent(typeof(Toggle));
        toggle.targetGraphic = background;
        toggle.graphic = mark;
        toggle.SetIsOnWithoutNotify(PlayerGainSettings.Enabled);
        toggle.onValueChanged.AddListener(new UnityAction<bool>(ToggleChanged));
    }

    private static void ToggleChanged(bool enabled)
    {
        PlayerGainSettings.SetEnabled(enabled);
    }

    private static void AddRateField(Transform parent, Font font)
    {
        var item = CreateRect("PlayerGainMultiplier", parent);
        Stretch((RectTransform)item.transform, 0.704f, 0.22f, 0.927f, 0.78f);
        var background = AddImage(item, new Color(0.26f, 0.17f, 0.18f, 1f), true);
        Text text = AddLabel("Value", item.transform, font, "", TextAnchor.MiddleCenter,
            0.05f, 0.01f, 0.95f, 0.99f, 22);
        text.supportRichText = false;
        Text hint = AddLabel("Range", item.transform, font, "1–1000", TextAnchor.MiddleCenter,
            0.05f, 0.01f, 0.95f, 0.99f, 18);
        hint.color = new Color(0.78f, 0.65f, 0.62f, 1f);

        rateField = (InputField)item.AddComponent(typeof(InputField));
        rateField.targetGraphic = background;
        rateField.textComponent = text;
        rateField.placeholder = hint;
        rateField.contentType = InputField.ContentType.Custom;
        rateField.lineType = InputField.LineType.SingleLine;
        rateField.characterLimit = 8;
        rateField.SetTextWithoutNotify(FormatRate(PlayerGainSettings.Multiplier));
        rateField.onValueChanged.AddListener(new UnityAction<string>(RateChanged));
        rateField.onEndEdit.AddListener(new UnityAction<string>(RateEditEnded));
    }

    private static void RateChanged(string raw)
    {
        if (rateField == null) return;
        string draft = NumericDraft(raw);
        if (!String.Equals(draft, raw, StringComparison.Ordinal))
            rateField.SetTextWithoutNotify(draft);

        float value;
        bool valid = Single.TryParse(draft, NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value) && value >= MinRate && value <= MaxRate;
        rateField.textComponent.color = valid ? NormalText() : new Color(1f, 0.59f, 0.54f, 1f);
        // Persist valid changes on input, including immediately before the native Start button.
        if (valid && value != PlayerGainSettings.Multiplier)
            PlayerGainSettings.SetMultiplier(value);
    }

    private static void RateEditEnded(string raw)
    {
        if (rateField == null) return;
        RateChanged(raw);
        rateField.SetTextWithoutNotify(FormatRate(PlayerGainSettings.Multiplier));
        rateField.textComponent.color = NormalText();
    }

    private static string NumericDraft(string value)
    {
        if (String.IsNullOrEmpty(value)) return "";
        char[] filtered = new char[value.Length];
        int length = 0;
        int fraction = -1;
        foreach (char c in value)
        {
            if (c == '.' || c == ',')
            {
                if (fraction >= 0) continue;
                filtered[length++] = '.';
                fraction = 0;
            }
            else if (c >= '0' && c <= '9' && fraction < 2)
            {
                filtered[length++] = c;
                if (fraction >= 0) fraction++;
            }
        }
        return new string(filtered, 0, length);
    }

    private static string FormatRate(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static Font GetFont(GameSelectController controller, bool chinese)
    {
        Font native = controller.scenario_desc != null ? controller.scenario_desc.font : null;
        if (native != null && (!chinese || native.HasCharacter('玩') && native.HasCharacter('益')))
            return native;
        if (chinese)
        {
            if (fallbackFont == null)
                fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei" }, 22);
            if (fallbackFont != null) return fallbackFont;
        }
        return Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf") as Font;
    }

    private static bool IsChinese()
    {
        var manager = LanguageManager.inst;
        if (manager == null || manager.gui_text == null || manager.gui_text.Length == 0 ||
            manager.gui_text[0] == null) return false;
        foreach (char c in manager.gui_text[0])
            if (c >= '\u3400' && c <= '\u9fff') return true;
        return false;
    }

    private static Text AddLabel(string name, Transform parent, Font font, string value, TextAnchor anchor,
        float xMin, float yMin, float xMax, float yMax, int size)
    {
        var item = CreateRect(name, parent);
        Stretch((RectTransform)item.transform, xMin, yMin, xMax, yMax);
        var text = (Text)item.AddComponent(typeof(Text));
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = NormalText();
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static Color NormalText()
    {
        return new Color(0.97f, 0.89f, 0.78f, 1f);
    }

    private static Image AddImage(GameObject item, Color color, bool hits)
    {
        var image = (Image)item.AddComponent(typeof(Image));
        image.color = color;
        image.raycastTarget = hits;
        return image;
    }

    private static GameObject CreateRect(string name, Transform parent)
    {
        var item = new GameObject(name, typeof(RectTransform));
        if (parent != null) item.transform.SetParent(parent, false);
        return item;
    }

    private static void Stretch(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
