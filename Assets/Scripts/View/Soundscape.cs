using System;
using UnityEngine;

namespace DK
{
    public enum Sfx
    {
        Pick,
        Rubble,
        Coins,
        HeartBeat,
        Clash,
        Thud,
        Alarm,
        Zap,
        Heal,
        Summon,
        Slap,
        Grab,
        Build,
        Click,
        Portal,
        Whistle,
        Victory,
        Defeat,
        Trap,
        Fire,
        Horn,
        Learned,
        Bell,
    }

    /// <summary>
    /// Every sound in the game, worked out sample by sample at startup. Nothing is loaded, so
    /// nothing has to be licensed or downloaded, and the whole bank is about the size of one
    /// short recording.
    /// </summary>
    public class Soundscape : MonoBehaviour
    {
        const int Rate = 22050;
        const int Voices = 14;

        static AudioClip[] _bank;
        static AudioClip _drone, _calm, _march, _doom, _box;

        readonly AudioSource[] _voices = new AudioSource[Voices];
        readonly float[] _lastPlayed = new float[Enum.GetValues(typeof(Sfx)).Length];
        AudioSource _ambient;
        CameraRig _rig;
        int _next;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("dk.volume", 0.7f);
            set
            {
                PlayerPrefs.SetFloat("dk.volume", value);
                AudioListener.volume = value;
            }
        }

        /// <summary>Whether anything is played over the drone, which is a sound of the place and always there.</summary>
        public static bool Music
        {
            get => PlayerPrefs.GetInt("dk.music", 1) == 1;
            set => PlayerPrefs.SetInt("dk.music", value ? 1 : 0);
        }

        AudioSource _lute, _drums, _horns;

        /// <summary>
        /// How tense it is, 0 to 1. A lute while nothing is happening, drums once there is a raid,
        /// and horns over the drums when it is the heart they are after.
        /// </summary>
        public float Dread;

        public void Configure(CameraRig rig)
        {
            _rig = rig;
            AudioListener.volume = Volume;
            if (_bank == null) Compose();

            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }

            if (Lang.Sweet)
            {
                if (_box == null) _box = MusicBox();
                _ambient = Looped(_box);
                return;
            }

            _ambient = Looped(_drone);
            // All started together and never stopped, so that they stay in step with each other.
            _lute = Looped(_calm);
            _drums = Looped(_march);
            _horns = Looped(_doom);
        }

        AudioSource Looped(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.Play();
            return source;
        }

        void Update()
        {
            if (_lute == null)
            {
                // The candy look has one tune, and only hurries a little when there are guests.
                _ambient.volume = Mathf.MoveTowards(_ambient.volume, Music ? 0.30f : 0f, Time.unscaledDeltaTime * 0.3f);
                _ambient.pitch = Mathf.MoveTowards(_ambient.pitch, 1f + Dread * 0.12f, Time.unscaledDeltaTime * 0.04f);
                return;
            }

            _ambient.volume = Mathf.MoveTowards(_ambient.volume, 0.34f + Dread * 0.26f, Time.unscaledDeltaTime * 0.15f);
            _ambient.pitch = Mathf.MoveTowards(_ambient.pitch, 1f + Dread * 0.06f, Time.unscaledDeltaTime * 0.02f);

            float on = Music ? 1f : 0f;
            _lute.volume = on * 0.30f * Mathf.Clamp01(1f - Dread * 2.5f);
            _drums.volume = on * 0.42f * Mathf.Clamp01(Dread * 2f);
            _horns.volume = on * 0.34f * Mathf.Clamp01(Dread * 2f - 1f);
        }

        /// <summary>Heard from where the camera is looking: quieter and to one side when it is elsewhere.</summary>
        public void Play(Sfx sound, Vector3 at, float volume = 1f)
        {
            var away = at - _rig.transform.position;
            float reach = 7f + _rig.Distance * 0.6f;
            float near = Mathf.Clamp01(1f - away.magnitude / reach);
            if (near <= 0.01f) return;

            Emit(sound, volume * near, Mathf.Clamp(Vector3.Dot(away, _rig.transform.right) / 9f, -0.8f, 0.8f), 0.09f);
        }

        /// <summary>Heard everywhere: alarms, buttons, the end of the run.</summary>
        public void Play(Sfx sound, float volume = 1f) => Emit(sound, volume, 0f, 0f);

        void Emit(Sfx sound, float volume, float pan, float wobble)
        {
            // Six imps striking on one frame is one loud imp, not six.
            if (Time.unscaledTime - _lastPlayed[(int)sound] < 0.035f) return;
            _lastPlayed[(int)sound] = Time.unscaledTime;

            var voice = _voices[_next];
            _next = (_next + 1) % Voices;
            // Nothing clashes, howls or tolls among sweets.
            if (Lang.Sweet)
                sound = sound == Sfx.Clash || sound == Sfx.Slap ? Sfx.Grab : sound == Sfx.Alarm || sound == Sfx.Horn ? Sfx.Whistle : sound == Sfx.Defeat ? Sfx.Learned : sound;
            voice.clip = _bank[(int)sound];
            voice.volume = volume;
            voice.panStereo = pan;
            voice.pitch = (Lang.Sweet ? 1.35f : 1f) + UnityEngine.Random.Range(-wobble, wobble);
            voice.Play();
        }

        // ---------------------------------------------------------------- composing

        static uint _noise = 2463534242;

        static float White()
        {
            _noise ^= _noise << 13;
            _noise ^= _noise >> 17;
            _noise ^= _noise << 5;
            return _noise / 2147483648f - 1f;
        }

        static float Sin(float hz, float t) => Mathf.Sin(6.2831853f * hz * t);

        static AudioClip Clip(string name, float seconds, Func<float, float> wave, float loudness)
        {
            var data = new float[(int)(seconds * Rate)];
            float peak = 0.0001f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = wave(i / (float)Rate);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            int tail = Mathf.Min(data.Length, Rate / 50);
            for (int i = 0; i < data.Length; i++)
            {
                data[i] *= loudness / peak;
                int left = data.Length - i;
                if (left < tail) data[i] *= left / (float)tail;
            }

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clip;
        }

        static void Compose()
        {
            _bank = new AudioClip[Enum.GetValues(typeof(Sfx)).Length];
            void Set(Sfx id, float seconds, float loudness, Func<float, float> wave) =>
                _bank[(int)id] = Clip(id.ToString(), seconds, wave, loudness);

            float lp = 0f, lp2 = 0f;

            // Steel on stone: a few inharmonic partials and a click.
            Set(Sfx.Pick, 0.22f, 0.34f, t => White() * Mathf.Exp(-t * 190f) * 0.8f
                + (Sin(2310f, t) + 0.7f * Sin(3170f, t) + 0.5f * Sin(4470f, t)) * Mathf.Exp(-t * 34f) * 0.4f
                + Sin(190f, t) * Mathf.Exp(-t * 60f));

            lp = 0f;
            Set(Sfx.Rubble, 0.9f, 0.62f, t =>
            {
                float grit = White();
                lp += (grit - lp) * (0.05f + 0.22f * Mathf.Exp(-t * 7f));
                float knocks = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 41f) * Mathf.Sin(t * 67f)), 6f);
                return lp * (Mathf.Exp(-t * 5f) + knocks * Mathf.Exp(-t * 3.5f) * 1.8f) + Sin(62f - t * 20f, t) * Mathf.Exp(-t * 9f) * 0.5f;
            });

            Set(Sfx.Coins, 0.5f, 0.34f, t =>
            {
                float sum = 0f;
                for (int i = 0; i < 6; i++)
                {
                    float at = t - i * 0.043f - (i % 3) * 0.012f;
                    if (at < 0f) continue;
                    float hz = 3300f + (i * 977) % 1900;
                    sum += (Sin(hz, at) + 0.6f * Sin(hz * 1.52f, at)) * Mathf.Exp(-at * 27f) * (1f - i * 0.1f);
                }

                return sum;
            });

            Set(Sfx.HeartBeat, 0.62f, 0.85f, t =>
            {
                float a = Mathf.Sin(6.2831853f * (52f * t - 26f * t * t)) * Mathf.Exp(-t * 15f);
                float b = t - 0.2f;
                return b < 0f ? a : a + 0.7f * Mathf.Sin(6.2831853f * (46f * b - 22f * b * b)) * Mathf.Exp(-b * 15f);
            });

            Set(Sfx.Clash, 0.42f, 0.30f, t => White() * Mathf.Exp(-t * 130f)
                + (Sin(1720f, t) + 0.8f * Sin(2590f, t) + 0.7f * Sin(3910f, t) + 0.4f * Sin(5230f, t)) * Mathf.Exp(-t * 13f) * 0.42f);

            lp = 0f;
            Set(Sfx.Thud, 0.26f, 0.58f, t =>
            {
                lp += (White() - lp) * 0.13f;
                return lp * Mathf.Exp(-t * 24f) * 2f + Sin(105f - t * 170f, t) * Mathf.Exp(-t * 17f);
            });

            // A horn over the wall: two notes, brassy, a little out of tune with itself.
            Set(Sfx.Alarm, 2.3f, 0.5f, t =>
            {
                float hz = t < 0.75f ? 146.8f : 220f;
                float at = t < 0.75f ? t : t - 0.75f;
                float env = Mathf.Min(1f, at * 11f) * (t < 0.75f ? Mathf.Clamp01((0.75f - t) * 14f) : Mathf.Exp(-at * 1.3f));
                float sum = 0f;
                for (int h = 1; h < 8; h++) sum += Sin(hz * h * (1f + 0.0014f * h), t) / h * Mathf.Min(1f, 0.35f + at * 3.2f);
                return sum * env * (1f + 0.05f * Sin(5.4f, t));
            });

            lp = 0f;
            Set(Sfx.Zap, 1.3f, 0.72f, t =>
            {
                float crack = White();
                lp += (crack - lp) * 0.045f;
                float arc = Mathf.Sign(Mathf.Sin(6.2831853f * (90f + 60f * Mathf.Sin(t * 91f)) * t));
                return crack * Mathf.Exp(-t * 26f) + arc * 0.35f * Mathf.Exp(-t * 15f) + lp * 3.4f * Mathf.Exp(-t * 3.4f);
            });

            Set(Sfx.Heal, 1.5f, 0.32f, t =>
            {
                float[] notes = { 392f, 493.9f, 587.3f, 784f };
                float sum = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float at = t - i * 0.12f;
                    if (at > 0f) sum += (Sin(notes[i], at) + 0.3f * Sin(notes[i] * 2.01f, at)) * Mathf.Exp(-at * 3.2f) * Mathf.Min(1f, at * 60f);
                }

                return sum;
            });

            lp = 0f;
            Set(Sfx.Summon, 1.0f, 0.45f, t =>
            {
                lp += (White() - lp) * (0.02f + t * 0.22f);
                return lp * 2.2f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI) + Sin(120f + 520f * t * t, t) * 0.35f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
            });

            Set(Sfx.Slap, 0.17f, 0.62f, t => White() * Mathf.Exp(-t * 62f) + Sin(330f - t * 800f, t) * Mathf.Exp(-t * 45f) * 0.5f);

            Set(Sfx.Grab, 0.24f, 0.32f, t => Sin(260f + 900f * t, t) * Mathf.Exp(-t * 15f) + White() * Mathf.Exp(-t * 70f) * 0.25f);

            lp = 0f;
            Set(Sfx.Build, 0.42f, 0.55f, t =>
            {
                lp += (White() - lp) * 0.2f;
                float b = t - 0.13f;
                return (lp + Sin(155f, t)) * Mathf.Exp(-t * 30f) + (b > 0f ? (lp + Sin(205f, b)) * Mathf.Exp(-b * 26f) * 0.8f : 0f);
            });

            Set(Sfx.Click, 0.07f, 0.24f, t => (Sin(880f, t) + 0.5f * Sin(1320f, t)) * Mathf.Exp(-t * 75f));

            lp = lp2 = 0f;
            Set(Sfx.Portal, 1.7f, 0.42f, t =>
            {
                lp += (White() - lp) * (0.03f + 0.09f * Mathf.Sin(t / 1.7f * Mathf.PI));
                lp2 += (lp - lp2) * 0.3f;
                return (lp2 * 4f + Sin(98f, t) * 0.4f + Sin(147f, t) * 0.3f * Sin(7f, t)) * Mathf.Sin(t / 1.7f * Mathf.PI);
            });

            // A soul leaving: used when a hero falls.
            Set(Sfx.Whistle, 0.9f, 0.30f, t => Sin(520f - 330f * t + 16f * Sin(7f, t), t) * Mathf.Exp(-t * 3.4f) * Mathf.Min(1f, t * 20f));

            Set(Sfx.Trap, 0.34f, 0.46f, t => White() * Mathf.Exp(-t * 90f)
                + (Sin(880f + 900f * t, t) + 0.6f * Sin(2140f, t)) * Mathf.Exp(-t * 20f) * 0.5f + Sin(120f, t) * Mathf.Exp(-t * 30f));

            lp = 0f;
            Set(Sfx.Fire, 1.1f, 0.6f, t =>
            {
                lp += (White() - lp) * (0.06f + 0.10f * Mathf.Exp(-t * 4f));
                return lp * 3f * Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 3.6f) * (1f + 0.35f * Sin(17f, t)) + Sin(70f - 25f * t, t) * Mathf.Exp(-t * 7f) * 0.7f;
            });

            // One long note from down here, where the alarm is two from up there.
            Set(Sfx.Horn, 1.5f, 0.5f, t =>
            {
                float env = Mathf.Min(1f, t * 7f) * Mathf.Clamp01((1.5f - t) * 2.4f), sum = 0f;
                for (int h = 1; h < 7; h++) sum += Sin((98f + 4f * Mathf.Min(1f, t * 3f)) * h, t) / h;
                return sum * env;
            });

            // The partials of a bell are not those of a string, which is what makes it one.
            Set(Sfx.Bell, 3.2f, 0.5f, t =>
            {
                float sum = 0f;
                foreach (var (ratio, loud, fade) in new[] { (0.5f, 0.6f, 0.9f), (1f, 1f, 1.3f), (1.2f, 0.7f, 1.7f), (1.5f, 0.4f, 2.2f), (2f, 0.7f, 2.4f), (2.74f, 0.35f, 4f), (3.76f, 0.2f, 6f) })
                    sum += Sin(196f * ratio, t) * loud * Mathf.Exp(-t * fade);
                return sum * Mathf.Min(1f, t * 300f) * Mathf.Clamp01((3.2f - t) * 4f);
            });

            Set(Sfx.Learned, 1.4f, 0.34f, t => Fanfare(t, new[] { 440f, 554.4f, 659.3f, 880f }, 0.11f));

            Set(Sfx.Victory, 4.2f, 0.5f, t => Fanfare(t, new[] { 146.8f, 220f, 293.7f, 370f, 440f }, 0.32f));
            Set(Sfx.Defeat, 4.2f, 0.55f, t => Fanfare(t, new[] { 220f, 207.7f, 174.6f, 146.8f, 73.4f }, 0.52f));

            // The dungeon breathing. Every partial fits a whole number of cycles in the loop,
            // so there is no seam to hear.
            const float Loop = 20f;
            float Fit(float hz) => Mathf.Round(hz * Loop) / Loop;
            float a1 = Fit(36.7f), a2 = Fit(36.95f), a3 = Fit(55f), a4 = Fit(73.4f), a5 = Fit(87.3f), a6 = Fit(110f), a7 = Fit(146.9f);
            float[] bells = { 2.2f, 6.9f, 9.4f, 14.1f, 17.3f };
            float[] pitch = { 293.7f, 349.2f, 277.2f, 220f, 311.1f };

            float Drone(float t)
            {
                float slow = 0.5f + 0.5f * Sin(1f / Loop, t), slower = 0.5f + 0.5f * Sin(2f / Loop, t + 3f), pulse = 0.5f + 0.5f * Sin(3f / Loop, t + 7f);
                float sum = Sin(a1, t) + Sin(a2, t) * 0.9f + Sin(a3, t) * 0.5f * slow + Sin(a4, t) * 0.32f * slower
                          + Sin(a5, t) * 0.20f * pulse + Sin(a6, t) * 0.13f * slow * slower + Sin(a7, t) * 0.07f * pulse;
                for (int i = 0; i < bells.Length; i++)
                {
                    float at = (t - bells[i] + Loop) % Loop;
                    if (at < 4f) sum += (Sin(pitch[i], at) + 0.4f * Sin(pitch[i] * 2.76f, at)) * Mathf.Exp(-at * 1.5f) * 0.11f * (1f - at / 4f);
                }

                return sum;
            }

            var data = new float[(int)(Loop * Rate / 2)];
            for (int i = 0; i < data.Length; i++) data[i] = Drone(i * 2f / Rate);
            _drone = Looping("Drone", data);

            // The rest is notes, in D minor like the drone: 32 beats to the same twenty seconds.
            const float Beat = Loop / 32f;
            const float D = 146.8f, E = 164.8f, F = 174.6f, G = 196f, A = 220f, Bb = 233.1f, C = 261.6f, D2 = 293.7f, F2 = 349.2f;

            float Pluck(float hz, float t) => (Sin(hz, t) + 0.5f * Sin(hz * 2f, t) * Mathf.Exp(-t * 3f) + 0.3f * Sin(hz * 3f, t) * Mathf.Exp(-t * 6f)) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t * 200f);
            var lute = new float[data.Length];
            (float beat, float hz)[] tune =
            {
                (0f, D), (1f, A), (2f, D2), (3.5f, C), (4f, A), (6f, F), (8f, Bb / 2f), (9f, F), (10f, Bb), (11.5f, A), (12f, G), (14f, E),
                (16f, D), (17f, A), (18f, F2), (19.5f, D2), (20f, C), (22f, A), (24f, G / 2f), (25f, D), (26f, Bb), (27.5f, G), (28f, A), (29f, E), (30f, A / 2f),
            };
            foreach (var (beat, hz) in tune) Mix(lute, beat * Beat, 2.4f, 1f, t => Pluck(hz, t));
            _calm = Looping("Calm", lute);

            float Drum(float t) => Mathf.Sin(6.2831853f * (78f * t - 60f * t * t)) * Mathf.Exp(-t * 11f) * Mathf.Min(1f, t * 300f);
            float Tom(float t) => Sin(148f - t * 90f, t) * Mathf.Exp(-t * 17f) * Mathf.Min(1f, t * 300f);
            float Low(float hz, float t) => (Sin(hz, t) + 0.6f * Sin(hz * 2f, t) + 0.35f * Sin(hz * 3f, t)) * Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 90f);
            var march = new float[data.Length];
            float[] roots = { D / 2f, D / 2f, Bb / 4f, C / 4f, D / 2f, D / 2f, G / 4f, A / 4f };
            for (int bar = 0; bar < 8; bar++)
            {
                float at = bar * 4f;
                foreach (float hit in new[] { 0f, 1.5f, 2f }) Mix(march, (at + hit) * Beat, 0.5f, hit == 0f ? 1f : 0.7f, Drum);
                foreach (float hit in new[] { 1f, 3f, 3.5f }) Mix(march, (at + hit) * Beat, 0.35f, 0.5f, Tom);
                for (int i = 0; i < 8; i++) Mix(march, (at + i * 0.5f) * Beat, 0.5f, i % 4 == 0 ? 0.55f : 0.35f, t => Low(roots[bar], t));
            }

            _march = Looping("March", march);

            float Brass(float hz, float t, float hold)
            {
                float sum = 0f, env = Mathf.Min(1f, t * 5f) * Mathf.Clamp01((hold - t) * 3f);
                for (int h = 1; h < 7; h++) sum += Sin(hz * h * (1f + 0.0011f * h), t) / h * Mathf.Min(1f, 0.3f + t * 1.6f);
                return sum * env;
            }

            var doom = new float[data.Length];
            (float beat, float length, float hz)[] call =
            {
                (0f, 3f, D), (3f, 1f, F), (4f, 4f, E), (8f, 3f, Bb), (11f, 1f, A), (12f, 4f, G), (16f, 3f, D2), (19f, 1f, C), (20f, 4f, A), (24f, 3f, G), (27f, 1f, F), (28f, 4f, E),
            };
            foreach (var (beat, length, hz) in call)
            {
                float hold = length * Beat;
                Mix(doom, beat * Beat, hold, 1f, t => Brass(hz, t, hold) + 0.8f * Brass(hz / 2f, t, hold));
            }

            _doom = Looping("Doom", doom);
        }

        /// <summary>Sixteen bars of three on a music box, over a bass that goes oom-pah-pah.</summary>
        static AudioClip MusicBox()
        {
            const float Beat = 0.36f, C = 523.25f, D = 587.33f, E = 659.26f, F = 698.46f, G = 783.99f, A = 880f, B = 987.77f, C2 = 1046.5f;
            float Bell(float hz, float t) => (Sin(hz, t) + 0.4f * Sin(hz * 3f, t) * Mathf.Exp(-t * 9f) + 0.2f * Sin(hz * 5.4f, t) * Mathf.Exp(-t * 20f)) * Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t * 400f);
            float Pah(float hz, float t) => Sin(hz, t) * Mathf.Exp(-t * 8f) * Mathf.Min(1f, t * 120f);

            var data = new float[(int)(48 * Beat * Rate / 2)];
            float[][] bars =
            {
                new[] { G, E, C }, new[] { G, E, C }, new[] { A, F, A }, new[] { G, 0f, 0f }, new[] { F, D, B / 2f }, new[] { F, D, B / 2f }, new[] { E, G, E }, new[] { D, 0f, 0f },
                new[] { G, E, C }, new[] { G, C2, G }, new[] { A, B, C2 }, new[] { A, 0f, F }, new[] { E, 0f, G }, new[] { D, E, D }, new[] { C, E, G }, new[] { C2, 0f, 0f },
            };
            float[] roots = { C, C, F, C, G / 2f, G / 2f, C, G / 2f, C, C, F, F, C, G / 2f, C, C };
            for (int bar = 0; bar < bars.Length; bar++)
                for (int i = 0; i < 3; i++)
                {
                    float at = (bar * 3 + i) * Beat, note = bars[bar][i], root = roots[bar] / 4f * (i == 0 ? 1f : 2f);
                    if (note > 0f) Mix(data, at, 1.4f, 1f, t => Bell(note, t));
                    Mix(data, at, 0.4f, i == 0 ? 0.8f : 0.4f, t => Pah(root, t));
                }

            return Looping("Music box", data);
        }

        /// <summary>Adds a note. What hangs over the end comes in again at the start, so there is no seam.</summary>
        static void Mix(float[] into, float at, float seconds, float loudness, Func<float, float> wave)
        {
            int from = (int)(at * Rate / 2), length = (int)(seconds * Rate / 2);
            for (int i = 0; i < length; i++) 
                // The last hundredth of a second fades, or a note that is cut short clicks.
                into[(from + i) % into.Length] += wave(i * 2f / Rate) * loudness * Mathf.Min(1f, (length - i) / (Rate / 200f));
        }

        static AudioClip Looping(string name, float[] data)
        {
            float peak = 0.001f;
            foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.8f / peak;
            var clip = AudioClip.Create(name, data.Length, 1, Rate / 2, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clip;
        }

        static float Fanfare(float t, float[] notes, float gap)
        {
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float at = t - i * gap;
                if (at < 0f) continue;
                float env = Mathf.Min(1f, at * 14f) * Mathf.Exp(-at * (i == notes.Length - 1 ? 0.9f : 1.7f));
                for (int h = 1; h < 6; h++) sum += Sin(notes[i] * h, at) / (h * 1.2f) * env;
            }

            return sum;
        }
    }
}
