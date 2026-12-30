using System.Linq;
using UnityEngine;

// Decides what is heard during a match and how important it is. SoundManager keeps it all clean.
public class GameSounds : MonoBehaviour
{
    [SerializeField] private SoundSettings settings;
    [SerializeField] private GameManager match;

    private SoundManager sounds;
    private SoundManager.Voice scratchVoice;
    private SoundManager.Voice scratchHardVoice;
    private DraggableLauncher[] launchers;
    private bool isArenaCovered; // the win window hides the beys, so their hits are no longer heard
    private float scratchLevel; // 0 silent to 1 fully faded in
    private float charge;
    private float? clashSpeed;  // of a clash that happened this frame
    private float clashDamage;  // the most either bey lost this frame

    private void Awake()
    {
        sounds = new SoundManager(gameObject, settings);
        scratchVoice = sounds.CreateLoop(settings.scratch, SoundPriority.Surface);
        scratchHardVoice = sounds.CreateLoop(settings.scratchHard, SoundPriority.Surface);
        launchers = match.Beys.Select(bey => bey.GetComponent<DraggableLauncher>()).ToArray();
    }

    // These events are also raised on a device that joined a match, so it hears the same hits
    private void OnEnable()
    {
        ExplosionBounce.Clashed += NoteClash;
        CharacterStatus.DurabilityLost += NoteDamage;
        ExplosionBounce.WallHit += PlayWallHit;
        match.CountedDown += PlayCount;
        MatchEndScreen.Cued += PlayMatchEnd;
        BeyPowerView.Cued += PlayPower;
    }

    private void OnDisable()
    {
        ExplosionBounce.Clashed -= NoteClash;
        CharacterStatus.DurabilityLost -= NoteDamage;
        ExplosionBounce.WallHit -= PlayWallHit;
        match.CountedDown -= PlayCount;
        MatchEndScreen.Cued -= PlayMatchEnd;
        BeyPowerView.Cued -= PlayPower;
    }

    private void NoteClash(Vector2 point, Vector2 normal, float impactSpeed) => clashSpeed = impactSpeed;

    private void NoteDamage(CharacterStatus bey, float loss) => clashDamage = Mathf.Max(clashDamage, loss);

    // A clash and its damage are reported separately, in either order, so the sound waits for both
    private void LateUpdate()
    {
        if (clashSpeed is float speed && !isArenaCovered)
            PlayClash(speed);

        clashSpeed = null;
        clashDamage = 0f;
        sounds.Update(Time.unscaledDeltaTime);
    }

    private void PlayClash(float impactSpeed)
    {
        float strength = Mathf.Clamp01(impactSpeed / settings.clashFullSpeed);
        AudioClip clip = clashDamage > settings.clashLightMaxDamage ? settings.clash : settings.clashLight;
        PlayHit(clip, SoundPriority.Clash, settings.clashVolume * Mathf.Lerp(settings.clashQuietest, 1f, strength));
    }

    private void PlayWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed)
    {
        if (isArenaCovered || impactSpeed < settings.wallMinImpactSpeed)
            return;

        float strength = Mathf.Clamp01(impactSpeed / settings.wallFullSpeed);
        PlayHit(settings.wall, SoundPriority.Surface,
                settings.wallVolume * Mathf.Lerp(settings.wallQuietest, 1f, strength));
    }

    private void PlayPower(BeyPowerCue cue, BeyDesign design)
    {
        if (isArenaCovered)
            return;

        if (cue == BeyPowerCue.Ready)
            sounds.Play(settings.powerReady, SoundPriority.Hum, settings.powerReadyVolume);
        else
            sounds.Play(design.powerSound, SoundPriority.Power, settings.powerVolume);
    }

    private void PlayCount(int count) =>
        sounds.Play(count > 0 ? settings.count : settings.go, SoundPriority.Match, settings.countdownVolume);

    // These are layered, so that each rings out under the next
    private void PlayMatchEnd(MatchEndCue cue, float strength)
    {
        if (cue == MatchEndCue.Bounce)
        {
            PlayHit(settings.rustle, SoundPriority.Match, settings.rustleVolume * Mathf.Lerp(0.4f, 1f, strength));
            return;
        }

        isArenaCovered |= cue == MatchEndCue.Shutters;
        AudioClip clip = cue switch
        {
            MatchEndCue.Finish => settings.finish,
            MatchEndCue.Shutters => settings.shutter,
            MatchEndCue.Winner => settings.winner,
            _ => settings.draw
        };
        sounds.Play(clip, SoundPriority.Match, settings.endVolume);
    }

    // Only beys held on this device scratch: an opponent's aim isn't shown here either
    private void Update()
    {
        DraggableLauncher held = launchers.FirstOrDefault(launcher => launcher.isDragging);
        float step = Time.unscaledDeltaTime / settings.scratchFade;
        scratchLevel = Mathf.MoveTowards(scratchLevel, held != null ? 1f : 0f, step);
        // The last pull is kept while fading out, so that a release doesn't drop the pitch
        if (held != null)
            charge = Mathf.MoveTowards(charge, held.Charge, step);

        float volume = scratchLevel * Mathf.Lerp(settings.scratchVolume.x, settings.scratchVolume.y, charge);
        float pitch = Mathf.Lerp(settings.scratchPitch.x, settings.scratchPitch.y, charge);
        // The two layers cross over without a dip in loudness. A stopped scratch is silent, not merely
        // faint, so that it turns nothing down.
        float soft = scratchLevel > 0f ? volume * Mathf.Cos(charge * Mathf.PI / 2f) : 0f;
        float hard = scratchLevel > 0f ? volume * Mathf.Sin(charge * Mathf.PI / 2f) : 0f;
        sounds.SetLoop(scratchVoice, soft, pitch);
        sounds.SetLoop(scratchHardVoice, hard, pitch);
    }

    private void PlayHit(AudioClip clip, SoundPriority priority, float volume) =>
        sounds.Play(clip, priority, volume, 1f + Random.Range(-settings.pitchJitter, settings.pitchJitter));
}
