using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The corner panel to host or join a game. Added to the game at start-up from Resources.
[RequireComponent(typeof(OnlineSession))]
public class OnlineMenu : MonoBehaviour
{
    [SerializeField] private Button hostButton;
    [SerializeField] private TMP_InputField codeField;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TextMeshProUGUI status;

    private OnlineSession session;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var prefab = Resources.Load<OnlineMenu>("OnlineMenu");
        DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        session = GetComponent<OnlineSession>();
        session.Changed += Refresh;
        hostButton.onClick.AddListener(async () => await session.Host());
        joinButton.onClick.AddListener(async () => await session.Join(codeField.text));
        leaveButton.onClick.AddListener(async () => await session.Leave());
        codeField.onValueChanged.AddListener(_ => Refresh());
        Refresh();
    }

    private void Refresh()
    {
        bool offline = !session.IsOnline && !session.IsBusy;
        hostButton.gameObject.SetActive(offline);
        codeField.gameObject.SetActive(offline);
        joinButton.gameObject.SetActive(offline);
        joinButton.interactable = !string.IsNullOrWhiteSpace(codeField.text);
        leaveButton.gameObject.SetActive(session.IsOnline && !session.IsBusy);
        status.text = session.JoinCode != null ? "Join code: " + session.JoinCode : session.Status;
    }
}
