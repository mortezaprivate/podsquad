using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { MainMenu, Playing, Paused, GameOver, Victory }

/// <summary>
/// Central game manager. Holds game state, player whale reference,
/// companion roster, and migration progress. Encounters talk to this directly.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("State")]
    public GameState state = GameState.MainMenu;

    [Header("Player")]
    public GameObject playerWhale;
    public string playerWhaleName = "Whale";
    public string calfName = "";

    [Header("Migration")]
    public float migrationProgress = 0f;  // 0 = GBR, 1 = Antarctica
    public int currentSegmentIndex = 0;

    // Companion roster
    readonly List<CompanionData> companions = new();
    public IReadOnlyList<CompanionData> Companions => companions;

    // Events (C# events for direct subscribers)
    public event Action<GameState> OnStateChanged;
    public event Action<CompanionData> OnCompanionAdded;
    public event Action<CompanionData, string> OnCompanionLost;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // --- State ---

    public void SetState(GameState newState)
    {
        state = newState;
        OnStateChanged?.Invoke(newState);

        if (newState == GameState.GameOver || newState == GameState.Victory)
        {
            EventBus.Publish(new MigrationCompleteEvent
            {
                companionsSurvived = CountLivingCompanions(),
                totalCompanions = companions.Count
            });
        }
    }

    // --- Companions ---

    public void AddCompanion(string whaleName, string whaleType, GameObject whaleObject)
    {
        var data = new CompanionData
        {
            name = whaleName,
            type = whaleType,
            isAlive = true,
            whaleObject = whaleObject
        };
        companions.Add(data);
        OnCompanionAdded?.Invoke(data);

        EventBus.Publish(new CompanionAddedEvent
        {
            whaleName = whaleName,
            whaleType = whaleType
        });
    }

    public void KillCompanion(string whaleName, string cause)
    {
        var companion = companions.Find(c => c.name == whaleName && c.isAlive);
        if (companion == null) return;

        companion.isAlive = false;
        OnCompanionLost?.Invoke(companion, cause);

        EventBus.Publish(new CompanionLostEvent
        {
            whaleName = whaleName,
            cause = cause
        });
    }

    public int CountLivingCompanions()
    {
        int count = 0;
        foreach (var c in companions)
            if (c.isAlive) count++;
        return count;
    }

    // --- Migration ---

    public void AdvanceSegment(int segmentIndex, string segmentName)
    {
        currentSegmentIndex = segmentIndex;
        EventBus.Publish(new MigrationSegmentEnteredEvent
        {
            segmentName = segmentName,
            segmentIndex = segmentIndex
        });
    }

    // --- Scene Management ---

    public void LoadSegmentScene(string sceneName)
    {
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
    }

    public void UnloadSegmentScene(string sceneName)
    {
        SceneManager.UnloadSceneAsync(sceneName);
    }

    void OnDestroy()
    {
        if (Instance == this)
            EventBus.Clear();
    }
}

[Serializable]
public class CompanionData
{
    public string name;
    public string type;       // "adult", "calf", "rescued"
    public bool isAlive;
    public GameObject whaleObject;
}
