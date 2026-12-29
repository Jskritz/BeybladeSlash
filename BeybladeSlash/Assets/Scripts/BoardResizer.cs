using UnityEngine;

// Gives every screen the same arena: the board is scaled to a fixed size and the camera shows
// all of it, with the border colour filling whatever the screen has to spare.
public class BoardResizer : MonoBehaviour
{
    [SerializeField, Tooltip("Arena size in world units, the same on every device")]
    private Vector2 arenaSize = new Vector2(10f * 16f / 9f, 10f);

    [SerializeField] private Color surroundColor = new Color(0.078f, 0.071f, 0.157f);

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        cam.backgroundColor = surroundColor;
        FitBoardToArena();
        FitCameraToArena();
    }

    // The window can change shape while playing
    private void LateUpdate() => FitCameraToArena();

    private void FitCameraToArena()
    {
        cam.orthographicSize = Mathf.Max(arenaSize.y, arenaSize.x / cam.aspect) * 0.5f;
    }

    private void FitBoardToArena()
    {
        Bounds bounds = GetBoardBounds();
        transform.localScale = new Vector3(
            transform.localScale.x * arenaSize.x / bounds.size.x,
            transform.localScale.y * arenaSize.y / bounds.size.y,
            transform.localScale.z);

        transform.position += transform.position - bounds.center;
    }

    private Bounds GetBoardBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(transform.position, arenaSize);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer part in renderers)
            bounds.Encapsulate(part.bounds);
        return bounds;
    }
}
