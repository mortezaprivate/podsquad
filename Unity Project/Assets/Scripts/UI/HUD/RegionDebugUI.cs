using TMPro;
using UnityEngine;

public class RegionDebugUI : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    void OnEnable()
    {
        RegionManager.OnRegionChanged += UpdateLabel;

        // Show current region immediately if one is already active
        if (RegionManager.Instance != null && RegionManager.Instance.CurrentRegion != null)
            UpdateLabel(RegionManager.Instance.CurrentRegion);
    }

    void OnDisable() => RegionManager.OnRegionChanged -= UpdateLabel;

    void UpdateLabel(RegionDefinition region) =>
        label.text = $"Region: {region.displayName} ({region.regionIndex}/5)";
}
