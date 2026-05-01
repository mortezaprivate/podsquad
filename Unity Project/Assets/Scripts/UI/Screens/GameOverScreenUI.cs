using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class GameOverScreenUI : MonoBehaviour
{
    public static GameOverScreenUI Instance { get; private set; }

    [Header("Buttons")]
    [SerializeField] Button restartButton;
    [SerializeField] Button exitButton;

    CanvasGroup canvasGroup;

    // Setup the ui and hide it at the start
    void Awake()
    {
        Instance = this;
        canvasGroup = GetComponent<CanvasGroup>();

        restartButton.onClick.AddListener(RestartGame);
        exitButton.onClick.AddListener(ExitGame);
        
        ToggleVisibility(false);
    }

    // Cleans up the button listeners
    void OnDestroy()
    {
        Instance = null;
        restartButton.onClick.RemoveListener(RestartGame);
        exitButton.onClick.RemoveListener(ExitGame);
    }

    public void Show()
    {        
        // Stop time and show cursor
        Time.timeScale = 0f;
        SetCursorState(visible: true);
        ToggleVisibility(true);
    }

    public void RestartGame()
    {
        // Resume time and hide cursor to resume
        Time.timeScale = 1f;
        SetCursorState(false);

        if (GameManager.Instance != null)
        {
            // Change game state back to playing
            GameManager.Instance.SetState(GameState.Playing);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitGame()
    {
        UnityEditor.EditorApplication.isPlaying = false;
    }


    void ToggleVisibility(bool show)
    {
        if (show)
        {
            // Visible
            canvasGroup.alpha = 1f;
        }
        else
        {
            // Transparent
            canvasGroup.alpha = 0f;
        }
        canvasGroup.interactable = show;
        canvasGroup.blocksRaycasts = show;
    }

    void SetCursorState(bool visible)
    {
        if (visible)
        {
            // Mouse can move
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            // Mouse is hidden and locked
            Cursor.lockState = CursorLockMode.Locked;
        }
        Cursor.visible = visible;
    }
}