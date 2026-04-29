using UnityEngine;

/// <summary>
/// Base class for all encounter controllers. Each encounter type
/// (FishingEncounter, ShippingEncounter, etc.) inherits from this
/// and overrides the lifecycle methods.
///
/// The EncounterTriggerZone instantiates the encounter prefab and
/// calls these methods automatically.
/// </summary>
public abstract class BaseEncounterController : MonoBehaviour
{
    [HideInInspector] public EncounterDefinition definition;
    [HideInInspector] public GameObject playerWhale;

    protected EncounterPhase currentPhase = EncounterPhase.Approaching;

    /// <summary>Called once when the player enters the trigger zone.</summary>
    public virtual void OnEncounterStart()
    {
        SetPhase(EncounterPhase.Active);
        ApplyEffects();
    }

    /// <summary>Called every frame while the player is inside the zone.</summary>
    public virtual void OnEncounterUpdate() { }

    /// <summary>Called once when the player exits the trigger zone.</summary>
    public virtual void OnEncounterEnd()
    {
        RemoveEffects();
        SetPhase(EncounterPhase.Complete);
    }

    protected void SetPhase(EncounterPhase phase)
    {
        currentPhase = phase;
        EventBus.Publish(new EncounterPhaseChangedEvent
        {
            encounterID = definition.encounterID,
            phase = phase
        });
    }

    /// <summary>
    /// Applies all effects defined in the EncounterDefinition to the player whale.
    /// Override to add custom behaviour.
    /// </summary>
    protected virtual void ApplyEffects()
    {
        if (definition.effects == null || playerWhale == null) return;
        var health = playerWhale.GetComponent<WhaleHealth>();
        var state = playerWhale.GetComponent<WhaleState>();

        foreach (var effect in definition.effects)
        {
            switch (effect.type)
            {
                case EffectType.SpeedReduction:
                    var movement = playerWhale.GetComponent<WhaleMovement>();
                    if (movement != null) movement.speedMultiplier *= (1f - effect.magnitude);
                    break;

                case EffectType.CallDistortion:
                    if (GameManager.Instance != null)
                    {
                        // ****** Need to adjust for different events
                        GameManager.Instance.SetBoatNoiseLevel(effect.magnitude);
                    }

                    EventBus.Publish(new CallDistortedEvent
                    {
                        distortionLevel = GameManager.Instance != null
                            ? GameManager.Instance.environment.DistortionLevel
                            : effect.magnitude,
                        source = definition.encounterID
                    });
                    break;

                case EffectType.NavigationDisrupt:
                    EventBus.Publish(new NavLineVisibilityEvent
                    {
                        visibility = 1f - effect.magnitude
                    });
                    break;
            }
        }
    }

    /// <summary>
    /// Removes effects when the encounter ends. Override to clean up custom state.
    /// </summary>
    protected virtual void RemoveEffects()
    {
        if (definition.effects == null || playerWhale == null) return;

        foreach (var effect in definition.effects)
        {
            switch (effect.type)
            {

                case EffectType.SpeedReduction:
                    var movement = playerWhale.GetComponent<WhaleMovement>();
                    if (movement != null) movement.speedMultiplier /= (1f - effect.magnitude);
                    break;

                case EffectType.CallDistortion:
                    if (GameManager.Instance != null)
                    {
                        // ***** Need to adjust for different events
                        GameManager.Instance.SetBoatNoiseLevel(0f);
                    }
                    break;

            }
        }
    }
}
