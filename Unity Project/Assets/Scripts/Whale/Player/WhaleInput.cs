using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pure input layer. Reads Input System, exposes values.
/// No game logic here — WhaleMovement reads from this.
/// Disable this component to freeze the player (cutscenes, menus).
/// </summary>
public class WhaleInput : MonoBehaviour
{
    public float moveInput { get; private set; }
    public float turnInput { get; private set; }
    public float diveInput { get; private set; }
    public bool callPressed { get; private set; }
    public bool interactPressed { get; private set; }
    public bool sprintHeld { get; private set; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        moveInput = 0f;
        if (kb.wKey.isPressed) moveInput = 1f;
        if (kb.sKey.isPressed) moveInput = -1f;

        turnInput = 0f;
        if (kb.dKey.isPressed) turnInput = 1f;
        if (kb.aKey.isPressed) turnInput = -1f;

        diveInput = 0f;
        if (kb.spaceKey.isPressed) diveInput = 1f;
        if (kb.leftCtrlKey.isPressed) diveInput = -1f;

        sprintHeld = kb.leftShiftKey.isPressed;

        callPressed = kb.eKey.wasPressedThisFrame;
        interactPressed = kb.fKey.wasPressedThisFrame;
    }
}
