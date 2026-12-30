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
    private DraggableLauncher[] launchers;

    private void Awake()
    {
        clashSource = CreateSource(settings.clash);
        wallSource = CreateSource(settings.wall);
        scratchSource = CreateSource(settings.scratch);
        scratchSource.loop = true;
        scratchSource.volume = 0f;
        launchers = match.Beys.Select(bey => bey.GetComponent<DraggableLauncher>()).ToArray();
    }

    // Both events are also raised on a device that joined a match, so it hears the same hits
    private void OnEnable()
    {
        ExplosionBounce.Clashed += PlayClash;
        ExplosionBounce.WallHit += PlayWallHit;
    }

    private void OnDisable()
    {
        ExplosionBounce.Clashed -= PlayClash;
        ExplosionBounce.WallHit -= PlayWallHit;
    }

    private void PlayClash(Vector2 point, Vector2 normal, float impactSpeed)
    {
        float strength = Mathf.Clamp01(impactSpeed / settings.clashFullSpeed);
        PlayHit(clashSource, settings.clashVolume * Mathf.Lerp(settings.clashQuietest, 1f, strength));
    }

    private void PlayWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed)
    {
        if (impactSpeed < settings.wallMinImpactSpeed)
            return;

        float strength = Mathf.Clamp01(impactSpeed / settings.wallFullSpeed);
        PlayHit(wallSource, settings.wallVolume * Mathf.Lerp(settings.wallQuietest, 1f, strength));
    }

    // Only beys held on this device scratch: an opponent's aim isn't shown here either
    private void Update()
    {
        bool isHolding = launchers.Any(launcher => launcher.isDragging);
        float target = isHolding ? settings.scratchVolume : 0f;
        float step = settings.scratchVolume / settings.scratchFade * Time.unscaledDeltaTime;
        scratchSource.volume = Mathf.MoveTowards(scratchSource.volume, target, step);

        if (isHolding && !scratchSource.isPlaying)
            scratchSource.Play();
        else if (!isHolding && scratchSource.volume <= 0f)
            scratchSource.Stop();
    }

    private void PlayHit(AudioSource source, float volume)
    {
        source.volume = volume;
        source.pitch = 1f + Random.Range(-settings.pitchJitter, settings.pitchJitter);
        source.Play();
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        return source;
    }
}
