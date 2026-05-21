using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Collections.Generic;
using System;

// Displays live/test ocean current direction and speed, with an arrow relative to the camera.
public class WindPanelUI : MonoBehaviour
{
    public RectTransform arrowTransform;
    public TextMeshProUGUI currentText;

    [Header("Layout")]
    public bool dockLeftOfMinimap = true;
    public float minimapGap = 12f;
    public Vector2 dockOffset = Vector2.zero;

    [Header("Player")]
    public Transform playerCamera;

    [HideInInspector] public string windDirection = "None";
    [HideInInspector] public float windSpeed = 0f;

    [Header("Test Override (no live data)")]
    public bool testOverride = false;
    public enum CompassDir { N, NE, E, SE, S, SW, W, NW }
    public CompassDir testDirection = CompassDir.N;
    [Range(0f, 100f)] public float testSpeed = 15f;

    private float worldAngle;
    private CompassDir lastTestDirection;
    private float lastTestSpeed = -1f;
    private bool lastTestOverride;
    private RectTransform panelRect;
    private RectTransform minimapRect;

    void Start()
    {
        panelRect = GetComponent<RectTransform>();
        DockBesideMinimap();

        // Test override is useful when the backend is not running.
        if (testOverride) ApplyTestOverride();
    }

    void OnEnable()
    {
        RegionManager.OnRegionChanged += HandleRegionChanged;
    }

    void OnDisable()
    {
        RegionManager.OnRegionChanged -= HandleRegionChanged;
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        // Fetch new current data when the player enters a new region.
        if (!testOverride)
            StartCoroutine(GetLiveData());
    }

    void Update()
    {
        if (testOverride)
        {
            // Reapply immediately if the Inspector test values change in Play Mode.
            if (!lastTestOverride || testDirection != lastTestDirection || !Mathf.Approximately(testSpeed, lastTestSpeed))
                ApplyTestOverride();
        }
        else if (lastTestOverride)
        {
            lastTestOverride = false;
            StartCoroutine(GetLiveData());
        }

        // Camera/player Y rotation
        float playerYaw = playerCamera.eulerAngles.y + 180f;

        // Convert world current into player-relative angle
        float relativeAngle = worldAngle + playerYaw;

        Quaternion targetRotation =
            Quaternion.Euler(0, 0, relativeAngle);

        arrowTransform.localRotation = Quaternion.Lerp(
            arrowTransform.localRotation,
            targetRotation,
            Time.deltaTime * 5f
        );
    }

    void LateUpdate()
    {
        DockBesideMinimap();
    }

    void DockBesideMinimap()
    {
        if (!dockLeftOfMinimap)
            return;

        if (panelRect == null)
            panelRect = GetComponent<RectTransform>();

        if (minimapRect == null)
        {
            // Auto-find the minimap so this panel can dock next to it without manual wiring.
            var minimap = FindAnyObjectByType<MinimapUI>();
            if (minimap != null)
                minimapRect = minimap.GetComponent<RectTransform>();
        }

        if (panelRect == null || minimapRect == null || panelRect.parent != minimapRect.parent)
            return;

        var parentRect = panelRect.parent as RectTransform;
        if (parentRect == null)
            return;

        Vector3[] corners = new Vector3[4];
        minimapRect.GetWorldCorners(corners);
        // Convert the minimap's top-left world corner into this UI parent's local space.
        Vector2 minimapTopLeft = parentRect.InverseTransformPoint(corners[1]);

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(
            minimapTopLeft.x - minimapGap + dockOffset.x,
            minimapTopLeft.y + dockOffset.y);
    }

    // Updates UI text and stores the world angle used by the arrow.
    public void UpdateCurrentUI()
    {
        worldAngle = GetAngle(windDirection);
        if (currentText == null) return;

        currentText.text =
            "Current: " + windDirection +
            "\n" +
            windSpeed + " km/h";

        currentText.SetText(currentText.text);
        currentText.ForceMeshUpdate();
    }

    void ApplyTestOverride()
    {
        // Copy Inspector test values into the live fields that the rest of the code reads.
        windDirection = testDirection.ToString();
        windSpeed = testSpeed;
        lastTestDirection = testDirection;
        lastTestSpeed = testSpeed;
        lastTestOverride = true;
        UpdateCurrentUI();
    }

    // Clears data back to a safe default if live data fails.
    void ClearCurrent()
    {
        windDirection = "None";
        windSpeed = 0f;
        UpdateCurrentUI();
    }

    // Converts a compass direction string into an angle for the arrow.
    float GetAngle(string dir)
    {
        switch (dir)
        {
            case "N": return 0;
            case "NNE": return -22.5f;
            case "NE": return -45;
            case "ENE": return -67.5f;
            case "E": return -90;
            case "ESE": return -112.5f;
            case "SE": return -135;
            case "SSE": return -157.5f;
            case "S": return 180;
            case "SSW": return 157.5f;
            case "SW": return 135;
            case "WSW": return 112.5f;
            case "W": return 90;
            case "WNW": return 67.5f;
            case "NW": return 45;
            case "NNW": return 22.5f;
        }
        return 0;
    }

    IEnumerator GetLiveData()
    {
        int regionIndex = 1;

        // URL that calls the local backend for the current region.
        if (RegionManager.Instance != null && RegionManager.Instance.CurrentRegion != null)
            regionIndex = RegionManager.Instance.CurrentRegion.regionIndex;
        string url = $"http://127.0.0.1:5000/getOceanConditions?region={regionIndex}";
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        // If request was successful, parse the backend JSON into OceanConditions.
        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;
            Debug.Log($"Received JSON: {jsonResponse}");
            OceanConditions oceanConditions = JsonUtility.FromJson<OceanConditions>(jsonResponse);
            windDirection = oceanConditions.wind_direction;
            windSpeed = oceanConditions.wind_speed;


            if (windDirection == "-" || windDirection == "CALM")
            {
                // Backend calm/no-data values should not rotate the arrow like real wind.
                windDirection = "N/A";
            }

            if (windSpeed == null)
            {
                windSpeed = 0;
            }

            UpdateCurrentUI();
        }
        else
        {
            Debug.LogError($"Error: {webRequest.error}");
            ClearCurrent();
        }
    }

    [Serializable]
    public class OceanConditions
    {
        public float wind_speed;
        public string wind_direction;
    }
}
