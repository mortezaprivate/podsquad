using Unity.VisualScripting;
using UnityEngine;

public class WhaleWarningController : MonoBehaviour
{

    [Header("Warning UI References")]
    public WaveWarningUI netWarningUI;

    public void ShowNetWarning(string message)
    {
        netWarningUI?.ShowWarning(message);
    }

    public void HideNetWarning()
    {
        netWarningUI?.HideWarning();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
