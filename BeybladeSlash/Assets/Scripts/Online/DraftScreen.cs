using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the pick of beasts and takes this device's pick. It only reads the match's draft, and its
// buttons are made from the roster, so a new beast needs no work here.
public class DraftScreen : MonoBehaviour
{
    [SerializeField] private BeastRoster roster;
    [SerializeField] private TMP_FontAsset font;

    [Header("In menu units")]
    [SerializeField] private float iconSize = 230f;
    [SerializeField] private float spacing = 360f;
    [SerializeField] private float headingSize = 56f;
    [SerializeField] private float labelSize = 28f;

    private const float Faded = 0.35f;

    private GameManager match;
    private TextMeshProUGUI heading;
    private Button[] buttons;
    private Image[] icons;
    private TextMeshProUGUI[] labels;

    public void Show(GameManager shown)
    {
        match = shown;
        if (buttons == null)
            Build();

        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide() => gameObject.SetActive(false);

    private void Refresh()
    {
        BeastDraft draft = match.Draft;
        int chooser = draft.ChooserSlot;
        bool isOurTurn = !draft.IsDone && match.IsPlayedHere(chooser);
        bool bothHere = match.IsPlayedHere(0) && match.IsPlayedHere(1);

        heading.text = bothHere ? $"PLAYER {chooser + 1}, PICK YOUR BEAST"
            : isOurTurn ? "PICK YOUR BEAST"
            : "YOUR OPPONENT IS PICKING";

        for (int i = 0; i < buttons.Length; i++)
        {
            Beast beast = roster.beasts[i];
            bool taken = i == draft.firstPick || i == draft.secondPick;
            string owner = !taken ? beast.powerSummary
                : bothHere ? $"PLAYER {(draft.PickOf(0) == i ? 1 : 2)}"
                : match.IsPlayedHere(draft.PickOf(0) == i ? 0 : 1) ? "YOURS" : "OPPONENT'S";

            buttons[i].interactable = isOurTurn && !taken;
            icons[i].color = new Color(1f, 1f, 1f, taken ? Faded : 1f);
            labels[i].text = $"{beast.displayName.ToUpperInvariant()}\n<size=70%>{owner}</size>";
            labels[i].color = taken ? new Color(1f, 1f, 1f, Faded) : beast.design.energyColor;
        }
    }

    private void Build()
    {
        heading = MakeText("Heading", new Vector2(0f, iconSize * 0.5f + headingSize * 1.5f),
            spacing * roster.beasts.Length, headingSize);

        int count = roster.beasts.Length;
        buttons = new Button[count];
        icons = new Image[count];
        labels = new TextMeshProUGUI[count];

        for (int i = 0; i < count; i++)
        {
            int index = i;
            Beast beast = roster.beasts[i];
            float x = (i - (count - 1) * 0.5f) * spacing;

            icons[i] = Make<Image>(beast.displayName, new Vector2(x, 0f), Vector2.one * iconSize);
            icons[i].sprite = beast.design.body;
            buttons[i] = icons[i].gameObject.AddComponent<Button>();
            buttons[i].targetGraphic = icons[i];
            // The icons show what can be had, so the button must not tint them as well
            buttons[i].transition = Selectable.Transition.None;
            buttons[i].onClick.AddListener(() => match.Pick(index));

            labels[i] = MakeText("Name", new Vector2(x, -(iconSize * 0.5f + labelSize * 2f)), spacing, labelSize);
        }
    }

    private TextMeshProUGUI MakeText(string name, Vector2 position, float width, float size)
    {
        var label = Make<TextMeshProUGUI>(name, position, new Vector2(width, size * 3f));
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private T Make<T>(string name, Vector2 position, Vector2 size) where T : Component
    {
        var made = new GameObject(name, typeof(RectTransform)) { layer = gameObject.layer };
        var rect = (RectTransform)made.transform;
        rect.SetParent(transform, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return made.AddComponent<T>();
    }
}
