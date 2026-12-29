using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Runs the match: owns its state, keeps the clock and ends it. The rules are in MatchRules.
public class GameManager : MonoBehaviour
{
    public float gameDuration = 180f; // 3 minutes in seconds
    public TextMeshProUGUI timerText; // Assign in the Inspector

    [SerializeField, Tooltip("One per player. A bey's place in this list is its player slot.")]
    private CharacterStatus[] beys;

    private MatchState state;
    private float[] durabilities;

    public MatchState State => state;
    public IReadOnlyList<CharacterStatus> Beys => beys;

    public event Action<MatchState> MatchEnded;

    private void Start()
    {
        durabilities = new float[beys.Length];
        UpdateTimerText();
    }

    private void Update()
    {
        if (!state.IsOver)
            state.elapsed += Time.deltaTime;
    }

    // Checked after all of a frame's hits, so that both beys breaking at once is seen as one event
    private void LateUpdate()
    {
        if (state.IsOver)
            return;

        for (int i = 0; i < beys.Length; i++)
            durabilities[i] = beys[i].Durability;

        state = MatchRules.Evaluate(state, gameDuration, durabilities);
        UpdateTimerText();

        if (state.IsOver)
            EndMatch();
    }

    // The beys keep moving, but can no longer be launched or damaged
    private void EndMatch()
    {
        foreach (CharacterStatus bey in beys)
        {
            bey.LockDurability();

            if (bey.TryGetComponent(out DraggableLauncher launcher))
                launcher.enabled = false;
        }

        MatchEnded?.Invoke(state);
    }

    public void RequestRematch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateTimerText()
    {
        if (timerText != null)
        {
            float timeLeft = Mathf.Max(0f, gameDuration - state.elapsed);
            int minutes = Mathf.FloorToInt(timeLeft / 60f);
            int seconds = Mathf.FloorToInt(timeLeft % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }
}
