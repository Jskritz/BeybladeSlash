using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The moments of the win window that can be heard
public enum MatchEndCue
{
    Finish,   // the match has just been decided
    Shutters, // the arena has been cut away
    Winner,   // the winner lands on the podium
    Draw,     // the tumbleweed sets off
    Bounce    // the tumbleweed touches something
}

// The win window. The arena is cut off behind two closing shutters, the winning bey is carried
// to a podium, and only the result and the rematch button are left. A draw has no winner to
// show, so a tumbleweed rolls past the empty podium. It only reads the match, so it plays the
// same on every device.
public class MatchEndScreen : MonoBehaviour
{
    // Raised as the window plays, with how hard it hits from 0 to 1
    public static event System.Action<MatchEndCue, float> Cued;

    [SerializeField] private GameManager match;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Button rematchButton;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private RectTransform winnerLabel;

    [Header("Stage")]
    [SerializeField] private RectTransform topShutter;
    [SerializeField] private RectTransform bottomShutter;
    [SerializeField] private Image slash;
    [SerializeField] private Image rays;
    [SerializeField] private RectTransform podium;
    [SerializeField] private RectTransform tumbleweed;     // moves and squashes
    [SerializeField] private RectTransform tumbleweedTwigs; // turns inside it

    [Header("Winner")]
    [SerializeField] private RectTransform bey;
    [SerializeField] private Image aura;
    [SerializeField] private Image body;
    [SerializeField] private Image blur;
    [SerializeField] private Image streaks;
    [SerializeField] private Image landingRing;

    [Header("Timing, in seconds")]
    [SerializeField, Tooltip("Time to see the final hit before the arena is cut away")]
    private float hitHold = 0.9f;
    [SerializeField] private float shutterTime = 0.3f;
    [SerializeField] private float flightTime = 0.65f;

    [Header("Layout, in window units from the middle")]
    [SerializeField] private Vector2 winnerSpot = new Vector2(0f, 45f);
    [SerializeField] private float winnerSize = 210f;
    [SerializeField] private float shutterTravel = 560f;

    private const float FastSpin = 1500f;    // degrees per second while being carried
    private const float RestSpin = 500f;     // and once on the podium
    private const float PopTime = 0.25f;     // for things punching into view
    private const float FlightLift = 160f;   // height of the arc to the podium,
    private const float FlightCeiling = 200f; // which stops here so the bey stays on screen
    private const float TumbleSpeed = 138f;  // units a second as the tumbleweed drifts across
    private const float BumpJumpLength = 330f; // distance covered by the jump off the podium

    // The small hops on either side of the big jump, as distance covered and height, repeated in order
    private static readonly Vector2[] Hops =
    {
        new Vector2(130f, 24f), new Vector2(70f, 8f), new Vector2(175f, 34f), new Vector2(95f, 13f),
        new Vector2(55f, 5f), new Vector2(150f, 19f)
    };

    private float spin;
    private float spinAngle;
    private Vector2 podiumSpot;
    private Vector2 labelSpot;

    private void Awake()
    {
        podiumSpot = podium.anchoredPosition;
        labelSpot = winnerLabel.anchoredPosition;
        panel.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        match.MatchEnded += Show;
        rematchButton.onClick.AddListener(match.RequestRematch);
    }

    private void OnDisable()
    {
        match.MatchEnded -= Show;
        rematchButton.onClick.RemoveListener(match.RequestRematch);
    }

    private void Show(MatchState state)
    {
        Cue(MatchEndCue.Finish);
        StartCoroutine(Reveal(state));
    }

    private static void Cue(MatchEndCue cue, float strength = 1f) => Cued?.Invoke(cue, strength);

    private IEnumerator Reveal(MatchState state)
    {
        yield return new WaitForSeconds(hitHold);

        bool won = state.outcome == MatchOutcome.Win;
        BeyView winner = won ? match.Beys[state.winner].GetComponentInChildren<BeyView>() : null;

        Prepare(won ? winner.Design : null);
        title.text = won ? "KNOCKOUT" : "DRAW";
        panel.gameObject.SetActive(true);

        yield return CloseShutters(winner);
        Cue(MatchEndCue.Shutters);

        if (won)
            yield return Carry();
        else
            yield return Animate(PopTime * 2f, t => podium.anchoredPosition = Rise(t));

        if (won)
        {
            StartCoroutine(Land());
            StartCoroutine(Pop(winnerLabel, labelSpot + Vector2.up * 80f, labelSpot));
        }
        else
        {
            StartCoroutine(Tumble());
        }

        yield return Pop(title.rectTransform);
        yield return Pop((RectTransform)rematchButton.transform);
        rematchButton.interactable = true;
    }

    // Hides everything that arrives later, and dresses the winner if there is one
    private void Prepare(BeyDesign design)
    {
        bool won = design != null;

        title.gameObject.SetActive(false);
        winnerLabel.gameObject.SetActive(false);
        rematchButton.gameObject.SetActive(false);
        rematchButton.interactable = false;
        bey.gameObject.SetActive(won);
        landingRing.enabled = false;
        rays.enabled = false;
        slash.enabled = false;
        tumbleweed.gameObject.SetActive(false);
        podium.anchoredPosition = Rise(0f);

        if (!won)
            return;

        body.sprite = design.body;
        blur.sprite = design.blur;
        aura.color = WithAlpha(design.energyColor, 0.8f);
        streaks.color = WithAlpha(Color.Lerp(design.energyColor, Color.white, 0.6f), 0.7f);
        rays.color = WithAlpha(design.energyColor, 0f);
        landingRing.color = design.energyColor;
        blur.color = new Color(1f, 1f, 1f, 0.7f);
        spin = FastSpin;
    }

    // Until the arena is covered, the copy of the winner stays on top of the real one
    private IEnumerator CloseShutters(BeyView winner)
    {
        yield return Animate(shutterTime, t =>
        {
            float open = (1f - t * t) * shutterTravel;
            topShutter.anchoredPosition = Vector2.up * open;
            bottomShutter.anchoredPosition = Vector2.down * open;
            if (winner != null)
                Follow(winner);
        });

        slash.enabled = true;
        StartCoroutine(Animate(PopTime * 1.6f, t =>
        {
            slash.color = WithAlpha(Color.white, 1f - t);
            slash.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(4f, 0.2f, t), 1f);
        }));
    }

    // Puts the copy where the winner is drawn in the arena, at the same size
    private void Follow(BeyView winner)
    {
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Camera cam = Camera.main;

        Vector2 screen = cam.WorldToScreenPoint(winner.transform.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, canvas.worldCamera, out Vector2 local);
        bey.anchoredPosition = local;

        float worldSize = winner.Design.body.bounds.size.x * winner.transform.lossyScale.x;
        float pixels = worldSize / (cam.orthographicSize * 2f) * cam.pixelHeight;
        bey.localScale = Vector3.one * (pixels / canvas.scaleFactor / winnerSize);
    }

    // From wherever it was caught, up and over to the podium
    private IEnumerator Carry()
    {
        Vector2 from = bey.anchoredPosition;
        float fromScale = bey.localScale.x;
        float height = Mathf.Clamp(FlightCeiling - Mathf.Max(from.y, winnerSpot.y), 0f, FlightLift);

        yield return Animate(flightTime, t =>
        {
            float eased = t * t * (3f - 2f * t);
            float lift = Mathf.Sin(eased * Mathf.PI);
            bey.anchoredPosition = Vector2.Lerp(from, winnerSpot, eased) + Vector2.up * (lift * height);
            bey.localScale = Vector3.one * (Mathf.Lerp(fromScale, 1f, eased) + lift * 0.25f);
            podium.anchoredPosition = Rise(t);
        });
    }

    // A squash, a ring thrown out and the lights coming up
    private IEnumerator Land()
    {
        Cue(MatchEndCue.Winner);
        landingRing.enabled = true;
        rays.enabled = true;
        Color ring = landingRing.color;

        yield return Animate(0.5f, t =>
        {
            float wave = Mathf.Exp(-6f * t) * Mathf.Cos(t * 14f) * 0.3f;
            bey.localScale = new Vector3(1f + wave, 1f - wave, 1f);
            bey.anchoredPosition = winnerSpot + Vector2.down * (wave * winnerSize * 0.5f);
            landingRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 2.8f, 1f - (1f - t) * (1f - t));
            landingRing.color = WithAlpha(ring, 1f - t);
            rays.color = WithAlpha(rays.color, 0.3f * t);
        });
        landingRing.enabled = false;
    }

    // Drifts lazily across the stage once, turning only as fast as it travels. When it bumps into
    // the podium it is thrown up about as high as the podium stands.
    private IEnumerator Tumble()
    {
        Cue(MatchEndCue.Draw);
        tumbleweed.gameObject.SetActive(true);
        float ground = tumbleweed.anchoredPosition.y;
        float radius = tumbleweed.rect.width * 0.5f;
        float bumpAt = podiumSpot.x - podium.rect.width * 0.5f - radius * 0.6f;
        float jump = Mathf.Max(0f, podiumSpot.y + podium.rect.height * 0.5f - ground);

        // Starts and ends just out of sight, however wide the screen is
        float edge = panel.rect.width * 0.5f + radius * 1.3f;

        float lastSinceTouch = 0f; // it drops back to near 0 on every new touch

        for (float across = -edge; across < edge; across += TumbleSpeed * Time.deltaTime)
        {
            float past = across - bumpAt;

            float height;
            float sinceTouch; // distance since it last hit something
            float force;      // how much that hit squashes it
            bool hitSide = false;
            if (past >= 0f && past < BumpJumpLength)
            {
                float u = past / BumpJumpLength;
                height = 4f * jump * u * (1f - u);
                sinceTouch = past;
                force = 0.24f;
                hitSide = true;
            }
            else
            {
                // The hops are counted out from the bump and from the landing, so both fall on the floor
                bool before = past < 0f;
                float along = before ? -past : past - BumpJumpLength;
                int i = 0;
                float previous = jump; // height of the arc that ended where this one starts
                while (along >= Hops[i % Hops.Length].x)
                {
                    along -= Hops[i % Hops.Length].x;
                    previous = Hops[i % Hops.Length].y;
                    i++;
                }
                Vector2 hop = Hops[i % Hops.Length];
                float u = along / hop.x;
                height = 4f * hop.y * u * (1f - u);
                // Counting backwards before the bump, so the last touch is at the far end of the hop
                sinceTouch = before ? hop.x - along : along;
                force = Mathf.Min(0.18f, (before ? hop.y : previous) * 0.004f);
            }

            // Only touches that can be seen are heard
            if (sinceTouch < lastSinceTouch && Mathf.Abs(across) < panel.rect.width * 0.5f)
                Cue(MatchEndCue.Bounce, Mathf.InverseLerp(0f, 0.24f, force));
            lastSinceTouch = sinceTouch;

            float wave = force * Mathf.Exp(-sinceTouch / 30f) * Mathf.Cos(sinceTouch / 17f);
            // Flattens against the podium's side on the bump, and against the floor on a landing
            tumbleweed.localScale = hitSide ? new Vector3(1f - wave, 1f + wave * 0.6f, 1f)
                                            : new Vector3(1f + wave * 0.6f, 1f - wave, 1f);
            float sink = hitSide ? 0f : wave * radius;
            tumbleweed.anchoredPosition = new Vector2(across, ground + height - sink);
            tumbleweedTwigs.localRotation = Quaternion.Euler(0f, 0f, -across / radius * Mathf.Rad2Deg);
            yield return null;
        }
        tumbleweed.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!bey.gameObject.activeInHierarchy)
            return;

        spin = Mathf.Lerp(spin, RestSpin, 1f - Mathf.Exp(-0.8f * Time.deltaTime));
        spinAngle = Mathf.Repeat(spinAngle + spin * Time.deltaTime, 360f);
        Quaternion turn = Quaternion.Euler(0f, 0f, spinAngle);
        body.rectTransform.localRotation = turn;
        blur.rectTransform.localRotation = turn;
        aura.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spinAngle * 0.4f);
        streaks.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spinAngle * 0.7f);
        rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 12f);
    }

    // The podium's place as it slides up from below the screen
    private Vector2 Rise(float t) => podiumSpot + Vector2.down * ((1f - t) * (1f - t) * 500f);

    private IEnumerator Pop(RectTransform part) => Pop(part, part.anchoredPosition, part.anchoredPosition);

    // Arrives big and overshoots into place
    private IEnumerator Pop(RectTransform part, Vector2 from, Vector2 to)
    {
        part.gameObject.SetActive(true);
        yield return Animate(PopTime, t =>
        {
            part.anchoredPosition = Vector2.Lerp(from, to, t * t);
            part.localScale = Vector3.one * (1f + (1f - t) * 0.8f - Mathf.Sin(t * Mathf.PI) * 0.12f);
        });
    }

    // Calls step with 0 to 1 over the given time, ending exactly on 1
    private static IEnumerator Animate(float duration, System.Action<float> step)
    {
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            step(time / duration);
            yield return null;
        }
        step(1f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
