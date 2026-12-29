using UnityEngine;

// The aiming arrow. A longer pull reveals more of the shaft and carries the head outward,
// so the picture never stretches. It points along its local x axis.
public class AimArrow : MonoBehaviour
{
    [SerializeField, Tooltip("Tiled, with its pivot at its left end")]
    private SpriteRenderer shaft;

    [SerializeField, Tooltip("Pivot at its left end")]
    private SpriteRenderer head;

    [Header("Distances in world units")]
    [Tooltip("From the middle of the bey to the start of the arrow")]
    [SerializeField, Min(0f)] private float startDistance = 0.75f;

    [Tooltip("Shaft length with no pull and with a full pull")]
    [SerializeField] private Vector2 shaftLength = new Vector2(0.2f, 3.3f);

    [Tooltip("How far the head sits back over the end of the shaft, hiding the cut chevron")]
    [SerializeField, Min(0f)] private float headOverlap = 0.15f;

    [SerializeField, Range(0f, 1f)] private float alphaAtNoPull = 0.55f;

    // Charge is from 0 to 1 of the full launch
    public void Show(Vector2 origin, Vector2 direction, float charge)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(origin + direction * startDistance, Quaternion.Euler(0f, 0f, angle));

        float length = Mathf.Lerp(shaftLength.x, shaftLength.y, charge);
        shaft.size = new Vector2(length, shaft.size.y);
        head.transform.localPosition = new Vector3(Mathf.Max(0f, length - headOverlap), 0f, 0f);

        var color = new Color(1f, 1f, 1f, Mathf.Lerp(alphaAtNoPull, 1f, charge));
        shaft.color = color;
        head.color = color;
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
