using TMPro;
using UnityEngine;

public class WaveWarningUI : MonoBehaviour
{
    public TextMeshProUGUI warningText;
    public float fadeSpeed = 3f;

    private float targetAlpha = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Color c = warningText.color;
        c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * fadeSpeed);
        warningText.color = c;
    }
    
    /* Used to show a warning message on the screen. */
    public void ShowWarning(string message)
    {
        warningText.text = message;
        targetAlpha = 1f;
    }

    /* This hides the created warning message */
    public void HideWarning()
    {
        targetAlpha = 0f;
    }
}
