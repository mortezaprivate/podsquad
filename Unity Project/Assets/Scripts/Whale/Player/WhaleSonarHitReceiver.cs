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
        
        if (screenFlash != null)
        {
            float severity = 1f - Mathf.Clamp01(distance / maxRadius);
            screenFlash.Pulse(severity);
        }
        
        if (flinchRoutine != null)
            StopCoroutine(flinchRoutine);

        flinchRoutine = StartCoroutine(DoFlinch(submarinePosition));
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
}