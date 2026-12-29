using UnityEngine;
using UnityEngine.InputSystem;

public class DraggableLauncher : MonoBehaviour
{
    private Vector3 startPointerPos;
    private Vector3 startObjPos;
    public bool isDragging = false;
    private Rigidbody2D rb;
    public float maxLaunchForce = 10f;
    public float maxDragDistance = 1f; // Maximum drag distance for full force (editable in Inspector)
    private bool launched = false;

    private Camera cam;

    // Add a velocity threshold to determine when to stop
    public float stopVelocityThreshold = 0.1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        if (rb == null)
            Debug.LogWarning("DraggableLauncher requires a Rigidbody2D component.");
    }

    // Disabling the launcher drops any aim in progress
    void OnDisable()
    {
        isDragging = false;
    }

    void Update()
    {
        // Only zero the velocity, do not set kinematic, so it can still interact and bounce
        if (launched && rb.linearVelocity.magnitude < stopVelocityThreshold && !isDragging)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            launched = false;
        }

        if (launched) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector3 pointerWorldPos = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            pointerWorldPos.z = 0;
            if (IsPointerOverObject(pointerWorldPos))
            {
                isDragging = true;
                startPointerPos = pointerWorldPos;
                startObjPos = transform.position;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                // Do not set kinematic, so it can still interact
            }
        }

        // Do NOT move the object with the mouse while dragging

        if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isDragging = false;
            // Do not set kinematic, so it can still interact

            Vector3 releasePointerPos = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            releasePointerPos.z = 0;
            Vector2 dragVector = startObjPos - releasePointerPos;
            float dragDistance = dragVector.magnitude;
            // Use maxDragDistance variable for clamping
            float force = Mathf.Min(dragDistance, maxDragDistance) / maxDragDistance * maxLaunchForce;
            Vector2 launchDir = dragVector.normalized;

            rb.AddForce(launchDir * force, ForceMode2D.Impulse);
            launched = true;
        }
    }

    // Checks if the pointer is over this object's collider
    private bool IsPointerOverObject(Vector3 pointerWorldPos)
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return false;
        return col.OverlapPoint(pointerWorldPos);
    }
}