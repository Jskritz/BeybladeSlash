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

    // Raised when play starts in a freshly loaded match
    public static event Action Began;

    // Nothing runs until the match begins: no clock, no result and no grabbing
    private bool isRunning;

    // Another device runs the match, and this one only shows the state it is given
    public bool IsRemote { get; set; }

    // Takes over from the local rematch when set
    public Action RematchOverride { get; set; }

    // Whether this device's player controls the bey in that slot
    public bool IsPlayedHere(int slot) => playedHere != null && playedHere(slot);

    private Predicate<int> playedHere;

    private void Awake() => Hold();

    public void Hold()
    {
        isRunning = false;
        playedHere = null;
        AcceptInput(slot => false);
    }

    // Starts the match with both beys played on this device
    public void Begin() => Begin(slot => true);

    // Starts the match with this device playing one bey
    public void Begin(int ownSlot) => Begin(slot => slot == ownSlot);

    private void Begin(Predicate<int> isPlayedHere)
    {
        isRunning = true;
        playedHere = isPlayedHere;
        AcceptInput(isPlayedHere);
        Began?.Invoke();
    }

    private void AcceptInput(Predicate<int> isPlayedHere)
    {
        for (int i = 0; i < beys.Length; i++)
            beys[i].GetComponent<DraggableLauncher>().enabled = isPlayedHere(i);
    }

    public void ApplyState(MatchState next)
    {
        bool wasOver = state.IsOver;
        state = next;
        UpdateTimerText();

        if (state.IsOver && !wasOver)
            EndMatch();
    }

    private void Start()
    {
        durabilities = new float[beys.Length];
        UpdateTimerText();
    }

    private void Update()
    {
        if (isRunning && !IsRemote && !state.IsOver)
            state.elapsed += Time.deltaTime;
    }

    // Checked after all of a frame's hits, so that both beys breaking at once is seen as one event
    private void LateUpdate()
    {
        if (!isRunning || IsRemote || state.IsOver)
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

            if (bey.TryGetComponent(out BeyLauncher body))
                body.enabled = false;
        }

        MatchEnded?.Invoke(state);
    }

    public void RequestRematch()
    {
        if (RematchOverride != null)
            RematchOverride();
        else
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
