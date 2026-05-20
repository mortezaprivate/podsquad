using System.Collections;
using UnityEngine;

public class WhaleSonarHitReceiver : MonoBehaviour
{
    [Header("Existing Health")]
    public WhaleHealth whaleHealth;

    [Header("Screen Feedback")]
    public SonarDamageScreenFlash screenFlash;

    [Header("Movement Feedback")]
    public Transform whaleVisualRoot;
    public float flinchDuration = 0.25f;
    public float flinchIntensity = 0.25f;
    public float shudderAmount = 0.15f;
    public int shudderCount = 5;

    [Header("Sonar Hit Audio")]
    public AudioClip[] sonarHitWhaleClips;

    [Range(0f, 1f)]
    public float sonarHitClipChance = 0.3f;

    public float sonarHitClipVolume = 0.8f;
    public float sonarHitFadeIn = 0f;
    public float sonarHitFadeOut = 0.15f;

    [Header("Baby Whale Disruption")]
    public BabyWhaleFollower babyWhale;

    [Tooltip("How long the player must stay inside sonar range before the baby separates.")]
    public float babySeparationRequiredTime = 3.5f;

    private bool babyHasSeparated = false;
    private Coroutine babySeparationRoutine;


    private bool hasShownFirstSonarHitNotification = false;
    private Coroutine flinchRoutine;

    private void Awake()
    {
        if (whaleHealth == null)
        {
            whaleHealth = GetComponentInParent<WhaleHealth>();

            if (whaleHealth == null)
            {
                whaleHealth = GetComponentInChildren<WhaleHealth>();
            }
        }

        if (whaleHealth == null)
        {
            Debug.LogWarning("WhaleSonarHitReceiver could not find WhaleHealth.");
        }
        else
        {
            Debug.Log("WhaleSonarHitReceiver found WhaleHealth.");
        }
    }

    public void TakeSonarHit(float damage, Vector3 submarinePosition, float distance, float maxRadius)
    {
        Debug.Log($"Whale hit by sonar. Damage: {damage:F1}, Distance: {distance:F1}");

        ApplyDamage(damage);

        ShowFirstSonarHitNotification();

        TryPlaySonarHitClip();

        if (screenFlash != null)
        {
            float severity = 1f - Mathf.Clamp01(distance / maxRadius);
            screenFlash.Pulse(severity);
        }
        
        if (flinchRoutine != null)
            StopCoroutine(flinchRoutine);

        flinchRoutine = StartCoroutine(DoFlinch(submarinePosition));

        TryStartBabySeparationCountdown(submarinePosition, maxRadius);
    }

    private void ApplyDamage(float damage)
    {
        if (whaleHealth == null)
        {
            Debug.LogWarning("No WhaleHealth assigned on WhaleSonarHitReceiver.");
            return;
        }

        Debug.Log($"Applying sonar damage to WhaleHealth: {damage:F1}");
        whaleHealth.TakeSonarDamage(damage);
    }

    private IEnumerator DoFlinch(Vector3 submarinePosition)
    {
        if (whaleVisualRoot == null)
            whaleVisualRoot = transform;

        Vector3 originalLocalPosition = whaleVisualRoot.localPosition;

        Vector3 awayDirection = transform.position - submarinePosition;
        awayDirection.y = 0f;

        if (awayDirection.sqrMagnitude < 0.001f)
            awayDirection = -transform.forward;

        awayDirection.Normalize();

        float elapsed = 0f;

        while (elapsed < flinchDuration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / flinchDuration;
            float fade = 1f - t;

            float shake = Mathf.Sin(t * Mathf.PI * shudderCount * 2f) * shudderAmount * fade;

            Vector3 worldOffset = awayDirection * flinchIntensity * fade;
            Vector3 localOffset = whaleVisualRoot.parent != null
                ? whaleVisualRoot.parent.InverseTransformDirection(worldOffset)
                : worldOffset;

            whaleVisualRoot.localPosition = originalLocalPosition + localOffset + Random.insideUnitSphere * shake;

            yield return null;
        }

        whaleVisualRoot.localPosition = originalLocalPosition;
        flinchRoutine = null;
    }

    private void TryPlaySonarHitClip()
    {
        if (sonarHitWhaleClips == null || sonarHitWhaleClips.Length == 0)
            return;

        if (SoundFXManager.instance == null)
        {
            Debug.LogWarning("No SoundFXManager instance found. Cannot play sonar hit whale clip.");
            return;
        }

        // 30% chance by default
        if (Random.value > sonarHitClipChance)
            return;

        SoundFXManager.instance.PlayWhaleCall(sonarHitWhaleClips, transform, sonarHitClipVolume, sonarHitFadeIn, sonarHitFadeOut);
    }

    private void ShowFirstSonarHitNotification()
    {
        if (hasShownFirstSonarHitNotification)
            return;

        hasShownFirstSonarHitNotification = true;

        if (NotificationPopupController.Instance != null)
        {
            NotificationPopupController.Instance.Show(
                "The sonar is hurting you! Get away from the submarine!",
                3f
            );
        }
        else
        {
            Debug.LogWarning("No NotificationPopupController instance found.");
        }

    }

    private void TryStartBabySeparationCountdown(Vector3 submarinePosition, float maxRadius)
    {
        if (babyHasSeparated)
            return;

        if (babySeparationRoutine != null)
            return;

        babySeparationRoutine = StartCoroutine(
            SeparateBabyIfPlayerStaysInRange(submarinePosition, maxRadius)
        );
    }

    private IEnumerator SeparateBabyIfPlayerStaysInRange(Vector3 submarinePosition, float maxRadius)
    {
        float timeInsideRange = 0f;

        while (timeInsideRange < babySeparationRequiredTime)
        {
            float distance = GetXZDistance(transform.position, submarinePosition);

            if (distance > maxRadius)
            {
                // Player escaped in time, so cancel this countdown.
                babySeparationRoutine = null;
                yield break;
            }

            timeInsideRange += Time.deltaTime;
            yield return null;
        }

        if (babyWhale != null)
        {
            babyWhale.SeparateBabyRelativeToWorldZ(200f, -30f);
            babyHasSeparated = true;
        }
        else
        {
            Debug.LogWarning("No baby whale reference assigned.");
        }

        babySeparationRoutine = null;
    }

    private float GetXZDistance(Vector3 a, Vector3 b)
    {
        Vector2 aXZ = new Vector2(a.x, a.z);
        Vector2 bXZ = new Vector2(b.x, b.z);

        return Vector2.Distance(aXZ, bXZ);
    }
}