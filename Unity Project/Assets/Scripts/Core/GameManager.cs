using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { MainMenu, Intro, Playing, Paused, GameOver, Victory }

[Serializable]
public class EnvironmentState
{
    [Header("Region Definitions")]
    [Tooltip("Assign Region_1 through Region_5 assets in order")]
    public RegionDefinition[] regionDefinitions = new RegionDefinition[5];

    public RegionDefinition CurrentRegionDefinition { get; set; }

    [Header("Environment")]
    public float WaterTemperature = 24f;

    [Range(0f, 1f)]
    public float PollutionLevel = 0f;

    [Range(0f, 1f)]
    public float BoatNoiseLevel = 0f;
    
    public float DistortionLevel
    {
        get
        {
            return Mathf.Clamp01(
                PollutionLevel * 0.3f +
                BoatNoiseLevel * 0.70f
            );
        }
    }

    public float CommunicationQuality
    {
        get
        {
            return 1f - DistortionLevel;
        }
    }

    public bool CanReceiveReturnCall
    {
        get
        {
            return CommunicationQuality > 0.4f;
        }
    }
}

// Central game manager. Holds game state, player whale reference,
// companion roster, and migration progress. Encounters talk to this directly.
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

    [Header("Environment Variables")]
    public EnvironmentState environment = new EnvironmentState();
    private float maxBoatNoiseThisFrame = 0f;

    [Header("Whale Gameplay State")]
    public float playerDepth = 0f;          // positive = deeper
    public bool isPlayerSurfaced = false;
    public float motherBabyDistance = 0f;
    public float whaleStressLevel = 0f;     // 0 to 1 (most stressed)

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

    void Start()
    {
        // When this scene is the gameplay scene (not intro), go straight to Playing
        // This covers both: launched directly, or loaded after the intro scene
        if (state == GameState.MainMenu || state == GameState.Intro)
        {
            SetState(GameState.Playing);
            Cursor.visible   = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void Update()
    {
        float target = maxBoatNoiseThisFrame;

        environment.BoatNoiseLevel = Mathf.Lerp(
            environment.BoatNoiseLevel,
            target,
            Time.deltaTime * 2f
        );

        maxBoatNoiseThisFrame = 0f;
    }

    // --- Gameplay State ---

    public void SetState(GameState newState)
    {
        state = newState;
        OnStateChanged?.Invoke(newState);


        // Game over
        if (newState == GameState.GameOver || newState == GameState.Victory)
        {
            SceneManager.LoadScene("GameOverScene");
            
            EventBus.Publish(new MigrationCompleteEvent
            {
                companionsSurvived = CountLivingCompanions(),
                totalCompanions = companions.Count
            });
        }
    }

    // --- Environment ---

    public void SetRegionByIndex(int index)
    {
        if (index < 0 || index >= 5)
        {
            Debug.LogWarning($"Invalid region index: {index}");
            return;
        }

        if (environment.regionDefinitions != null &&
             index >= 0 &&
             index < environment.regionDefinitions.Length &&
             environment.regionDefinitions[index] != null)
        {
            environment.CurrentRegionDefinition = environment.regionDefinitions[index];
        }
    }

    public void SetPollutionLevel(float value)
    {
        environment.PollutionLevel = Mathf.Clamp01(value);
    }

    public void SetBoatNoiseLevel(float value)
    {
        environment.BoatNoiseLevel = Mathf.Clamp01(value);
    }

    public void SetWhaleStressLevel(float value)
    {
        whaleStressLevel = Mathf.Clamp01(value);
    }

    public void SetWaterTemperature(float value)
    {
        environment.WaterTemperature = value;
    }

    public void AddBoatNoiseContribution(float value)
    {
        maxBoatNoiseThisFrame = Mathf.Max(maxBoatNoiseThisFrame, value);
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
