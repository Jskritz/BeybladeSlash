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

    [SerializeField, Min(0f), Tooltip("Seconds between the last pick and the start of play")]
    private float countdownTime = 3f;

    [SerializeField, Tooltip("One per player. A bey's place in this list is its player slot.")]
    private CharacterStatus[] beys;

    [SerializeField] private BeastRoster roster;

    private MatchState state;
    private float[] durabilities;

    public MatchState State => state;
    public IReadOnlyList<CharacterStatus> Beys => beys;

    public event Action<MatchState> MatchEnded;

    // Raised as the countdown to play starts in a freshly loaded match
    public static event Action Began;

    // Raised with every whole second left in the countdown, and with 0 as play starts
    public event Action<int> CountedDown;

    // Nothing runs until the countdown is over: no clock, no result and no grabbing
    public bool IsRunning { get; private set; }

    // Set during the countdown. Real time, so that a stutter on one device can't put it behind the other.
    private double? playStartsAt;
    private int lastCount;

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
        IsRunning = false;
        playStartsAt = null;
        playedHere = null;
        AcceptInput(slot => false);
    }

    // The pick of beasts that comes before the match
    public BeastDraft Draft { get; private set; }

    // Raised when the draft opens and after every pick
    public static event Action<GameManager> DraftChanged;

    // Takes over from the local pick when set
    public Action<int> PickOverride { get; set; }

    // Opens the draft, with a random player to pick first. The countdown starts once both have picked.
    public void OpenDraft(Predicate<int> isPlayedHere) =>
        ShowDraft(BeastDraft.Open(UnityEngine.Random.Range(0, beys.Length)), isPlayedHere);

    // age is how many seconds ago the draft became like this, on the device that runs the match
    public void ShowDraft(BeastDraft draft, Predicate<int> isPlayedHere, float age = 0f)
    {
        Draft = draft;
        playedHere = isPlayedHere;
        DraftChanged?.Invoke(this);

        if (!draft.IsDone)
            return;

        for (int i = 0; i < beys.Length; i++)
            Equip(i, roster.Get(draft.PickOf(i)));
        BeginCountdown(countdownTime - age);
    }

    // A pick made on this device
    public void Pick(int beast)
    {
        if (!IsPlayedHere(Draft.ChooserSlot))
            return;

        if (PickOverride != null)
            PickOverride(beast);
        else
            Pick(Draft.ChooserSlot, beast);
    }

    public void Pick(int slot, int beast)
    {
        BeastDraft next = Draft;
        if (next.TryPick(slot, beast, roster.beasts.Length))
            ShowDraft(next, playedHere);
    }

    private void Equip(int slot, Beast beast)
    {
        beys[slot].GetComponent<BeyPower>().Equip(beast, roster.powerHoldTime, roster.powerChargeDistance);
        beys[slot].GetComponentInChildren<BeyView>().SetDesign(beast.design);
    }

    private void BeginCountdown(float seconds)
    {
        playStartsAt = Time.realtimeSinceStartupAsDouble + seconds;
        lastCount = int.MaxValue;
        Began?.Invoke();
    }

    private void CountDown(double startsAt)
    {
        int count = Mathf.Max(0, Mathf.CeilToInt((float)(startsAt - Time.realtimeSinceStartupAsDouble)));
        if (count >= lastCount)
            return;

        lastCount = count;
        if (count == 0)
            StartPlay();
        CountedDown?.Invoke(count);
    }

    private void StartPlay()
    {
        playStartsAt = null;
        IsRunning = true;
        AcceptInput(playedHere);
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
        if (playStartsAt is double startsAt)
            CountDown(startsAt);

        if (IsRunning && !IsRemote && !state.IsOver)
            state.elapsed += Time.deltaTime;
    }

    // Checked after all of a frame's hits, so that both beys breaking at once is seen as one event
    private void LateUpdate()
    {
        if (!IsRunning || IsRemote || state.IsOver)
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
