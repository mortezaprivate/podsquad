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

        var vitals = playerWhale.GetComponent<WhaleVitals>();
        var call = playerWhale.GetComponent<WhaleCall>();
        var state = playerWhale.GetComponent<WhaleState>();

        foreach (var effect in definition.effects)
        {
            switch (effect.type)
            {
                case EffectType.OxygenDrain:
                    if (vitals != null) vitals.oxygenDrainMultiplier += effect.magnitude;
                    break;

                case EffectType.SpeedReduction:
                    var movement = playerWhale.GetComponent<WhaleMovement>();
                    if (movement != null) movement.speedMultiplier *= (1f - effect.magnitude);
                    break;

                case EffectType.CallDistortion:
                    if (call != null) call.distortionLevel = effect.magnitude;
                    EventBus.Publish(new CallDistortedEvent
                    {
                        distortionLevel = effect.magnitude,
                        source = definition.encounterID
                    });
                    break;

                case EffectType.PreventSurfacing:
                    if (vitals != null) vitals.canSurface = false;
                    break;

                case EffectType.NavigationDisrupt:
                    EventBus.Publish(new NavLineVisibilityEvent
                    {
                        visibility = 1f - effect.magnitude
                    });
                    break;

                case EffectType.InstantDamage:
                    if (vitals != null) vitals.TakeDamage(Mathf.RoundToInt(effect.magnitude));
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

        var vitals = playerWhale.GetComponent<WhaleVitals>();
        var call = playerWhale.GetComponent<WhaleCall>();

        foreach (var effect in definition.effects)
        {
            switch (effect.type)
            {
                case EffectType.OxygenDrain:
                    if (vitals != null) vitals.oxygenDrainMultiplier -= effect.magnitude;
                    break;

                case EffectType.SpeedReduction:
                    var movement = playerWhale.GetComponent<WhaleMovement>();
                    if (movement != null) movement.speedMultiplier /= (1f - effect.magnitude);
                    break;

                case EffectType.CallDistortion:
                    if (call != null) call.distortionLevel = 0f;
                    break;

                case EffectType.PreventSurfacing:
                    if (vitals != null) vitals.canSurface = true;
                    break;
            }
        }
    }
}
