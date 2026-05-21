using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Builds and controls the encounter popup that appears when the whale enters an encounter zone.
public class EncounterInfoPopupUI : MonoBehaviour
{
    const string ExpandKeyLabel = "Q";
    const string ExpandActionLabel = "DETAILS";
    const string CollapseActionLabel = "CLOSE";

    [Header("Timing")]
    public float fadeInDuration = 0.18f;
    public float fadeOutDuration = 0.45f;
    public float expandDuration = 0.18f;

    [Header("Layout")]
    public Vector2 collapsedSize = new Vector2(460f, 64f);
    public Vector2 expandedSize = new Vector2(460f, 350f);
    public Vector2 anchoredPosition = new Vector2(-48f, -100f);

    [Tooltip("Caps expanded popup copy so event facts stay close to the Whale Watchers text length.")]
    public int maxBodyCharacters = 340;

    [Tooltip("Caps citation length before it is appended to the popup.")]
    public int maxSourceCharacters = 80;

    [Header("Trigger Settings (Optional)")]
    [Tooltip("If true, this component will act as a trigger zone itself. Requires a Trigger Collider.")]
    public bool isTriggerZone = false;

    [Tooltip("Optional. If empty, uses GameManager.playerWhale, Player tag, then WhaleMovement.")]
    public GameObject playerWhaleOverride;

    [Header("Popup Content (Trigger Mode)")]
    public string displayName = "Encounter";

    [TextArea(2, 4)]
    public string description;

    [TextArea(3, 8)]
    public string educationalFact;

    [Tooltip("Citation or URL shown in the popup details.")]
    [TextArea(2, 5)]
    public string dataSource;

    CanvasGroup canvasGroup;
    RectTransform panelRect;
    GameObject bodyGO;
    TextMeshProUGUI titleTMP;
    TextMeshProUGUI bodyTMP;
    TextMeshProUGUI keyActionTMP;

    string currentEncounterID;
    bool isShowing;
    bool isExpanded;
    Coroutine fadeRoutine;
    Coroutine resizeRoutine;

    Sprite panelSprite;
    Sprite keySprite;
    Sprite warningSprite;

    GameObject resolvedPlayerWhale;
    int playerOverlapCount;
    bool playerInside;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // If the scene does not already have a normal popup UI, create one automatically.
        var instances = FindObjectsByType<EncounterInfoPopupUI>(FindObjectsSortMode.None);
        foreach (var inst in instances)
        {
            if (!inst.isTriggerZone)
                return;
        }

        var go = new GameObject("_EncounterInfoPopupUI");
        DontDestroyOnLoad(go);
        go.AddComponent<EncounterInfoPopupUI>();
    }

    void Awake()
    {
        BuildUI();
        HideInstant();
    }

    void Start()
    {
        if (isTriggerZone)
        {
            // Trigger mode lets this same component act like a zone as well as a UI.
            resolvedPlayerWhale = ResolvePlayerWhale();
            EnsureTriggerCollider();

            // Unity needs one Rigidbody in a trigger pair, so add a safe kinematic one if missing.
            if (resolvedPlayerWhale != null)
            {
                var rb = resolvedPlayerWhale.GetComponent<Rigidbody>();
                if (rb == null)
                {
                    rb = resolvedPlayerWhale.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }
            }
        }
    }

    void OnEnable()
    {
        if (!isTriggerZone)
        {
            EventBus.Subscribe<EncounterEnteredEvent>(OnEncounterEntered);
            EventBus.Subscribe<EncounterExitedEvent>(OnEncounterExited);
        }
    }

    void OnDisable()
    {
        if (!isTriggerZone)
        {
            EventBus.Unsubscribe<EncounterEnteredEvent>(OnEncounterEntered);
            EventBus.Unsubscribe<EncounterExitedEvent>(OnEncounterExited);
        }
    }

    void Update()
    {
        if (!isShowing)
            return;

        // Q toggles the full details view while the popup is visible.
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (!isExpanded)
                Expand();
            else
                Collapse();
            return;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!isTriggerZone) return;
        if (!IsPlayerWhale(other.gameObject)) return;

        // The player may have child colliders, so count overlaps to avoid hiding too early.
        playerOverlapCount++;
        if (playerInside) return;

        playerInside = true;
        ShowPopup();
    }

    void OnTriggerExit(Collider other)
    {
        if (!isTriggerZone) return;
        if (!IsPlayerWhale(other.gameObject)) return;

        playerOverlapCount = Mathf.Max(0, playerOverlapCount - 1);
        if (playerOverlapCount > 0) return;

        playerInside = false;
        Hide();
    }

    void EnsureTriggerCollider()
    {
        var col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
        else
        {
            Debug.LogWarning($"[EncounterInfoPopupUI] '{gameObject.name}' is set to Trigger Zone mode but has no Collider component!");
        }
    }

    GameObject ResolvePlayerWhale()
    {
        // Look in the usual project places so designers do not always need to wire this manually.
        if (playerWhaleOverride != null) return playerWhaleOverride;
        if (GameManager.Instance != null && GameManager.Instance.playerWhale != null) return GameManager.Instance.playerWhale;
        var tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null) return tagged;
        var movement = FindFirstObjectByType<WhaleMovement>();
        return movement != null ? movement.gameObject : null;
    }

    bool IsPlayerWhale(GameObject obj)
    {
        if (resolvedPlayerWhale == null)
            resolvedPlayerWhale = ResolvePlayerWhale();

        if (resolvedPlayerWhale == null)
            return false;

        return obj == resolvedPlayerWhale
            || obj.transform.parent?.gameObject == resolvedPlayerWhale
            || obj.transform.root.gameObject == resolvedPlayerWhale;
    }

    void OnEncounterEntered(EncounterEnteredEvent evt)
    {
        // Event data is copied into TMP fields, then the collapsed card fades in.
        currentEncounterID = evt.encounterID;
        titleTMP.text = string.IsNullOrWhiteSpace(evt.displayName) ? "Encounter" : evt.displayName;
        bodyTMP.text = BuildBodyText(evt);
        SetPromptAction(ExpandActionLabel);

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

    void ShowPopup()
    {
        titleTMP.text = string.IsNullOrWhiteSpace(displayName) ? "Encounter" : displayName;
        bodyTMP.text = BuildBodyText(displayName, description, educationalFact, dataSource);
        SetPromptAction(ExpandActionLabel);

        isExpanded = false;
        isShowing = true;

        bodyGO.SetActive(false);
        SetPanelSize(collapsedSize);
        FadeTo(1f, fadeInDuration);
    }

    string BuildBodyText(string name, string desc, string fact, string src)
    {
        // Escape text before putting it into rich text, otherwise a '<' could break the label.
        string escapedDesc = EscapeRichText(desc);
        string escapedFact = EscapeRichText(string.IsNullOrWhiteSpace(fact) ? desc : fact);

        if (string.IsNullOrWhiteSpace(escapedFact))
            escapedFact = "This encounter can affect whale movement and behaviour.";

        string text = escapedFact;

        if (!string.IsNullOrWhiteSpace(escapedDesc) && escapedDesc != escapedFact)
            text = escapedDesc + "\n\n" + escapedFact;

        text = LimitText(text, maxBodyCharacters);

        if (!string.IsNullOrWhiteSpace(src))
        {
            // The source is kept shorter so the popup stays readable in the expanded box.
            string sourceText = LimitText(EscapeRichText(src), maxSourceCharacters);
            text += "\n\n<size=16><color=#B6C5C9>Source: ";
            text += sourceText;
            text += "</color></size>";
        }

        return text;
    }

    string BuildBodyText(EncounterEnteredEvent evt)
    {
        return BuildBodyText(evt.displayName, evt.description, evt.educationalFact, evt.dataSource);
    }

    void Expand()
    {
        // Expanded mode reveals the body text and grows the card.
        isExpanded = true;
        bodyGO.SetActive(true);
        SetPromptAction(CollapseActionLabel);
        ResizeTo(expandedSize);
        FadeTo(1f, fadeInDuration);
    }

    void Collapse()
    {
        isExpanded = false;
        bodyGO.SetActive(false);
        SetPromptAction(ExpandActionLabel);
        ResizeTo(collapsedSize);
        FadeTo(1f, fadeInDuration);
    }

    void Hide()
    {
        if (!isShowing)
            return;

        // Fade out instead of disabling immediately so the UI feels less abrupt.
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

    void SetPromptAction(string action)
    {
        if (keyActionTMP != null)
            keyActionTMP.text = action;
    }

    string EscapeRichText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }

    string LimitText(string value, int maxCharacters)
    {
        if (string.IsNullOrWhiteSpace(value) || maxCharacters <= 0 || value.Length <= maxCharacters)
            return value;

        // Prefer cutting on a space so we do not chop words in half.
        int end = Mathf.Clamp(maxCharacters - 1, 0, value.Length);
        while (end > 0 && !char.IsWhiteSpace(value[end - 1]))
            end--;

        if (end < maxCharacters * 0.65f)
            end = Mathf.Clamp(maxCharacters - 1, 0, value.Length);

        return value.Substring(0, end).TrimEnd() + "...";
    }

    void BuildUI()
    {
        // This UI is created in code so the popup works even without a prefab in the scene.
        panelSprite = CreateRoundedSprite(48, 48, 7f, Color.white);
        keySprite = CreateRoundedSprite(40, 30, 6f, Color.white);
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
        panelImage.color = new Color(0.045f, 0.072f, 0.084f, 0.94f);
        panelImage.raycastTarget = false;

        var panelOutline = panelGO.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.74f, 0.94f, 1f, 0.18f);
        panelOutline.effectDistance = new Vector2(1f, -1f);

        BuildHeader(panelGO.transform);
        BuildBody(panelGO.transform);
    }

    void BuildHeader(Transform parent)
    {
        // Header contains the warning icon, encounter title, and Q key prompt.
        var headerGO = new GameObject("Header", typeof(RectTransform));
        headerGO.transform.SetParent(parent, false);
        var headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -8f);
        headerRect.sizeDelta = new Vector2(-20f, 48f);

        var iconGO = new GameObject("WarningIcon", typeof(RectTransform));
        iconGO.transform.SetParent(headerGO.transform, false);
        var iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(10f, 0f);
        iconRect.sizeDelta = new Vector2(32f, 32f);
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
        markTMP.fontSize = 22f;
        markTMP.fontStyle = FontStyles.Bold;
        markTMP.alignment = TextAlignmentOptions.Center;
        markTMP.color = new Color(0.05f, 0.055f, 0.06f, 1f);
        markTMP.raycastTarget = false;

        var titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(headerGO.transform, false);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(56f, 0f);
        titleRect.offsetMax = new Vector2(-148f, 0f);
        titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.fontSize = 25f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.color = new Color(0.92f, 0.98f, 1f, 1f);
        titleTMP.alignment = TextAlignmentOptions.MidlineLeft;
        titleTMP.textWrappingMode = TextWrappingModes.NoWrap;
        titleTMP.overflowMode = TextOverflowModes.Ellipsis;
        titleTMP.raycastTarget = false;

        BuildPromptKey(headerGO.transform);

        var dividerGO = new GameObject("HeaderDivider", typeof(RectTransform));
        dividerGO.transform.SetParent(headerGO.transform, false);
        var dividerRect = dividerGO.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0f, 0f);
        dividerRect.anchorMax = new Vector2(1f, 0f);
        dividerRect.pivot = new Vector2(0.5f, 0f);
        dividerRect.offsetMin = new Vector2(8f, -1f);
        dividerRect.offsetMax = new Vector2(-8f, 1f);
        var dividerImage = dividerGO.AddComponent<Image>();
        dividerImage.color = new Color(1f, 1f, 1f, 0.1f);
        dividerImage.raycastTarget = false;
    }

    void BuildPromptKey(Transform parent)
    {
        // Builds the small "Q DETAILS/CLOSE" pill in the header.
        var keyOuter = new GameObject("PromptKeyOuter", typeof(RectTransform));
        keyOuter.transform.SetParent(parent, false);
        var outerRect = keyOuter.GetComponent<RectTransform>();
        outerRect.anchorMin = new Vector2(1f, 0.5f);
        outerRect.anchorMax = new Vector2(1f, 0.5f);
        outerRect.pivot = new Vector2(1f, 0.5f);
        outerRect.anchoredPosition = new Vector2(-4f, 0f);
        outerRect.sizeDelta = new Vector2(134f, 40f);
        var outerImage = keyOuter.AddComponent<Image>();
        outerImage.sprite = panelSprite;
        outerImage.type = Image.Type.Sliced;
        outerImage.color = new Color(1f, 1f, 1f, 0.08f);
        outerImage.raycastTarget = false;

        var keyInner = new GameObject("PromptKey", typeof(RectTransform));
        keyInner.transform.SetParent(keyOuter.transform, false);
        var innerRect = keyInner.GetComponent<RectTransform>();
        innerRect.anchorMin = new Vector2(0f, 0.5f);
        innerRect.anchorMax = new Vector2(0f, 0.5f);
        innerRect.pivot = new Vector2(0f, 0.5f);
        innerRect.anchoredPosition = new Vector2(8f, 0f);
        innerRect.sizeDelta = new Vector2(40f, 28f);
        var innerImage = keyInner.AddComponent<Image>();
        innerImage.sprite = keySprite;
        innerImage.type = Image.Type.Sliced;
        innerImage.color = new Color(0.93f, 0.82f, 0.32f, 1f);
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
        keyTMP.fontSize = 17f;
        keyTMP.fontStyle = FontStyles.Bold;
        keyTMP.characterSpacing = 2f;
        keyTMP.color = new Color(0.05f, 0.055f, 0.06f, 1f);
        keyTMP.alignment = TextAlignmentOptions.Center;
        keyTMP.raycastTarget = false;

        var actionGO = new GameObject("PromptAction", typeof(RectTransform));
        actionGO.transform.SetParent(keyOuter.transform, false);
        var actionRect = actionGO.GetComponent<RectTransform>();
        actionRect.anchorMin = new Vector2(0f, 0f);
        actionRect.anchorMax = new Vector2(1f, 1f);
        actionRect.offsetMin = new Vector2(58f, 0f);
        actionRect.offsetMax = new Vector2(-10f, 0f);
        keyActionTMP = actionGO.AddComponent<TextMeshProUGUI>();
        keyActionTMP.text = ExpandActionLabel;
        keyActionTMP.fontSize = 12f;
        keyActionTMP.fontStyle = FontStyles.Bold;
        keyActionTMP.characterSpacing = 6f;
        keyActionTMP.color = new Color(0.74f, 0.86f, 0.9f, 1f);
        keyActionTMP.alignment = TextAlignmentOptions.MidlineLeft;
        keyActionTMP.textWrappingMode = TextWrappingModes.NoWrap;
        keyActionTMP.overflowMode = TextOverflowModes.Ellipsis;
        keyActionTMP.raycastTarget = false;
    }

    void BuildBody(Transform parent)
    {
        // Body starts hidden and is only enabled in expanded mode.
        bodyGO = new GameObject("Body", typeof(RectTransform));
        bodyGO.transform.SetParent(parent, false);
        var bodyRect = bodyGO.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(18f, 18f);
        bodyRect.offsetMax = new Vector2(-18f, -76f);

        var bodyBg = bodyGO.AddComponent<Image>();
        bodyBg.sprite = panelSprite;
        bodyBg.type = Image.Type.Sliced;
        bodyBg.color = new Color(1f, 1f, 1f, 0.075f);
        bodyBg.raycastTarget = false;

        var textGO = new GameObject("BodyText", typeof(RectTransform));
        textGO.transform.SetParent(bodyGO.transform, false);
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(22f, 20f);
        textRect.offsetMax = new Vector2(-22f, -20f);

        bodyTMP = textGO.AddComponent<TextMeshProUGUI>();
        bodyTMP.fontSize = 18f;
        bodyTMP.enableAutoSizing = true;
        bodyTMP.fontSizeMin = 15f;
        bodyTMP.fontSizeMax = 18f;
        bodyTMP.lineSpacing = 5f;
        bodyTMP.color = new Color(0.89f, 0.96f, 0.98f, 1f);
        bodyTMP.alignment = TextAlignmentOptions.TopLeft;
        bodyTMP.textWrappingMode = TextWrappingModes.Normal;
        bodyTMP.overflowMode = TextOverflowModes.Ellipsis;
        bodyTMP.richText = true;
        bodyTMP.raycastTarget = false;
    }

    Sprite CreateRoundedSprite(int width, int height, float radius, Color color)
    {
        // Draw a tiny rounded rectangle texture, then use it as a sliced UI sprite.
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
        // Draw a simple warning triangle in pixels so we do not need an imported icon.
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
        // Barycentric-style check: if both weights fit inside the triangle, the pixel is filled.
        float s1 = c.y - a.y;
        float s2 = c.x - a.x;
        float s3 = b.y - a.y;
        float s4 = p.y - a.y;
        float w1 = (a.x * s1 + s4 * s2 - p.x * s1) / (s3 * s2 - (b.x - a.x) * s1);
        float w2 = (s4 - w1 * s3) / s1;
        return w1 >= 0f && w2 >= 0f && (w1 + w2) <= 1f;
    }
}
