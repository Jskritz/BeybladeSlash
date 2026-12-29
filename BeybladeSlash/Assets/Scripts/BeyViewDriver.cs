using UnityEngine;

// Feeds a bey's view from the bey simulated on this device
[RequireComponent(typeof(Rigidbody2D), typeof(DraggableLauncher), typeof(BeyDamageVisual))]
public class BeyViewDriver : MonoBehaviour
{
    [SerializeField] private BeyView view;

    private Rigidbody2D body;
    private DraggableLauncher launcher;
    private BeyDamageVisual damage;
    private Vector2 lastVelocity;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        launcher = GetComponent<DraggableLauncher>();
        damage = GetComponent<BeyDamageVisual>();
    }

    private void OnEnable() => launcher.Launched += view.Launch;

    private void OnDisable() => launcher.Launched -= view.Launch;

    private void Update()
    {
        // The impact pause reads as zero speed, but the bey carries on once it ends
        if (body.simulated)
            lastVelocity = body.linearVelocity;

        view.Apply(new BeyMotion
        {
            velocity = lastVelocity,
            isFrozen = !body.simulated,
            isAiming = launcher.isDragging,
            aimDirection = launcher.AimDirection,
            charge = launcher.Charge,
            spinFactor = damage.SpinFactor
        });
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Vector2 normal = (body.position - collision.GetContact(0).point).normalized;
        float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, normal));
        view.Impact(normal, speed, collision.gameObject.CompareTag("Player"));
    }
}
