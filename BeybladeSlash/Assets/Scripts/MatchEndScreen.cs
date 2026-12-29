using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Announces the result, marks the winning bey and offers a rematch
public class MatchEndScreen : MonoBehaviour
{
    [SerializeField] private GameManager match;
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private RectTransform winnerLabel;
    [SerializeField] private Button rematchButton;

    [SerializeField, Tooltip("World units above the middle of the winning bey")]
    private float winnerLabelHeight = 1.2f;

    private Transform winner;

    private void Awake() => panel.SetActive(false);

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
        bool won = state.outcome == MatchOutcome.Win;
        winner = won ? match.Beys[state.winner].transform : null;
        winnerLabel.gameObject.SetActive(won);
        title.text = won ? "KNOCKOUT" : "DRAW";
        panel.SetActive(true);
        FollowWinner();
    }

    private void LateUpdate() => FollowWinner();

    private void FollowWinner()
    {
        if (winner != null)
            winnerLabel.position = KeepOnScreen(
                Camera.main.WorldToScreenPoint(winner.position + Vector3.up * winnerLabelHeight));
    }

    // The nearest position at which the whole label is visible. Its pivot is its middle.
    private Vector2 KeepOnScreen(Vector2 position)
    {
        Vector2 half = Vector2.Scale(winnerLabel.rect.size, winnerLabel.lossyScale) * 0.5f;
        return new Vector2(
            Mathf.Clamp(position.x, half.x, Screen.width - half.x),
            Mathf.Clamp(position.y, half.y, Screen.height - half.y));
    }
}
