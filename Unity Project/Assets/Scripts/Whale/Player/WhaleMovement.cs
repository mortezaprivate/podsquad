using UnityEngine;

public class WhaleMovement : MonoBehaviour
{
    public float swimSpeed = 2f;
    public float bankAmount = 20f;
    public float bankSmoothing = 3f;
    public float turnSpeed = 40f;
    public float verticalSpeed = 2f;

    [HideInInspector] public float currentSpeed = 0f;
    [HideInInspector] public float speedMultiplier = 1f;
    [HideInInspector] public bool movementLocked = false;

    float currentYaw = 0f;
    float currentBank = 0f;
    float targetBank = 0f;

    void Update()
    {
        if (movementLocked) { currentSpeed = 0f; return; }

        float turn = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.aKey.isPressed) turn = -1f;
        if (UnityEngine.InputSystem.Keyboard.current.dKey.isPressed) turn =  1f;

        float move = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.wKey.isPressed) move =  1f;
        if (UnityEngine.InputSystem.Keyboard.current.sKey.isPressed) move = -1f;

        float vertical = 0f;
        if (UnityEngine.InputSystem.Keyboard.current.spaceKey.isPressed) vertical =  1f;
        if (UnityEngine.InputSystem.Keyboard.current.leftCtrlKey.isPressed) vertical = -1f;

        // Check if the whale is sprinting via WhaleStamina
        float sprintFactor = 1f;
        WhaleStamina stamina = GetComponent<WhaleStamina>();
        if (stamina != null && stamina.isSprinting)
        {
            sprintFactor = stamina.sprintMultiplier;
        }

        currentSpeed = move * swimSpeed * speedMultiplier * sprintFactor;

        currentYaw += turn * turnSpeed * Time.deltaTime;

        targetBank = -turn * bankAmount;
        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmoothing * Time.deltaTime);

        transform.rotation = Quaternion.Euler(0f, currentYaw, currentBank);

        Vector3 forward = Quaternion.Euler(0f, currentYaw, 0f) * Vector3.forward;
        transform.position += forward * currentSpeed * Time.deltaTime
                            + Vector3.up * vertical * verticalSpeed * speedMultiplier * Time.deltaTime;
    }
}