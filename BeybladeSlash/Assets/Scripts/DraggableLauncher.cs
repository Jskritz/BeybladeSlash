using UnityEngine;
using UnityEngine.InputSystem;

// Turns this device's pointer into grab and release commands for one bey
[RequireComponent(typeof(BeyLauncher))]
public class DraggableLauncher : MonoBehaviour
{
    public bool isDragging { get; private set; }

    // The launch being aimed, for whatever draws the bey
    public Vector2 AimDirection { get; private set; }
    public float Charge { get; private set; } // 0 to 1 of the full launch

    // Where the commands go. A device that joined a match sends them to the host instead.
    public IBeyCommands Commands { get; set; }

    private BeyLauncher launcher;
    private Collider2D grabArea;
    private Camera cam;
    private Vector2 grabPosition;

    private void Awake()
    {
        launcher = GetComponent<BeyLauncher>();
        grabArea = GetComponent<Collider2D>();
        cam = Camera.main;
        Commands = launcher;
    }

    // Disabling the input drops any aim in progress
    private void OnDisable() => CancelAim();

    public void CancelAim()
    {
        isDragging = false;
        Charge = 0f;
    }

    private void Update()
    {
        // A hit ends the aim
        if (isDragging && Commands.IsHoldBroken)
            CancelAim();

        Pointer pointer = Pointer.current;
        if (pointer == null)
            return;

        Vector2 pointerPosition = cam.ScreenToWorldPoint(pointer.position.ReadValue());

        if (pointer.press.wasPressedThisFrame && Commands.CanGrab && grabArea.OverlapPoint(pointerPosition))
        {
            isDragging = true;
            AimDirection = Vector2.zero;
            grabPosition = transform.position;
            Commands.Grab();
        }

        // The bey doesn't follow the pointer while it is dragged
        if (!isDragging)
            return;

        Vector2 drag = grabPosition - pointerPosition;
        AimDirection = drag.normalized;
        Charge = Mathf.Clamp01(drag.magnitude / launcher.maxDragDistance);

        if (pointer.press.wasReleasedThisFrame)
        {
            CancelAim();
            Commands.Release(drag);
        }
    }
}
