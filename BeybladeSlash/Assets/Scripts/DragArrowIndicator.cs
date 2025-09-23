using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragArrowIndicator : MonoBehaviour
{
    public DraggableLauncher launcher; // Reference to the DraggableLauncher script
    public GameObject arrowPrefab;     // Assign a prefab with an arrow sprite in the Inspector

    private GameObject arrowInstance;
    private Camera cam;

    private Vector3 originalArrowScale;
    private Vector2 lastStableDragVector;
    private Vector3 lastPointerWorldPos;
    private const float dragSnapThreshold = 0.1f; // Minimum movement to update arrow

    void Start()
    {
        originalArrowScale = arrowPrefab.transform.localScale;
        cam = Camera.main;
        if (launcher == null)
            launcher = GetComponent<DraggableLauncher>();
        if (launcher == null)
            Debug.LogWarning("DragArrowIndicator requires a reference to DraggableLauncher.");
    }

    void Update()
{
    if (launcher == null) return;

    bool isDragging = launcherIsDragging();

    if (isDragging)
    {
        if (arrowInstance == null && arrowPrefab != null)
        {
            arrowInstance = Instantiate(arrowPrefab, transform.position, Quaternion.identity, transform);
        }

        Vector3 pointerWorldPos = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        pointerWorldPos.z = 0;

        // Only update drag vector if pointer moved enough
        if ((pointerWorldPos - lastPointerWorldPos).sqrMagnitude > dragSnapThreshold * dragSnapThreshold || lastPointerWorldPos == Vector3.zero)
        {
            lastStableDragVector = launcher.transform.position - pointerWorldPos;
            lastPointerWorldPos = pointerWorldPos;
        }

        float dragDistance = Mathf.Min(lastStableDragVector.magnitude, launcher.maxDragDistance);

        // Set arrow position so its base is at the launcher position
        // Assumes the arrow's base is at local position (0,0,0) and extends in +X direction
        arrowInstance.transform.position = launcher.transform.position;

        // Set arrow rotation to point in the launch direction (Z axis only)
        if (lastStableDragVector.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(lastStableDragVector.y, lastStableDragVector.x) * Mathf.Rad2Deg;
            arrowInstance.transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        // Scale arrow length based on drag distance (adjust y or x depending on arrow sprite orientation)
        Vector3 scale = originalArrowScale;
        scale.x = originalArrowScale.x + dragDistance * 1f; // Adjust multiplier for desired effect
        arrowInstance.transform.localScale = scale;

        // Shift the arrow so its base stays at the launcher position after scaling
        // Assumes the arrow's mesh/pivot is centered, so we move by its length in local X
        float arrowLength = scale.x;
        arrowInstance.transform.position += arrowInstance.transform.right * (arrowLength);

        arrowInstance.SetActive(true);
    }
    else
    {
        if (arrowInstance != null)
            arrowInstance.SetActive(false);

        // Reset for next drag
        lastPointerWorldPos = Vector3.zero;
        lastStableDragVector = Vector2.zero;
    }
}

    private bool launcherIsDragging()
    {
        return launcher != null && launcher.isDragging;
    }
}