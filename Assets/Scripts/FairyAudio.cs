using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// All game audio is generated from code (procedural audio), so there are no sound files to license.
// Music: a looping music-box melody over a soft pad. Ambience: wind and crickets.
// Voices: short vowel-like "syllables" (like The Sims), one pitch per fairy.
// Other scripts play sounds with:   FairyAudio.Play("pickup");
public class FairyAudio : MonoBehaviour
{
    public static FairyAudio Instance;

    const int Rate = 22050;           // samples per second (low = smaller and faster in WebGL)
    const float MusicVolume = 0.35f;

    AudioSource music, ambience, effects, voice;
    Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    System.Random random = new System.Random(5);   // same sound every time
    float musicTarget = MusicVolume;
    bool muted;
    int letters;

    // ---------- startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("FairyAudio").AddComponent<FairyAudio>();
    }

    public static void Play(string clipName, float volume = 1f)
    {
        if (Instance == null || !Instance.clips.ContainsKey(clipName)) return;
        Instance.effects.PlayOneShot(Instance.clips[clipName], volume);
    }

    // called by the dialogue box for every letter that appears
    public static void Babble(string who, char letter)
    {
        if (Instance == null || !char.IsLetter(letter)) return;
        if (++Instance.letters % 2 != 0) return;   // one tinkle for every two letters

        int note = char.ToLower(letter) % 5;       // each letter picks one of 5 notes, so words make little tunes

        // every fairy has her own height: gardener is the brightest, potion keeper the deepest
        float pitch = who.Contains("Gardener") ? 1.5f : who.Contains("Explorer") ? 1f : who.Contains("Potion") ? 0.75f : 1.125f;
        if (Instance.letters % 12 == 0) pitch *= 2f;   // an extra high twinkle now and then

        Instance.voice.pitch = pitch * Random.Range(0.99f, 1.01f);
        Instance.voice.PlayOneShot(Instance.clips["voice" + note], 0.45f);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);   // the music keeps playing when the scene changes

        music = NewSource(true, 0f);     // fades in
        ambience = NewSource(true, 0.25f);
        effects = NewSource(false, 0.8f);
        voice = NewSource(false, 0.6f);

        music.clip = BuildMusic();
        ambience.clip = BuildAmbience();
        BuildEffects();
        BuildVoices();

        music.Play();
        ambience.Play();
    }

    void OnEnable()
    {
        GameProgress.OnCollected += OnCollected;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        GameProgress.OnCollected -= OnCollected;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    AudioSource NewSource(bool loop, float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.loop = loop;
        source.volume = volume;
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D sound
        return source;
    }

    // ---------- reacting to the game ----------

    void OnCollected(string id)
    {
        Play(GameProgress.HasAll ? "fanfare" : "pickup");
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool ending = scene.name == GameProgress.WelcomeScene;
        musicTarget = ending ? 0.5f : MusicVolume;   // the music swells in the ending
        if (ending) Play("fanfare");
    }

    void Update()
    {
        // fade the music towards its target volume
        music.volume = Mathf.MoveTowards(music.volume, musicTarget, Time.unscaledDeltaTime * 0.15f);

        Keyboard key = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (key != null)
        {
            if (key.mKey.wasPressedThisFrame)
            {
                muted = !muted;
                AudioListener.volume = muted ? 0f : 1f;
            }
            if (key.eKey.wasPressedThisFrame) Play("interact", 0.4f);
            if (key.qKey.wasPressedThisFrame) Play("drop", 0.7f);
            if (key.vKey.wasPressedThisFrame) Play("switch", 0.6f);
            if (key.lKey.wasPressedThisFrame) Play("click", 0.6f);
        }

        // a click while the mouse is free = a button press in a menu
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            Play("click", 0.6f);
    }

    // ---------- music ----------

    static float Freq(int midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69) / 12f);   // each 12 notes = one octave = double the frequency
    }

    AudioClip BuildMusic()
    {
        float beat = 60f / 72f;                                   // 72 beats per minute
        int bars = 8;
        float[] buf = new float[Mathf.RoundToInt(bars * 4 * beat * Rate)];

        // chords as MIDI notes: Am, F, C, G (two bars each)
        int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };
        int[] pattern = { 0, 1, 2, 1, 2, 1, 0, 1 };               // which chord note the arpeggio plays
        int[] scale = { 0, 2, 4, 7, 9 };                          // C pentatonic: every note sounds nice

        for (int c = 0; c < 4; c++)
        {
            float start = c * 8 * beat;
            int[] chord = chords[c];

            foreach (int note in chord) Pad(buf, start, 8 * beat, Freq(note - 12), 0.09f);
            Bass(buf, start, Freq(chord[0] - 24), 0.22f);
            Bass(buf, start + 4 * beat, Freq(chord[0] - 24), 0.18f);

            for (int i = 0; i < 16; i++)                          // 16 eighth notes per chord
            {
                float t = start + i * beat * 0.5f;
                if (random.NextDouble() < 0.15) continue;         // a rest, so it breathes
                Bell(buf, t, Freq(chord[pattern[i % 8]] + 12), 0.07f, 3.5f, 2f);

                if (i % 4 == 0 && random.NextDouble() < 0.6)      // a little melody on top
                    Bell(buf, t, Freq(72 + scale[random.Next(5)] + 12 * random.Next(2)), 0.1f, 3f, 2.5f);
            }
        }

        Normalize(buf, 0.8f);
        AudioClip clip = AudioClip.Create("Music", buf.Length, 1, Rate, false);
        clip.SetData(buf, 0);
        return clip;
    }

    // ---------- ambience ----------

    AudioClip BuildAmbience()
    {
        int n = Rate * 12, fade = Rate;
        float[] raw = new float[n + fade];
        float low = 0f;

        for (int i = 0; i < raw.Length; i++)
        {
            float t = i / (float)Rate;
            float white = (float)random.NextDouble() * 2f - 1f;
            low += 0.03f * (white - low);                         // low-pass filter: noise becomes soft wind
            float gust = 0.65f + 0.2f * Mathf.Sin(2f * Mathf.PI * t / 6f) + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 4f);
            raw[i] = low * gust;
        }

        // make the loop seamless: blend the extra end part into the start
        float[] loop = new float[n];
        for (int i = 0; i < n; i++)
            loop[i] = i < fade ? raw[i] * (i / (float)fade) + raw[n + i] * (1f - i / (float)fade) : raw[i];
        Normalize(loop, 0.5f);

        // crickets: three short beeps each
        for (int c = 0; c < 6; c++)
        {
            float start = (float)random.NextDouble() * 10f;
            float pitch = 4200f + random.Next(0, 400);
            for (int p = 0; p < 3; p++)
            {
                int s0 = Mathf.RoundToInt((start + p * 0.07f) * Rate);
                int len = Mathf.RoundToInt(0.035f * Rate);
                for (int i = 0; i < len; i++)
                    loop[(s0 + i) % n] += Mathf.Sin(2f * Mathf.PI * pitch * i / Rate) * Mathf.Sin(Mathf.PI * i / len) * 0.06f;
            }
        }

        AudioClip clip = AudioClip.Create("Ambience", n, 1, Rate, false);
        clip.SetData(loop, 0);
        return clip;
    }

    // ---------- fairy voices ----------



    // ---------- fairy voices ----------

    void BuildVoices()
    {
        // 5 notes of a pentatonic scale (C D E G A), so any mix of them sounds happy
        Chime("voice0", 84);
        Chime("voice1", 86);
        Chime("voice2", 88);
        Chime("voice3", 91);
        Chime("voice4", 93);
    }

    // a tiny sparkly chirp: it starts a little flat and slides up, with bright overtones that vanish fast
    void Chime(string clipName, int midi)
    {
        float f = Freq(midi);
        Make(clipName, 0.14f, b =>
        {
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float glide = 1f - 0.08f * Mathf.Exp(-t * 60f);                   // the little chirp upwards
                float shimmer = 1f + 0.01f * Mathf.Sin(2f * Mathf.PI * 7f * t);   // a soft wobble
                phase += 2f * Mathf.PI * f * glide * shimmer / Rate;

                float env = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 22f);        // quick fade in, fast fade out
                float v = Mathf.Sin(phase)
                        + 0.35f * Mathf.Sin(phase * 2f) * Mathf.Exp(-t * 30f)
                        + 0.2f * Mathf.Sin(phase * 5.04f) * Mathf.Exp(-t * 50f);   // the "sparkle" on top
                b[i] = v * env;
            }
        });
    }

    // ---------- sound effects ----------

    void BuildEffects()
    {
        // general
        Make("interact", 1.2f, b => { Bell(b, 0f, 880f, 0.6f, 5f, 1f); Bell(b, 0.07f, 1318.5f, 0.5f, 5f, 1f); });
        Make("click", 0.4f, b => Bell(b, 0f, 1760f, 0.7f, 14f, 0.3f));

        Make("pickup", 2.5f, b =>
        {
            int[] notes = { 84, 88, 91, 96 };                     // C E G C, going up
            for (int i = 0; i < 4; i++) Bell(b, i * 0.09f, Freq(notes[i]), 0.5f, 3f, 2f);
        });

        Make("fanfare", 6f, b =>
        {
            int[] chord = { 60, 64, 67 };
            foreach (int note in chord) Pad(b, 0f, 2.5f, Freq(note), 0.12f);
            int[] notes = { 72, 76, 79, 84, 88, 91, 96 };
            for (int i = 0; i < notes.Length; i++) Bell(b, 0.1f + i * 0.14f, Freq(notes[i]), 0.5f, 2.2f, 3f);
        });

        Make("drop", 0.4f, b =>
        {
            float phase = 0f;
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(200f, 70f, t / 0.25f) / Rate;   // pitch slides down
                float noise = i < 400 ? (float)random.NextDouble() * 0.4f : 0f;    // a tiny tick at the start
                b[i] = (Mathf.Sin(phase) + noise) * Mathf.Exp(-t * 14f);
            }
        });

        Make("switch", 0.6f, b => Hiss(b, 0f, 0.5f, 1f, 0.05f, 0.4f, 0f, true));

        // potion quest
        Make("pop", 0.3f, b => Plop(b, 0f, 500f, 900f, 0.08f, 1f));

        Make("splash", 0.7f, b =>
        {
            Hiss(b, 0f, 0.4f, 1f, 0.5f, 0.1f, 6f, false);
            Plop(b, 0.03f, 250f, 120f, 0.15f, 0.9f);
        });

        Make("bubbles", 1.8f, b =>
        {
            for (int i = 0; i < 8; i++)
            {
                float f = 250f + (float)random.NextDouble() * 300f;
                Plop(b, (float)random.NextDouble() * 1.4f, f, f * 2f, 0.1f, 0.6f);
            }
        });

        Make("fizzle", 1.8f, b =>
        {
            Hiss(b, 0f, 1.4f, 0.8f, 0.5f, 0.15f, 2.5f, false);
            for (int i = 0; i < 40; i++)                                              // crackles
                Hiss(b, 0.05f + (float)random.NextDouble() * 1.2f, 0.012f, 1f, 0.9f, 0.9f, 3f, false);
            Plop(b, 0f, 420f, 140f, 0.5f, 0.7f);                                     // a sad slide down
        });

        Make("brewed", 4.5f, b =>
        {
            for (int i = 0; i < 12; i++)
            {
                float f = 300f + (float)random.NextDouble() * 400f;
                Plop(b, i * 0.1f, f, f * 2f, 0.1f, 0.5f);
            }
            int[] notes = { 72, 79, 84, 88, 91, 96 };
            for (int i = 0; i < notes.Length; i++) Bell(b, 0.5f + i * 0.15f, Freq(notes[i]), 0.5f, 2.2f, 3f);
            Pad(b, 0.5f, 2f, Freq(60), 0.1f);
        });

        // gardener quest
        Make("fill", 1f, b =>
        {
            Hiss(b, 0f, 0.7f, 0.5f, 0.3f, 0.1f, 2f, false);
            for (int i = 0; i < 4; i++) Plop(b, i * 0.15f, 190f, 110f, 0.12f, 0.9f);   // glug glug
        });

        Make("pour", 1.6f, b =>
        {
            Hiss(b, 0f, 1.4f, 1f, 0.25f, 0.25f, 0f, true);                            // a stream of water
            for (int i = 0; i < 8; i++)
                Plop(b, 0.2f + (float)random.NextDouble() * 1.1f, 800f, 1500f, 0.04f, 0.25f);   // drops
        });

        Make("bloom", 2.2f, b =>
        {
            int[] scale = { 0, 2, 4, 7, 9 };
            for (int i = 0; i < 9; i++)                                               // sparkles
                Bell(b, i * 0.07f, Freq(84 + scale[random.Next(5)] + 12 * random.Next(2)), 0.4f, 6f, 1.2f);
        });

        // explorer quest
        Make("found", 2f, b =>
        {
            int[] notes = { 76, 83, 88, 95 };
            for (int i = 0; i < 4; i++) Bell(b, i * 0.07f, Freq(notes[i]), 0.5f, 4f, 1.6f);
        });
    }

    void Make(string clipName, float seconds, System.Action<float[]> fill)
    {
        float[] b = new float[Mathf.RoundToInt(seconds * Rate)];
        fill(b);
        Normalize(b, 0.7f);
        AudioClip clip = AudioClip.Create(clipName, b.Length, 1, Rate, false);
        clip.SetData(b, 0);
        clips[clipName] = clip;
    }

    // ---------- instruments (each one adds its sound into a buffer) ----------

    // a music-box / bell: a sine wave plus higher overtones that fade quickly
    static void Bell(float[] buf, float start, float freq, float amp, float decay, float tail)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt(tail * Rate);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 300f);   // quick fade-in avoids a click
            float w = 2f * Mathf.PI * freq * t;
            float v = Mathf.Sin(w)
                    + 0.35f * Mathf.Sin(w * 2.76f) * Mathf.Exp(-t * 6f)
                    + 0.15f * Mathf.Sin(w * 5.4f) * Mathf.Exp(-t * 10f);
            buf[(s0 + i) % buf.Length] += v * env * amp;                   // % = wraps around, so the loop is seamless
        }
    }

    // a bubble: a sine wave whose pitch climbs quickly and fades out
    static void Plop(float[] buf, float start, float f0, float f1, float duration, float amp)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt(duration * Rate);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / Rate;
            float env = Mathf.Exp(-t * 4f) * Mathf.Min(1f, i / 60f);
            buf[(s0 + i) % buf.Length] += Mathf.Sin(phase) * env * amp;
        }
    }

    // filtered noise: water, splashes, fizzing. k is how open the filter is (small = dull, big = bright)
    void Hiss(float[] buf, float start, float duration, float amp, float k0, float k1, float decay, bool swell)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt(duration * Rate);
        float low = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float white = (float)random.NextDouble() * 2f - 1f;
            low += Mathf.Lerp(k0, k1, t) * (white - low);
            float env = swell ? Mathf.Pow(Mathf.Sin(Mathf.PI * t), 2f) : Mathf.Exp(-t * decay);   // swell = fade in and out
            env *= Mathf.Min(1f, i / 100f) * Mathf.Min(1f, (n - i) / 100f);
            buf[(s0 + i) % buf.Length] += low * env * amp;
        }
    }

    // a soft pad: two slightly detuned sine waves make a gentle shimmer
    static void Pad(float[] buf, float start, float duration, float freq, float amp)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt((duration + 1.5f) * Rate);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Min(1f, t / 1.2f) * (t < duration ? 1f : Mathf.Max(0f, 1f - (t - duration) / 1.5f));
            float w = 2f * Mathf.PI * freq * t;
            float v = Mathf.Sin(w) + 0.6f * Mathf.Sin(w * 1.004f) + 0.25f * Mathf.Sin(w * 2f);
            buf[(s0 + i) % buf.Length] += v * env * amp;
        }
    }

    static void Bass(float[] buf, float start, float freq, float amp)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt(3.5f * Rate);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * 1.2f) * Mathf.Min(1f, t * 50f);
            float w = 2f * Mathf.PI * freq * t;
            buf[(s0 + i) % buf.Length] += (Mathf.Sin(w) + 0.3f * Mathf.Sin(w * 2f)) * env * amp;
        }
    }

    // scale the whole buffer so the loudest sample equals "peak"
    static void Normalize(float[] buf, float peak)
    {
        float max = 0.0001f;
        foreach (float s in buf) max = Mathf.Max(max, Mathf.Abs(s));
        float gain = peak / max;
        for (int i = 0; i < buf.Length; i++) buf[i] *= gain;
    }
}