using UnityEngine;

// Draws and animates one bey. It only reads what it is given (BeyMotion, Launch and Impact),
// never the physics or the input, so it works the same for a local or a remote bey.
public class BeyView : MonoBehaviour
{
    [SerializeField] private BeyDesign design;
    [SerializeField] private BeyFeelSettings settings;

    [Header("Parts")]
    [SerializeField] private Transform rig;
    [SerializeField] private Transform leanAxis;
    [SerializeField] private Transform leanCounter;
    [SerializeField] private Transform squashAxis;
    [SerializeField] private Transform squashCounter;
    [SerializeField] private Transform spinner;
    [SerializeField] private Transform shadow;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer blur;
    [SerializeField] private SpriteRenderer flash;
    [SerializeField] private SpriteRenderer aura;
    [SerializeField] private SpriteRenderer streaks;
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private SpriteRenderer[] sparks;
    [SerializeField] private BeyPowerView powerView;

    private const float SparkLife = 0.18f;
    private const float MaxStep = 1f / 60f; // keeps the balance spring stable on slow frames

    private BeyMotion motion = new BeyMotion { spinFactor = 1f };
    private float spin;         // turns per second
    private float spinAngle;
    private float auraAngle;
    private float streakAngle;
    private float revPhase;
    private Vector2 lean;       // direction and amount the bey is tipped
    private Vector2 leanSpeed;
    private Vector2 squashNormal = Vector2.right;
    private float squash;       // positive flattens along squashNormal, negative stretches
    private float squashAge;
    private bool squashAnchored; // flattens against what was hit instead of toward the middle
    private float flashLeft;
    private float sparkDue;
    private int nextSpark;
    private Vector2[] sparkVelocity;
    private float[] sparkLeft;

    private void Awake()
    {
        SetDesign(design);

        sparkVelocity = new Vector2[sparks.Length];
        sparkLeft = new float[sparks.Length];
        foreach (SpriteRenderer spark in sparks)
            spark.enabled = false;

        trail.widthMultiplier = transform.lossyScale.x * 0.7f;
        trail.time = settings.trailTime;
        trail.emitting = false;
    }

    public BeyDesign Design => design;

    public void SetDesign(BeyDesign next)
    {
        design = next;
        body.sprite = design.body;
        blur.sprite = design.blur;
        flash.sprite = design.flash;
        trail.startColor = WithAlpha(design.energyColor, 0.6f);
        trail.endColor = WithAlpha(design.energyColor, 0f);
        powerView.Dress(design);
    }

    public void Apply(in BeyMotion latest) => motion = latest;

    public void Launch(Vector2 direction, float power)
    {
        Squash(direction, -settings.launchStretch * power, false);
        leanSpeed += direction * (settings.impactTip * power);
    }

    // The normal points from whatever was hit toward this bey
    public void Impact(Vector2 normal, float speed, bool fromBey)
    {
        if (speed < settings.minImpactSpeed)
            return;

        float strength = Mathf.Sqrt(Mathf.Clamp01(speed / settings.fullImpactSpeed));
        // A wall doesn't give, so the bey must stay against it while it flattens
        Squash(normal, settings.impactSquash * strength, !fromBey);
        leanSpeed += normal * (settings.impactTip * strength);
        if (fromBey)
            flashLeft = settings.flashTime * Mathf.Lerp(0.5f, 1f, strength);
    }

    private void Squash(Vector2 normal, float amount, bool anchored)
    {
        squashAnchored = anchored;
        squashNormal = normal;
        squash = amount;
        squashAge = 0f;
    }

    private void LateUpdate()
    {
        // The physics body can pick up rotation from walls, which must not tip the drawing
        transform.rotation = Quaternion.identity;

        float dt = Time.deltaTime;
        float charge = motion.isAiming ? motion.charge : 0f;
        float speed = motion.velocity.magnitude;

        // During the impact pause the spin and balance hold still, which gives the hit its weight
        float spinDt = motion.isFrozen ? dt * 0.1f : dt;

        UpdateSpin(spinDt, speed, charge);
        UpdateBalance(spinDt, charge);
        UpdateSquash(spinDt);
        UpdateEffects(dt, speed, charge);
        UpdateSparks(dt, charge);
        powerView.Draw(motion.powerGauge, motion.powerCharge, motion.isPowered, dt);
    }

    private void UpdateSpin(float dt, float speed, float charge)
    {
        float movement = Mathf.Pow(Mathf.Clamp01(speed / settings.fullSpinSpeed), settings.spinCurve);
        float target = Mathf.Lerp(settings.idleSpin, settings.fastSpin, movement);

        if (motion.isAiming)
        {
            revPhase += dt * Mathf.Lerp(settings.revRate.x, settings.revRate.y, charge) * 2f * Mathf.PI;
            float rev = 1f + Mathf.Sin(revPhase) * settings.revDepth * charge;
            target = Mathf.Max(target, Mathf.Lerp(settings.idleSpin, settings.windUpSpin, charge) * rev);
        }

        target *= motion.spinFactor;
        float rate = motion.isAiming || target > spin ? settings.spinUpRate : settings.spinDownRate;
        spin = Mathf.Lerp(spin, target, 1f - Mathf.Exp(-rate * dt));

        spinAngle = Mathf.Repeat(spinAngle + spin * 360f * dt, 360f);
        auraAngle = Mathf.Repeat(auraAngle + spin * 150f * dt, 360f);
        streakAngle = Mathf.Repeat(streakAngle + spin * 220f * dt, 360f);
    }

    private void UpdateBalance(float dt, float charge)
    {
        Vector2 target = motion.isAiming ? motion.aimDirection * charge : Vector2.zero;
        for (float left = dt; left > 0f; left -= MaxStep)
        {
            float step = Mathf.Min(left, MaxStep);
            leanSpeed += ((target - lean) * settings.balanceStiffness - leanSpeed * settings.balanceDamping) * step;
            lean += leanSpeed * step;
        }

        float amount = Mathf.Min(lean.magnitude, 1.3f);
        SetStretch(leanAxis, leanCounter, lean, 1f - settings.leanSquash * amount,
                   1f + settings.leanSquash * 0.25f * amount);

        Vector2 shake = Random.insideUnitCircle * (settings.shake * charge * charge);
        rig.localPosition = Vector2.ClampMagnitude(lean, 1.3f) * settings.leanDistance + shake;
        shadow.localPosition = new Vector2(0.04f, -0.08f) - motion.aimDirection * (settings.pullBackDistance * charge);
    }

    private void UpdateSquash(float dt)
    {
        squashAge += dt;
        float wave = squash * Mathf.Exp(-settings.wobbleDamping * squashAge) *
                     Mathf.Cos(squashAge * settings.wobbleRate * 2f * Mathf.PI);
        SetStretch(squashAxis, squashCounter, squashNormal, 1f - wave, 1f + wave * 0.7f);

        // Moves the middle by as much as the edge would have pulled away (half a bey width from it)
        squashAxis.localPosition = squashAnchored ? -squashNormal * (wave * 0.5f) : Vector2.zero;
    }

    // Scales along a direction without turning what is inside
    private static void SetStretch(Transform axis, Transform counter, Vector2 direction, float along, float across)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        axis.localRotation = Quaternion.Euler(0f, 0f, angle);
        axis.localScale = new Vector3(along, across, 1f);
        counter.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    private void UpdateEffects(float dt, float speed, float charge)
    {
        float blurred = Mathf.InverseLerp(settings.blurStartSpin, settings.fastSpin, spin);
        spinner.localRotation = Quaternion.Euler(0f, 0f, spinAngle);
        blur.color = new Color(1f, 1f, 1f, blurred);
        body.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, settings.sharpBodyInBlur, blurred));

        streaks.transform.localRotation = Quaternion.Euler(0f, 0f, streakAngle);
        streaks.color = WithAlpha(Color.Lerp(design.energyColor, Color.white, 0.6f), blurred * settings.streakAlpha);

        float pulse = 1f + 0.08f * Mathf.Sin(revPhase) * charge;
        aura.transform.localRotation = Quaternion.Euler(0f, 0f, auraAngle);
        aura.transform.localScale = Vector3.one * (Mathf.Lerp(1.1f, 1.55f, charge) * pulse);
        aura.color = WithAlpha(design.energyColor, Mathf.Max(charge, blurred * 0.45f));

        flashLeft = Mathf.Max(0f, flashLeft - dt);
        flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(flashLeft / settings.flashTime));

        trail.emitting = !motion.isFrozen && speed >= settings.trailSpeed;
    }

    // Sparks thrown back from under a bey that is winding up
    private void UpdateSparks(float dt, float charge)
    {
        sparkDue += settings.sparkRate * charge * charge * dt;
        float size = transform.lossyScale.x;

        while (sparkDue >= 1f && sparks.Length > 0)
        {
            sparkDue -= 1f;
            Vector2 back = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * -motion.aimDirection;
            SpriteRenderer spark = sparks[nextSpark];
            spark.transform.position = (Vector2)transform.position + back * (size * 0.45f);
            spark.transform.rotation = Quaternion.FromToRotation(Vector3.right, back);
            sparkVelocity[nextSpark] = back * (size * Random.Range(3f, 6f));
            sparkLeft[nextSpark] = SparkLife;
            nextSpark = (nextSpark + 1) % sparks.Length;
        }

        for (int i = 0; i < sparks.Length; i++)
        {
            sparkLeft[i] -= dt;
            sparks[i].enabled = sparkLeft[i] > 0f;
            if (!sparks[i].enabled)
                continue;

            sparks[i].transform.position += (Vector3)(sparkVelocity[i] * dt);
            sparks[i].color = Color.Lerp(design.energyColor, Color.white, sparkLeft[i] / SparkLife);
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
