using UnityEngine;
using UnityEngine.InputSystem;

// Reads keyboard input and exposes simple values for other whale scripts to use.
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

        // Reset each frame, then set values based on the keys currently held.
        moveInput = 0f;
        if (kb.wKey.isPressed) moveInput = 1f;

        // A and D are stored as -1 and 1 so movement code can read one float.
        turnInput = 0f;
        if (kb.dKey.isPressed) turnInput = 1f;
        if (kb.aKey.isPressed) turnInput = -1f;

        // Space surfaces, left Ctrl dives.
        diveInput = 0f;
        if (kb.spaceKey.isPressed) diveInput = 1f;
        if (kb.leftCtrlKey.isPressed) diveInput = -1f;

        // Sprint only counts while moving forward.
        sprintHeld = kb.leftShiftKey.isPressed && kb.wKey.isPressed;

        // These use wasPressedThisFrame so one key press creates one action.
        callPressed = kb.eKey.wasPressedThisFrame;
        interactPressed = kb.fKey.wasPressedThisFrame;
    }
}
