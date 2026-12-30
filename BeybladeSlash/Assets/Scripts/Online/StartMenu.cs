using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The full screen menu shown until a match begins: host, join, or play alone, then the pick of beasts.
// Added to the game at start-up from Resources, and lives across scene loads.
[RequireComponent(typeof(OnlineSession))]
public class StartMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    [Header("Choosing how to play")]
    [SerializeField] private GameObject choices;
    [SerializeField] private Button hostButton;
    [SerializeField] private TMP_InputField codeField;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button aloneButton;

    [SerializeField] private DraftScreen draft;

    [Header("Waiting for the other player")]
    [SerializeField] private GameObject waiting;
    [SerializeField] private TextMeshProUGUI joinCode;

    [SerializeField] private TextMeshProUGUI status;

    private OnlineSession session;
    private bool isPlaying;
    private GameManager drafting; // the match whose beasts are being picked
    private bool isAlone; // chosen for the rest of the run, so rematches start straight away

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var prefab = Resources.Load<StartMenu>("StartMenu");
        DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        session = GetComponent<OnlineSession>();
        session.Changed += OnSessionChanged;
        GameManager.Began += OnMatchBegan;
        GameManager.DraftChanged += OnDraftChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;

        hostButton.onClick.AddListener(async () => await session.Host());
        joinButton.onClick.AddListener(async () => await session.Join(codeField.text));
        aloneButton.onClick.AddListener(PlayAlone);
        codeField.onValueChanged.AddListener(_ => Refresh());
        Refresh();
    }

    private void OnDestroy()
    {
        GameManager.Began -= OnMatchBegan;
        GameManager.DraftChanged -= OnDraftChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void PlayAlone()
    {
        isAlone = true;
        DraftAlone();
    }

    private static void DraftAlone() => FindFirstObjectByType<GameManager>().OpenDraft(slot => true);

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isAlone)
            DraftAlone();
    }

    // A rematch opens a new draft over the match that was playing
    private void OnDraftChanged(GameManager match)
    {
        drafting = match;
        isPlaying = false;
        Refresh();
    }

    private void OnMatchBegan()
    {
        drafting = null;
        isPlaying = true;
        Refresh();
    }

    private void OnSessionChanged()
    {
        // The session only gets busy while connecting or ending, and neither is playing
        if (session.IsBusy && (isPlaying || drafting != null))
        {
            isPlaying = false;
            drafting = null;
            FindFirstObjectByType<GameManager>().Hold();
        }
        Refresh();
    }

    private void Refresh()
    {
        bool picking = drafting != null;
        bool idle = !session.IsOnline && !session.IsBusy && !picking;
        bool hosting = session.JoinCode != null && !session.IsBusy && !picking;

        panel.SetActive(!isPlaying);
        choices.SetActive(idle);
        waiting.SetActive(hosting);
        if (picking)
            draft.Show(drafting);
        else
            draft.Hide();
        joinButton.interactable = !string.IsNullOrWhiteSpace(codeField.text);

        joinCode.text = session.JoinCode;
        // A joined player has nothing to do but wait for the match to begin
        status.text = session.IsOnline && !session.IsBusy && !hosting && !picking ? "Joining..." : session.Status;
    }
}
