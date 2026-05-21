using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/* Defines the overall game state. */
public enum GameState { MainMenu, Intro, Playing, Paused, GameOver, Victory }

[Serializable]
/* Stores environment and region-related gameplay data. */
public class EnvironmentState
{
    [Header("Region Definitions")]
    [Tooltip("Assign Region_1 through Region_5 assets in order")]

    // Region configuration assets used throughout migration.
    public RegionDefinition[] regionDefinitions = new RegionDefinition[5];

    // Currently active region definition.
    public RegionDefinition CurrentRegionDefinition { get; set; }

    [Header("Environment")]

    // Current water temperature.
    public float WaterTemperature = 24f;

    // Current pollution level affecting gameplay and visuals.
    [Range(0f, 1f)]
    public float PollutionLevel = 0f;

    // Current boat noise level affecting communication.
    [Range(0f, 1f)]
    public float BoatNoiseLevel = 0f;

    /* Calculates the overall communication distortion level. */
    public float DistortionLevel
    {
        get
        {
            return Mathf.Clamp01(
                PollutionLevel * 0.20f +
                BoatNoiseLevel * 0.70f
            );
        }
    }

    /* Calculates current whale communication quality. */
    public float CommunicationQuality
    {
        get
        {
            return 1f - DistortionLevel;
        }
    }

    /* Determines whether return whale calls can be received. */
    public bool CanReceiveReturnCall
    {
        get
        {
            return CommunicationQuality > 0.4f;
        }
    }
}

/* Central manager handling game state, environment, migration, and whale data. */
public class GameManager : MonoBehaviour
{
    // Singleton instance for global access.
    public static GameManager Instance { get; private set; }

    [Header("State")]

    // Current overall game state.
    public GameState state = GameState.MainMenu;

    [Header("Player")]

    // Reference to the player whale object.
    public GameObject playerWhale;

    // Player whale display name.
    public string playerWhaleName = "Whale";

    // Calf whale display name.
    public string calfName = "";

    [Header("Migration")]

    // Migration progress from GBR to Antarctica.
    public float migrationProgress = 0f;

    // Current migration segment index.
    public int currentSegmentIndex = 0;

    [Header("Environment Variables")]

    // Stores environment-related gameplay values.
    public EnvironmentState environment = new EnvironmentState();

    // Highest boat noise contribution detected this frame.
    private float maxBoatNoiseThisFrame = 0f;

    [Header("Whale Gameplay State")]

    // Current player depth value.
    public float playerDepth = 0f;

    // Whether the player whale is surfaced.
    public bool isPlayerSurfaced = false;

    // Current distance between mother and calf.
    public float motherBabyDistance = 0f;

    // Overall whale stress level.
    public float whaleStressLevel = 0f;

    // Stores all companion whale data.
    readonly List<CompanionData> companions = new();

    // Read-only access to companion data.
    public IReadOnlyList<CompanionData> Companions => companions;

    // Event triggered when the game state changes.
    public event Action<GameState> OnStateChanged;

    // Event triggered when a companion is added.
    public event Action<CompanionData> OnCompanionAdded;

    // Event triggered when a companion is lost.
    public event Action<CompanionData, string> OnCompanionLost;

    /* Sets up the singleton instance and persists across scenes. */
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

    /* Initializes gameplay state when entering the game scene. */
    void Start()
    {
        // Automatically enter gameplay state when not in menu flow.
        if (state == GameState.MainMenu || state == GameState.Intro)
        {
            SetState(GameState.Playing);

            // Hide and lock the cursor during gameplay.
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    /* Updates smoothed environment values every frame. */
    void Update()
    {
        float target = maxBoatNoiseThisFrame;

        // Smoothly interpolate boat noise level.
        environment.BoatNoiseLevel = Mathf.Lerp(
            environment.BoatNoiseLevel,
            target,
            Time.deltaTime * 2f
        );

        // Reset frame-based boat noise tracking.
        maxBoatNoiseThisFrame = 0f;
    }

    /* Updates the current game state. */
    public void SetState(GameState newState)
    {
        state = newState;

        // Notify subscribers of the state change.
        OnStateChanged?.Invoke(newState);

        // Load game over scene when defeated.
        if (newState == GameState.GameOver)
        {
            SceneManager.LoadScene("GameOverScene");
        }
        // Load victory scene when migration is completed.
        else if (newState == GameState.Victory)
        {
            SceneManager.LoadScene("VictoryScene");
        }
    }

    /* Updates the active region using a region index. */
    public void SetRegionByIndex(int index)
    {
        // Ensure region index is valid.
        if (index < 0 || index >= 5)
        {
            Debug.LogWarning($"Invalid region index: {index}");
            return;
        }

        // Ensure region definition exists before applying.
        if (environment.regionDefinitions != null &&
            index < environment.regionDefinitions.Length &&
            environment.regionDefinitions[index] != null)
        {
            RegionDefinition region = environment.regionDefinitions[index];

            environment.CurrentRegionDefinition = region;

            // Apply region pollution settings.
            SetPollutionLevel(region.pollutionLevel);
        }
    }

    /* Sets the current pollution level. */
    public void SetPollutionLevel(float value)
    {
        environment.PollutionLevel = Mathf.Clamp01(value);
    }

    /* Sets the current boat noise level. */
    public void SetBoatNoiseLevel(float value)
    {
        environment.BoatNoiseLevel = Mathf.Clamp01(value);
    }

    /* Sets the whale stress level. */
    public void SetWhaleStressLevel(float value)
    {
        whaleStressLevel = Mathf.Clamp01(value);
    }

    /* Sets the water temperature value. */
    public void SetWaterTemperature(float value)
    {
        environment.WaterTemperature = value;
    }

    /* Adds a boat noise contribution for this frame. */
    public void AddBoatNoiseContribution(float value)
    {
        maxBoatNoiseThisFrame = Mathf.Max(maxBoatNoiseThisFrame, value);
    }

    /* Advances the migration to a new segment. */
    public void AdvanceSegment(int segmentIndex, string segmentName)
    {
        currentSegmentIndex = segmentIndex;

        // Broadcast migration segment change event.
        EventBus.Publish(new MigrationSegmentEnteredEvent
        {
            segmentName = segmentName,
            segmentIndex = segmentIndex
        });
    }

    /* Loads a migration segment scene additively. */
    public void LoadSegmentScene(string sceneName)
    {
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
    }

    /* Unloads a migration segment scene. */
    public void UnloadSegmentScene(string sceneName)
    {
        SceneManager.UnloadSceneAsync(sceneName);
    }

    /* Clears event listeners when the manager is destroyed. */
    void OnDestroy()
    {
        if (Instance == this)
            EventBus.Clear();
    }
}

[Serializable]
/* Stores companion whale information. */
public class CompanionData
{
    // Companion whale name.
    public string name;

    // Companion whale type.
    public string type;

    // Whether the companion is alive.
    public bool isAlive;

    // Reference to the companion whale object.
    public GameObject whaleObject;
}