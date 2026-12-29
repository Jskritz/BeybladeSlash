using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The win window. The arena is cut off behind two closing shutters, the winning bey is carried
// to a podium, and only the result and the rematch button are left. A draw has no winner to
// show, so a tumbleweed rolls past the empty podium. It only reads the match, so it plays the
// same on every device.
public class MatchEndScreen : MonoBehaviour
{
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
    [SerializeField] private RectTransform tumbleweed;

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
    private const float TumbleTravel = 760f; // the tumbleweed starts and ends this far to the side
    private const float TumblePeriod = 11f;  // seconds to drift across
    private const float TumbleRest = 1.5f;   // and to wait out of sight before the next pass
    private const float TumbleHop = 16f;     // how far it lifts off the floor
    private const int TumbleHops = 7;        // per pass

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

    private void Show(MatchState state) => StartCoroutine(Reveal(state));

    private IEnumerator Reveal(MatchState state)
    {
        yield return new WaitForSeconds(hitHold);

        bool won = state.outcome == MatchOutcome.Win;
        BeyView winner = won ? match.Beys[state.winner].GetComponentInChildren<BeyView>() : null;

        Prepare(won ? winner.Design : null);
        title.text = won ? "KNOCKOUT" : "DRAW";
        panel.gameObject.SetActive(true);

        yield return CloseShutters(winner);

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

    // Drifts lazily across the stage, turning only as fast as it travels
    private IEnumerator Tumble()
    {
        tumbleweed.gameObject.SetActive(true);
        float ground = tumbleweed.anchoredPosition.y;

        for (float time = 0f; ; time += Time.deltaTime)
        {
            float t = Mathf.Min(time % (TumblePeriod + TumbleRest) / TumblePeriod, 1f);
            float across = Mathf.Lerp(-TumbleTravel, TumbleTravel, t);
            float hop = (1f - Mathf.Cos(t * TumbleHops * 2f * Mathf.PI)) * 0.5f;
            float roll = across / (tumbleweed.rect.width * 0.5f) * Mathf.Rad2Deg;
            tumbleweed.anchoredPosition = new Vector2(across, ground + hop * TumbleHop);
            tumbleweed.localRotation = Quaternion.Euler(0f, 0f, -roll);
            yield return null;
        }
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
