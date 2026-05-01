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
    bool isShowing;

    void Awake()
    {
        Instance = this;
        canvasGroup = GetComponent<CanvasGroup>();

        restartButton.onClick.AddListener(RestartGame);
        exitButton.onClick.AddListener(ExitGame);
        
        ToggleVisibility(false);
    }

    void OnDestroy()
    {
        Instance = null;
        restartButton.onClick.RemoveListener(RestartGame);
        exitButton.onClick.RemoveListener(ExitGame);
    }

    public void Show()
    {
        if (isShowing) return;
        isShowing = true;
        
        Time.timeScale = 0f;
        SetCursorState(visible: true);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(GameState.GameOver);
        }

        ToggleVisibility(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SetCursorState(visible: false);

        if (GameManager.Instance != null)
        {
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
        canvasGroup.alpha = show ? 1f : 0f;
        canvasGroup.interactable = show;
        canvasGroup.blocksRaycasts = show;
    }

    void SetCursorState(bool visible)
    {
        Cursor.visible = visible;
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
    }
}