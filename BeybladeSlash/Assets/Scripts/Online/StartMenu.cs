using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The full screen menu shown until a match begins: host, join, or play alone.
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

    [Header("Waiting for the other player")]
    [SerializeField] private GameObject waiting;
    [SerializeField] private TextMeshProUGUI joinCode;

    [SerializeField] private TextMeshProUGUI status;

    private OnlineSession session;
    private bool isPlaying;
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
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void PlayAlone()
    {
        isAlone = true;
        FindFirstObjectByType<GameManager>().Begin();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isAlone)
            FindFirstObjectByType<GameManager>().Begin();
    }

    private void OnMatchBegan()
    {
        isPlaying = true;
        Refresh();
    }

    private void OnSessionChanged()
    {
        // The session only gets busy while connecting or ending, and neither is playing
        if (session.IsBusy && isPlaying)
        {
            isPlaying = false;
            FindFirstObjectByType<GameManager>().Hold();
        }
        Refresh();
    }

    private void Refresh()
    {
        bool idle = !session.IsOnline && !session.IsBusy;
        bool hosting = session.JoinCode != null && !session.IsBusy;

        panel.SetActive(!isPlaying);
        choices.SetActive(idle);
        waiting.SetActive(hosting);
        joinButton.interactable = !string.IsNullOrWhiteSpace(codeField.text);

        joinCode.text = session.JoinCode;
        // A joined player has nothing to do but wait for the match to begin
        status.text = session.IsOnline && !session.IsBusy && !hosting ? "Joining..." : session.Status;
    }
}
