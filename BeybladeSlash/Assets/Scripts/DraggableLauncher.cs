using UnityEngine;
using UnityEngine.InputSystem;

// Turns this device's pointer into grab and release commands for one bey
[RequireComponent(typeof(BeyLauncher))]
public class DraggableLauncher : MonoBehaviour
{
    public bool isDragging { get; private set; }
    public float maxDragDistance => launcher.maxDragDistance;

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
    private void OnDisable() => isDragging = false;

    public void CancelAim() => isDragging = false;

    private void Update()
    {
        // A hit ends the aim
        if (isDragging && Commands.IsHoldBroken)
            isDragging = false;

        Pointer pointer = Pointer.current;
        if (pointer == null)
            return;

        Vector2 pointerPosition = cam.ScreenToWorldPoint(pointer.position.ReadValue());

        if (pointer.press.wasPressedThisFrame && Commands.CanGrab && grabArea.OverlapPoint(pointerPosition))
        {
            isDragging = true;
            grabPosition = transform.position;
            Commands.Grab();
        }

        // The bey doesn't follow the pointer while it is dragged
        if (isDragging && pointer.press.wasReleasedThisFrame)
        {
            isDragging = false;
            Commands.Release(grabPosition - pointerPosition);
        }
    }
}
