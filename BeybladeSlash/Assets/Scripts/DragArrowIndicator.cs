using UnityEngine;

// Shows the aiming arrow for the launch being pulled on this bey
public class DragArrowIndicator : MonoBehaviour
{
    public DraggableLauncher launcher; // Reference to the DraggableLauncher script
    public AimArrow arrowPrefab;

    private AimArrow arrow;

    private void Start()
    {
        if (launcher == null)
            launcher = GetComponent<DraggableLauncher>();

        // Not parented to the bey, so the bey's scale and rotation don't reach it
        arrow = Instantiate(arrowPrefab);
        arrow.Hide();
    }

    // After the launcher has read this frame's pointer
    private void LateUpdate()
    {
        if (launcher.isDragging && launcher.AimDirection != Vector2.zero)
            arrow.Show(launcher.transform.position, launcher.AimDirection, launcher.Charge);
        else
            arrow.Hide();
    }
}
