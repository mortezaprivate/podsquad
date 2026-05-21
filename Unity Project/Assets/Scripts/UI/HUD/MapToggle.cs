using UnityEngine;
using UnityEngine.InputSystem;

// Toggles a map panel between hidden/original layout and a large centred overlay.
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class MapToggle : MonoBehaviour
{
    [SerializeField] Key toggleKey = Key.M;
    [SerializeField] bool startVisible = false;

    [Header("Large Mode")]
    [SerializeField] Vector2 largeSize = new Vector2(900f, 900f);
    [SerializeField] Vector2 largeAnchor = new Vector2(0.5f, 0.5f);
    [SerializeField] Vector2 largePivot  = new Vector2(0.5f, 0.5f);
    [SerializeField] Vector2 largeAnchoredPos = Vector2.zero;

    RectTransform m_rt;
    CanvasGroup m_cg;
    Vector2 m_origAnchorMin, m_origAnchorMax, m_origPivot, m_origAnchoredPos, m_origSize;
    bool m_open;

    void Awake()
    {
        m_rt = (RectTransform)transform;
        m_cg = GetComponent<CanvasGroup>();
        // Save original layout so closing the map can restore it exactly.
        m_origAnchorMin   = m_rt.anchorMin;
        m_origAnchorMax   = m_rt.anchorMax;
        m_origPivot       = m_rt.pivot;
        m_origAnchoredPos = m_rt.anchoredPosition;
        m_origSize        = m_rt.sizeDelta;

        SetOpen(startVisible);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) { Debug.LogWarning("[MapToggle] Keyboard.current is null"); return; }
        if (kb[toggleKey].wasPressedThisFrame)
        {
            // Toggle open/closed on the configured key.
            Debug.Log($"[MapToggle] {toggleKey} pressed → open={!m_open}");
            SetOpen(!m_open);
        }
    }

    void SetOpen(bool open)
    {
        m_open = open;
        if (open) ApplyLarge();
        else      ApplyOriginal();

        // CanvasGroup hides the UI while keeping this script active to listen for input.
        m_cg.alpha = open ? 1f : 0f;
        m_cg.interactable = open;
        m_cg.blocksRaycasts = open;
    }

    void ApplyLarge()
    {
        // Large mode is centred using the Inspector values above.
        m_rt.anchorMin = largeAnchor;
        m_rt.anchorMax = largeAnchor;
        m_rt.pivot = largePivot;
        m_rt.anchoredPosition = largeAnchoredPos;
        m_rt.sizeDelta = largeSize;
    }

    void ApplyOriginal()
    {
        // Restore the panel to whatever layout it had when the scene loaded.
        m_rt.anchorMin = m_origAnchorMin;
        m_rt.anchorMax = m_origAnchorMax;
        m_rt.pivot = m_origPivot;
        m_rt.anchoredPosition = m_origAnchoredPos;
        m_rt.sizeDelta = m_origSize;
    }
}
