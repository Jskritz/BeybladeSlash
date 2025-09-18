using UnityEngine;


public class BoardResizer : MonoBehaviour
{
    void Start()
    {
        FitObjectToScreen();
    }

    void FitObjectToScreen()
    {
        // Get the bounds of the entire object, including all children
        Bounds bounds = GetObjectBounds(gameObject);

        Camera cam = Camera.main;
        float screenHeight = cam.orthographicSize * 2f;
        float screenWidth = screenHeight * cam.aspect;

        // Calculate scale factors for width and height
        float scaleX = screenWidth / bounds.size.x;
        float scaleY = screenHeight / bounds.size.y;

        // Use the smaller scale to ensure the whole object fits, or use both to stretch
        // Here, we use both to make the object exactly the screen size
        transform.localScale = new Vector3(
            transform.localScale.x * scaleX,
            transform.localScale.y * scaleY,
            transform.localScale.z
        );

        // Optionally, center the object
        Vector3 offset = transform.position - bounds.center;
        transform.position += offset;
    }

    Bounds GetObjectBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(obj.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }
}