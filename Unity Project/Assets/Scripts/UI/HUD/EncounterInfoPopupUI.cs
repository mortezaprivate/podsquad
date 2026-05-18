using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EncounterInfoPopupUI : MonoBehaviour
{
    const string ExpandKeyLabel = "Q";

    [Header("Timing")]
    public float fadeInDuration = 0.18f;
    public float fadeOutDuration = 0.45f;
    public float expandDuration = 0.18f;

    [Header("Layout")]
    public Vector2 collapsedSize = new Vector2(360f, 48f);
    public Vector2 expandedSize = new Vector2(360f, 380f);
    public Vector2 anchoredPosition = new Vector2(-72f, 44f);

    CanvasGroup canvasGroup;
    RectTransform panelRect;
    GameObject bodyGO;
    TextMeshProUGUI titleTMP;
    TextMeshProUGUI bodyTMP;

    string currentEncounterID;
    bool isShowing;
    bool isExpanded;
    Coroutine fadeRoutine;
    Coroutine resizeRoutine;

    Sprite panelSprite;
    Sprite keySprite;
    Sprite warningSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindFirstObjectByType<EncounterInfoPopupUI>() != null)
            return;

        var go = new GameObject("_EncounterInfoPopupUI");
        DontDestroyOnLoad(go);
        go.AddComponent<EncounterInfoPopupUI>();
    }

    void Awake()
    {
        BuildUI();
        HideInstant();
    }

    void OnEnable()
    {
        EventBus.Subscribe<EncounterEnteredEvent>(OnEncounterEntered);
        EventBus.Subscribe<EncounterExitedEvent>(OnEncounterExited);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<EncounterEnteredEvent>(OnEncounterEntered);
        EventBus.Unsubscribe<EncounterExitedEvent>(OnEncounterExited);
    }

    void Update()
    {
        if (!isShowing)
            return;

        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (!isExpanded)
                Expand();
            else
                Collapse();
            return;
        }
    }

    void OnEncounterEntered(EncounterEnteredEvent evt)
    {
        currentEncounterID = evt.encounterID;
        titleTMP.text = string.IsNullOrWhiteSpace(evt.displayName) ? "Encounter" : evt.displayName;
        bodyTMP.text = BuildBodyText(evt);

        isExpanded = false;
        isShowing = true;

        bodyGO.SetActive(false);
        SetPanelSize(collapsedSize);
        FadeTo(1f, fadeInDuration);
    }

    void OnEncounterExited(EncounterExitedEvent evt)
    {
        if (evt.encounterID == currentEncounterID)
            Hide();
    }

    string BuildBodyText(EncounterEnteredEvent evt)
    {
        string fact = string.IsNullOrWhiteSpace(evt.educationalFact)
            ? evt.description
            : evt.educationalFact;

        if (string.IsNullOrWhiteSpace(fact))
            fact = "This encounter can affect whale movement and behaviour.";

        if (!string.IsNullOrWhiteSpace(evt.dataSource))
            fact += "\n\nSource: " + evt.dataSource;

        return fact;
    }

    void Expand()
    {
        isExpanded = true;
        bodyGO.SetActive(true);
        ResizeTo(expandedSize);
        FadeTo(1f, fadeInDuration);
    }

    void Collapse()
    {
        isExpanded = false;
        bodyGO.SetActive(false);
        ResizeTo(collapsedSize);
        FadeTo(1f, fadeInDuration);
    }

    void Hide()
    {
        if (!isShowing)
            return;

        isShowing = false;
        isExpanded = false;
        FadeTo(0f, fadeOutDuration);
    }

    void HideInstant()
    {
        isShowing = false;
        isExpanded = false;
        canvasGroup.alpha = 0f;
        bodyGO.SetActive(false);
        SetPanelSize(collapsedSize);
    }

    void FadeTo(float target, float duration)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target, duration));
    }

    IEnumerator FadeRoutine(float target, float duration)
    {
        float start = canvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }

        canvasGroup.alpha = target;

        if (target <= 0f)
        {
            bodyGO.SetActive(false);
            SetPanelSize(collapsedSize);
        }
    }

    void ResizeTo(Vector2 target)
    {
        if (resizeRoutine != null)
            StopCoroutine(resizeRoutine);
        resizeRoutine = StartCoroutine(ResizeRoutine(target));
    }

    IEnumerator ResizeRoutine(Vector2 target)
    {
        Vector2 start = panelRect.sizeDelta;
        float t = 0f;

        while (t < expandDuration)
        {
            t += Time.deltaTime;
            SetPanelSize(Vector2.Lerp(start, target, Mathf.Clamp01(t / expandDuration)));
            yield return null;
        }

        SetPanelSize(target);
    }

    void SetPanelSize(Vector2 size)
    {
        panelRect.sizeDelta = size;
    }

    void BuildUI()
    {
        panelSprite = CreateRoundedSprite(48, 48, 7f, Color.white);
        keySprite = CreateRoundedSprite(40, 28, 6f, Color.white);
        warningSprite = CreateWarningTriangleSprite(64);

        var canvasGO = new GameObject("_EncounterInfoCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 215;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        var panelGO = new GameObject("EncounterInfoPanel", typeof(RectTransform));
        panelGO.transform.SetParent(canvasGO.transform, false);
        panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0.5f);
        panelRect.anchorMax = new Vector2(1f, 0.5f);
        panelRect.pivot = new Vector2(1f, 0.5f);
        panelRect.anchoredPosition = anchoredPosition;

        var panelImage = panelGO.AddComponent<Image>();
        panelImage.sprite = panelSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.82f, 0.82f, 0.82f, 0.94f);
        panelImage.raycastTarget = false;

        BuildHeader(panelGO.transform);
        BuildBody(panelGO.transform);
    }

    void BuildHeader(Transform parent)
    {
        var headerGO = new GameObject("Header", typeof(RectTransform));
        headerGO.transform.SetParent(parent, false);
        var headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -8f);
        headerRect.sizeDelta = new Vector2(-18f, 40f);

        var iconGO = new GameObject("WarningIcon", typeof(RectTransform));
        iconGO.transform.SetParent(headerGO.transform, false);
        var iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(8f, 0f);
        iconRect.sizeDelta = new Vector2(34f, 34f);
        var iconImage = iconGO.AddComponent<Image>();
        iconImage.sprite = warningSprite;
        iconImage.raycastTarget = false;

        var markGO = new GameObject("WarningMark", typeof(RectTransform));
        markGO.transform.SetParent(iconGO.transform, false);
        var markRect = markGO.GetComponent<RectTransform>();
        markRect.anchorMin = Vector2.zero;
        markRect.anchorMax = Vector2.one;
        markRect.offsetMin = Vector2.zero;
        markRect.offsetMax = Vector2.zero;
        var markTMP = markGO.AddComponent<TextMeshProUGUI>();
        markTMP.text = "!";
        markTMP.fontSize = 24f;
        markTMP.fontStyle = FontStyles.Bold;
        markTMP.alignment = TextAlignmentOptions.Center;
        markTMP.color = Color.black;
        markTMP.raycastTarget = false;

        var titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(headerGO.transform, false);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(54f, 0f);
        titleRect.offsetMax = new Vector2(-84f, 0f);
        titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.fontSize = 27f;
        titleTMP.color = Color.black;
        titleTMP.alignment = TextAlignmentOptions.MidlineLeft;
        titleTMP.textWrappingMode = TextWrappingModes.NoWrap;
        titleTMP.overflowMode = TextOverflowModes.Ellipsis;
        titleTMP.raycastTarget = false;

        BuildPromptKey(headerGO.transform);
    }

    void BuildPromptKey(Transform parent)
    {
        var keyOuter = new GameObject("PromptKeyOuter", typeof(RectTransform));
        keyOuter.transform.SetParent(parent, false);
        var outerRect = keyOuter.GetComponent<RectTransform>();
        outerRect.anchorMin = new Vector2(1f, 0.5f);
        outerRect.anchorMax = new Vector2(1f, 0.5f);
        outerRect.pivot = new Vector2(1f, 0.5f);
        outerRect.anchoredPosition = new Vector2(-2f, 0f);
        outerRect.sizeDelta = new Vector2(86f, 42f);
        var outerImage = keyOuter.AddComponent<Image>();
        outerImage.sprite = panelSprite;
        outerImage.type = Image.Type.Sliced;
        outerImage.color = new Color(0.68f, 0.68f, 0.68f, 0.85f);
        outerImage.raycastTarget = false;

        var keyInner = new GameObject("PromptKey", typeof(RectTransform));
        keyInner.transform.SetParent(keyOuter.transform, false);
        var innerRect = keyInner.GetComponent<RectTransform>();
        innerRect.anchorMin = new Vector2(0.5f, 0.5f);
        innerRect.anchorMax = new Vector2(0.5f, 0.5f);
        innerRect.pivot = new Vector2(0.5f, 0.5f);
        innerRect.anchoredPosition = Vector2.zero;
        innerRect.sizeDelta = new Vector2(42f, 30f);
        var innerImage = keyInner.AddComponent<Image>();
        innerImage.sprite = keySprite;
        innerImage.type = Image.Type.Sliced;
        innerImage.color = new Color(0.88f, 0.84f, 0.97f, 1f);
        innerImage.raycastTarget = false;

        var keyTextGO = new GameObject("PromptKeyText", typeof(RectTransform));
        keyTextGO.transform.SetParent(keyInner.transform, false);
        var textRect = keyTextGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var keyTMP = keyTextGO.AddComponent<TextMeshProUGUI>();
        keyTMP.text = ExpandKeyLabel;
        keyTMP.fontSize = 14f;
        keyTMP.color = new Color(0.13f, 0.12f, 0.22f, 1f);
        keyTMP.alignment = TextAlignmentOptions.Center;
        keyTMP.raycastTarget = false;
    }

    void BuildBody(Transform parent)
    {
        bodyGO = new GameObject("Body", typeof(RectTransform));
        bodyGO.transform.SetParent(parent, false);
        var bodyRect = bodyGO.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(15f, 15f);
        bodyRect.offsetMax = new Vector2(-15f, -72f);

        var bodyBg = bodyGO.AddComponent<Image>();
        bodyBg.sprite = panelSprite;
        bodyBg.type = Image.Type.Sliced;
        bodyBg.color = new Color(0.96f, 0.96f, 0.96f, 0.98f);
        bodyBg.raycastTarget = false;

        var textGO = new GameObject("BodyText", typeof(RectTransform));
        textGO.transform.SetParent(bodyGO.transform, false);
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(26f, 22f);
        textRect.offsetMax = new Vector2(-24f, -22f);

        bodyTMP = textGO.AddComponent<TextMeshProUGUI>();
        bodyTMP.fontSize = 24f;
        bodyTMP.color = Color.black;
        bodyTMP.alignment = TextAlignmentOptions.TopLeft;
        bodyTMP.textWrappingMode = TextWrappingModes.Normal;
        bodyTMP.overflowMode = TextOverflowModes.Ellipsis;
        bodyTMP.raycastTarget = false;
    }

    Sprite CreateRoundedSprite(int width, int height, float radius, Color color)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "_EncounterRoundedRect";
        texture.wrapMode = TextureWrapMode.Clamp;

        float r = Mathf.Max(0f, radius);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(r - x, x - (width - 1 - r), 0f);
                float dy = Mathf.Max(r - y, y - (height - 1 - r), 0f);
                float alpha = dx * dx + dy * dy <= r * r ? 1f : 0f;
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
    }

    Sprite CreateWarningTriangleSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "_EncounterWarningTriangle";
        texture.wrapMode = TextureWrapMode.Clamp;

        Vector2 a = new Vector2(size * 0.5f, size * 0.92f);
        Vector2 b = new Vector2(size * 0.08f, size * 0.12f);
        Vector2 c = new Vector2(size * 0.92f, size * 0.12f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool inside = IsInsideTriangle(p, a, b, c);
                texture.SetPixel(x, y, inside ? new Color(1f, 0.82f, 0.03f, 1f) : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    bool IsInsideTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float s1 = c.y - a.y;
        float s2 = c.x - a.x;
        float s3 = b.y - a.y;
        float s4 = p.y - a.y;
        float w1 = (a.x * s1 + s4 * s2 - p.x * s1) / (s3 * s2 - (b.x - a.x) * s1);
        float w2 = (s4 - w1 * s3) / s1;
        return w1 >= 0f && w2 >= 0f && (w1 + w2) <= 1f;
    }
}
