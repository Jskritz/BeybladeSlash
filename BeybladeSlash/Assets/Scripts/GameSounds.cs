using System.Linq;
using UnityEngine;

// Plays the match's sound effects. Each kind of sound has one source, so a new hit cuts off the
// last one of its kind instead of piling up on it.
public class GameSounds : MonoBehaviour
{
    [SerializeField] private SoundSettings settings;
    [SerializeField] private GameManager match;

    private AudioSource clashSource;
    private AudioSource wallSource;
    private AudioSource scratchSource;
    private AudioSource scratchHardSource;
    private AudioSource endSource;
    private AudioSource rustleSource;
    private AudioSource powerSource;
    private DraggableLauncher[] launchers;
    private bool isArenaCovered; // the win window hides the beys, so their hits are no longer heard
    private float scratchLevel; // 0 silent to 1 fully faded in
    private float charge;
    private float? clashSpeed;  // of a clash that happened this frame
    private float clashDamage;  // the most either bey lost this frame

    private void Awake()
    {
        clashSource = CreateSource(settings.clash);
        wallSource = CreateSource(settings.wall);
        scratchSource = CreateLoop(settings.scratch);
        scratchHardSource = CreateLoop(settings.scratchHard);
        endSource = CreateSource(null);
        rustleSource = CreateSource(settings.rustle);
        powerSource = CreateSource(null);
        launchers = match.Beys.Select(bey => bey.GetComponent<DraggableLauncher>()).ToArray();
    }

    // These events are also raised on a device that joined a match, so it hears the same hits
    private void OnEnable()
    {
        ExplosionBounce.Clashed += NoteClash;
        CharacterStatus.DurabilityLost += NoteDamage;
        ExplosionBounce.WallHit += PlayWallHit;
        MatchEndScreen.Cued += PlayMatchEnd;
        BeyPowerView.Cued += PlayPower;
    }

    private void OnDisable()
    {
        ExplosionBounce.Clashed -= NoteClash;
        CharacterStatus.DurabilityLost -= NoteDamage;
        ExplosionBounce.WallHit -= PlayWallHit;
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
    }

    private void PlayClash(float impactSpeed)
    {
        float strength = Mathf.Clamp01(impactSpeed / settings.clashFullSpeed);
        AudioClip clip = clashDamage > settings.clashLightMaxDamage ? settings.clash : settings.clashLight;
        PlayHit(clashSource, clip, settings.clashVolume * Mathf.Lerp(settings.clashQuietest, 1f, strength));
    }

    private void PlayWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed)
    {
        if (isArenaCovered || impactSpeed < settings.wallMinImpactSpeed)
            return;

        float strength = Mathf.Clamp01(impactSpeed / settings.wallFullSpeed);
        PlayHit(wallSource, settings.wall, settings.wallVolume * Mathf.Lerp(settings.wallQuietest, 1f, strength));
    }

    // Layered, so that one bey's power doesn't cut off the other's
    private void PlayPower(BeyPowerCue cue, BeyDesign design)
    {
        if (isArenaCovered)
            return;

        if (cue == BeyPowerCue.Ready)
            powerSource.PlayOneShot(settings.powerReady, settings.powerReadyVolume);
        else
            powerSource.PlayOneShot(design.powerSound, settings.powerVolume);
    }

    // These are layered, so that each rings out under the next
    private void PlayMatchEnd(MatchEndCue cue, float strength)
    {
        if (cue == MatchEndCue.Bounce)
        {
            PlayHit(rustleSource, settings.rustle, settings.rustleVolume * Mathf.Lerp(0.4f, 1f, strength));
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
        endSource.PlayOneShot(clip, settings.endVolume);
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
        // The two layers cross over without a dip in loudness
        UpdateLoop(scratchSource, volume * Mathf.Cos(charge * Mathf.PI / 2f), pitch);
        UpdateLoop(scratchHardSource, volume * Mathf.Sin(charge * Mathf.PI / 2f), pitch);
    }

    private void UpdateLoop(AudioSource source, float volume, float pitch)
    {
        source.volume = volume;
        source.pitch = pitch;

        if (scratchLevel > 0f && !source.isPlaying)
            source.Play();
        else if (scratchLevel <= 0f)
            source.Stop();
    }

    private void PlayHit(AudioSource source, AudioClip clip, float volume)
    {
        source.clip = clip;
        source.volume = volume;
        source.pitch = 1f + Random.Range(-settings.pitchJitter, settings.pitchJitter);
        source.Play();
    }

    private AudioSource CreateLoop(AudioClip clip)
    {
        AudioSource source = CreateSource(clip);
        source.loop = true;
        return source;
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        return source;
    }
}
