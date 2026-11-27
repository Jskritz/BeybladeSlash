using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

// Shows a rising number over a bey whenever its durability changes. Numbers are reused once they fade.
public class DamagePopups : MonoBehaviour
{
    [SerializeField] private DamagePopupSettings settings;
    [SerializeField] private TextMeshPro numberPrefab;

    private const float Gap = 0.45f;       // Space kept between two numbers from the same hit
    private const float StackedRange = 2f; // Beys this close, one above the other, count as stacked
    private const float MinRise = 0.4f;    // Rise left to a number that starts near the top of the screen
    private const float TopMargin = 0.7f;  // Keeps numbers clear of the timer
    private const float SideMargin = 0.1f;

    private class Popup
    {
        public TextMeshPro Text;
        public Color Color;
        public Vector2 BeyPosition;
        public Vector2 Start;
        public Vector2 Size;
        public float Rise;
        public float HitTime;
        public float Age;
    }

    private readonly List<Popup> active = new List<Popup>();
    private readonly Stack<TextMeshPro> spare = new Stack<TextMeshPro>();

    private void OnEnable() => CharacterStatus.DurabilityLost += Show;

    private void OnDisable() => CharacterStatus.DurabilityLost -= Show;

    private void Show(CharacterStatus bey, float amount)
    {
        if (settings == null || numberPrefab == null)
            return;

        // Amounts that would round to 0.0 count as no damage
        bool noDamage = amount < 0.05f;
        if (noDamage && !settings.showZero)
            return;

        string message = noDamage ? "0" : amount.ToString("0.0", CultureInfo.InvariantCulture);
        if (settings.showRemaining)
            message += "\n<size=55%>" + bey.Durability.ToString("0.0", CultureInfo.InvariantCulture) + " left</size>";

        TextMeshPro text = spare.Count > 0 ? spare.Pop() : Instantiate(numberPrefab, transform);
        text.gameObject.SetActive(true);
        text.fontSize = noDamage ? settings.fontSize * 0.8f : settings.fontSize;
        text.text = message;

        var popup = new Popup
        {
            Text = text,
            Color = noDamage ? settings.zeroColor : settings.damageColor,
            BeyPosition = bey.transform.position,
            Start = (Vector2)bey.transform.position + Vector2.up * settings.startHeight,
            Rise = settings.riseDistance,
            Size = text.GetPreferredValues(message),
            HitTime = Time.fixedTime
        };

        KeepOnScreen(popup);
        ArrangeWithSameHit(popup);
        active.Add(popup);
        Draw(popup);
    }

    private void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Popup popup = active[i];
            popup.Age += Time.deltaTime;

            if (popup.Age >= settings.duration)
            {
                popup.Text.gameObject.SetActive(false);
                spare.Push(popup.Text);
                active.RemoveAt(i);
                continue;
            }

            Draw(popup);
        }
    }

    private void Draw(Popup popup)
    {
        float progress = Mathf.Clamp01(popup.Age / settings.duration);

        // Rises quickly at first, then slows so it is easy to read
        float rise = popup.Rise * (1f - (1f - progress) * (1f - progress));
        popup.Text.transform.position = new Vector3(popup.Start.x, popup.Start.y + rise, transform.position.z);

        // A short pop in size draws the eye to a new number
        popup.Text.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, popup.Age / 0.12f);

        Color color = popup.Color;
        if (progress > settings.fadeStart)
            color.a *= 1f - Mathf.InverseLerp(settings.fadeStart, 1f, progress);
        popup.Text.color = color;
    }

    // Keeps the number in view. Near the top it rises less, so that it stays by its own bey.
    private void KeepOnScreen(Popup popup)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector2 centre = cam.transform.position;
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float sideLimit = halfWidth - popup.Size.x * 0.5f - SideMargin;
        popup.Start.x = Mathf.Clamp(popup.Start.x, centre.x - sideLimit, centre.x + sideLimit);

        float ceiling = centre.y + halfHeight - TopMargin - popup.Size.y * 0.5f;
        float floor = centre.y - halfHeight + SideMargin + popup.Size.y * 0.5f;
        popup.Start.y = Mathf.Max(floor, Mathf.Min(popup.Start.y, ceiling - MinRise));
        popup.Rise = Mathf.Clamp(ceiling - popup.Start.y, 0f, settings.riseDistance);
    }

    // Touching beys need care, so that each number can be read and matched to its bey
    private void ArrangeWithSameHit(Popup popup)
    {
        foreach (Popup other in active)
        {
            if (!Mathf.Approximately(other.HitTime, popup.HitTime))
                continue;

            // With one bey above the other, the lower number would sit on the upper bey,
            // so it starts below its own bey instead
            Vector2 between = popup.BeyPosition - other.BeyPosition;
            if (between.magnitude < StackedRange && Mathf.Abs(between.y) > Mathf.Abs(between.x))
            {
                Popup lower = between.y < 0f ? popup : other;
                Popup upper = lower == popup ? other : popup;
                lower.Start.y = lower.BeyPosition.y - settings.startHeight;
                KeepOnScreen(lower);
                lower.Rise = Mathf.Min(lower.Rise, upper.Rise); // so it can't catch up with the upper one
            }

            if (Overlap(popup, other))
                PushSideways(popup, other);

            Draw(other);
        }
    }

    private static bool Overlap(Popup a, Popup b)
    {
        float neededX = (a.Size.x + b.Size.x) * 0.5f + Gap;
        float neededY = (a.Size.y + b.Size.y) * 0.5f;
        if (Mathf.Abs(a.Start.x - b.Start.x) >= neededX)
            return false;

        // Compare both ends of the rise, which can differ in length near the top
        return Mathf.Abs(a.Start.y - b.Start.y) < neededY ||
               Mathf.Abs(a.Start.y + a.Rise - b.Start.y - b.Rise) < neededY;
    }

    // Pushes two numbers apart, each keeping to its own side
    private void PushSideways(Popup popup, Popup other)
    {
        float neededX = (popup.Size.x + other.Size.x) * 0.5f + Gap;
        float direction = popup.Start.x >= other.Start.x ? 1f : -1f;
        float middle = (popup.Start.x + other.Start.x) * 0.5f;
        popup.Start.x = middle + direction * neededX * 0.5f;
        other.Start.x = middle - direction * neededX * 0.5f;

        // If that pushed one off the screen, slide the pair back together
        float popupX = popup.Start.x;
        KeepOnScreen(popup);
        other.Start.x += popup.Start.x - popupX;

        float otherX = other.Start.x;
        KeepOnScreen(other);
        popup.Start.x += other.Start.x - otherX;
    }
}
