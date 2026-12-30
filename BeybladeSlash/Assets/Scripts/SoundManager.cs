using System.Collections.Generic;
using UnityEngine;

// How much a sound matters, least first. A sound is turned down while a more important one plays.
public enum SoundPriority
{
    Hum,     // a gauge filling
    Surface, // walls and floor scratching
    Power,   // a beast appearing
    Clash,   // beys hitting each other
    Match    // the start and end of a match, which are left as they are and turn nothing down
}

// Gives every sound its own voice, and keeps them from piling up: less important ones are turned
// down, never cut off, and so are older ones of the same importance.
public class SoundManager
{
    public class Voice
    {
        internal AudioSource source;
        internal SoundPriority priority;
        internal bool isLoop;
        internal int order;  // higher started later
        internal float gain; // share of its own volume that is let through

        // The sound's own volume, before it is turned down for others
        public float Volume { get; set; }
    }

    private readonly GameObject owner;
    private readonly SoundSettings settings;
    private readonly List<Voice> voices = new List<Voice>();
    private int started;

    public SoundManager(GameObject owner, SoundSettings settings)
    {
        this.owner = owner;
        this.settings = settings;
    }

    public void Play(AudioClip clip, SoundPriority priority, float volume, float pitch = 1f)
    {
        Voice voice = voices.Find(free => !free.isLoop && !free.source.isPlaying) ?? AddVoice();
        voice.priority = priority;
        voice.order = ++started;
        voice.Volume = volume;
        // Starts already turned down if something more important is playing
        voice.gain = TargetGain(voice);
        voice.source.clip = clip;
        voice.source.pitch = pitch;
        voice.source.volume = volume * voice.gain;
        voice.source.Play();
    }

    // A sound that repeats for as long as its volume is above zero
    public Voice CreateLoop(AudioClip clip, SoundPriority priority)
    {
        Voice voice = AddVoice();
        voice.isLoop = true;
        voice.priority = priority;
        voice.gain = 1f;
        voice.source.clip = clip;
        voice.source.loop = true;
        return voice;
    }

    public void SetLoop(Voice voice, float volume, float pitch)
    {
        voice.Volume = volume;
        voice.source.pitch = pitch;
        voice.source.volume = volume * voice.gain;

        if (volume > 0f && !voice.source.isPlaying)
            voice.source.Play();
        else if (volume <= 0f)
            voice.source.Stop();
    }

    // Once a frame: eases every voice toward the level it should have
    public void Update(float dt)
    {
        foreach (Voice voice in voices)
        {
            if (!voice.source.isPlaying)
                continue;

            float target = TargetGain(voice);
            float time = target < voice.gain ? settings.duckTime : settings.duckRecoverTime;
            voice.gain = Mathf.MoveTowards(voice.gain, target, dt / time);
            voice.source.volume = voice.Volume * voice.gain;

            // Faded right out to make room for newer ones
            if (voice.gain <= 0f && !voice.isLoop)
                voice.source.Stop();
        }
    }

    private float TargetGain(Voice voice)
    {
        if (voice.priority == SoundPriority.Match)
            return 1f;

        int newer = 0;
        foreach (Voice other in voices)
        {
            if (other == voice || other.priority == SoundPriority.Match || !IsHolding(other))
                continue;

            if (other.priority > voice.priority)
                return settings.duckUnderHigher;

            if (other.priority == voice.priority && !voice.isLoop && !other.isLoop && other.order > voice.order)
                newer++;
        }

        if (newer >= settings.maxAlike)
            return 0f;

        return newer > 0 ? settings.duckUnderNewer : 1f;
    }

    // Whether a voice still has enough left to play to keep others down. One that is nearly over
    // lets them start coming back.
    private bool IsHolding(Voice voice)
    {
        AudioSource source = voice.source;
        if (!source.isPlaying)
            return false;

        return voice.isLoop || (source.clip.length - source.time) / source.pitch > settings.duckRecoverTime;
    }

    private Voice AddVoice()
    {
        var voice = new Voice { source = owner.AddComponent<AudioSource>() };
        voice.source.playOnAwake = false;
        voices.Add(voice);
        return voice;
    }
}
