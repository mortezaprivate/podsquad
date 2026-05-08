using UnityEngine;
using TMPro;

public class WindPanelUI : MonoBehaviour
{
    public RectTransform arrowTransform;
    public TextMeshProUGUI currentText;

    [Header("Player")]
    public Transform playerCamera;

    [Header("Live Data")]
    public string windDirection = "SE";
    public float windSpeed = 33f;

    private float worldAngle;

    void Start()
    {
        UpdateCurrentUI();
    }

    void Update()
    {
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

    public void UpdateCurrentUI()
    {
        worldAngle  = GetAngle(windDirection);

        currentText.text =
            "Current " + windDirection +
            "\n" +
            windSpeed + " km/h";
    }

    float GetAngle(string dir)
    {
        switch (dir)
        {
            case "N": return 0;
            case "NE": return -45;
            case "E": return -90;
            case "SE": return -135;
            case "S": return 180;
            case "SW": return 135;
            case "W": return 90;
            case "NW": return 45;
        }

        return 0;
    }
}
