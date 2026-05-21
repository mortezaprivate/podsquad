/* shows a biome title card when the player enters a new region */
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BiomeTitleUI : MonoBehaviour
{
    [Header("Animation Timing")]
    public float fadeInDuration  = 0.8f;
    public float holdDuration    = 2.5f;
    public float fadeOutDuration = 1.2f;

    [Header("Appearance")]
    public float titleFontSize = 96f;
    public float titleLetterSpacing = 18f;
    public Color titleColor = Color.white;

    // references built on run
    Canvas       canvas;
    CanvasGroup  canvasGroup;
    TextMeshProUGUI titleTMP;
    Coroutine    activeRoutine;

    void Awake()
    {
        BuildUI();
        // start transparent so nothing shows until a region changes
        canvasGroup.alpha = 0f;
    }

    void OnEnable()
    {
        // listen for region changes so we can pop a title card
        RegionManager.OnRegionChanged += OnRegionChanged;
        Debug.Log("[BiomeTitleUI] Subscribed to RegionManager.OnRegionChanged");
    }

    void OnDisable()
    {
        RegionManager.OnRegionChanged -= OnRegionChanged;
    }

    void OnRegionChanged(RegionDefinition region)
    {
        Debug.Log($"[BiomeTitleUI] OnRegionChanged fired! region={(region != null ? region.displayName : "NULL")}");
        if (region == null) return;

        // skip showing titles if not playing
        if (GameManager.Instance != null && GameManager.Instance.state != GameState.Playing)
            return;

        ShowTitle(region.displayName);
    }

    // start title card
    public void ShowTitle(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        // if a card is playing, kill and start fresh
        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        titleTMP.text = text.ToUpper();
        activeRoutine = StartCoroutine(AnimateCard());
    }

    IEnumerator AnimateCard()
    {
        // fade in with curve
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            float normalised = Mathf.Clamp01(t / fadeInDuration);
            canvasGroup.alpha = EaseOutCubic(normalised);
            yield return null;
        }
        canvasGroup.alpha = 1f;

        // hold the title on screen for a moment
        yield return new WaitForSeconds(holdDuration);

        // fade out 
        t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            float normalised = Mathf.Clamp01(t / fadeOutDuration);
            canvasGroup.alpha = 1f - EaseInCubic(normalised);
            yield return null;
        }
        canvasGroup.alpha = 0f;
        activeRoutine = null;
    }

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    // builds UI on run
    void BuildUI()
    {
        // create an overlay canvas for the title
        var canvasGO = new GameObject("_BiomeTitleCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;   // sit above most HUD stuff

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        var titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(canvasGO.transform, false);

        titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "";
        titleTMP.fontSize  = titleFontSize;
        titleTMP.color     = titleColor;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.characterSpacing = titleLetterSpacing;
        titleTMP.textWrappingMode = TextWrappingModes.NoWrap;

        titleTMP.fontMaterial.EnableKeyword("UNDERLAY_ON");
        titleTMP.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        titleTMP.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        titleTMP.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        titleTMP.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);
        
        var rect = titleGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
