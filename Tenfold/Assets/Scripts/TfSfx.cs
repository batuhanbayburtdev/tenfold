using System.Collections.Generic;
using UnityEngine;

namespace Tenfold
{
    // Procedural sounds: no audio assets needed. Packs: soft, bell, retro.
    public static class TfSfx
    {
        const int Rate = 44100;
        static AudioSource src;
        static string pack = "soft";
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public static bool On = true;

        public static void Init(GameObject go)
        {
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            On = PlayerPrefs.GetInt("tf_sound", 1) == 1;
        }

        public static void SetPack(string p) { pack = p; }

        static AudioClip Get(string p, string n)
        {
            string key = p + "/" + n;
            AudioClip c;
            if (!clips.TryGetValue(key, out c)) { c = Build(p, n); clips[key] = c; }
            return c;
        }

        static AudioClip Build(string p, string n)
        {
            float[] notes; float dur, vol; bool rough = false;
            switch (n)
            {
                case "tap": notes = new[] { 600f }; dur = 0.05f; vol = 0.3f; break;
                case "op": notes = new[] { 440f, 520f }; dur = 0.05f; vol = 0.3f; break;
                case "merge": notes = new[] { 520f, 780f }; dur = 0.08f; vol = 0.4f; break;
                case "bad": notes = new[] { 200f, 140f }; dur = 0.14f; vol = 0.35f; rough = true; break;
                case "coin": notes = new[] { 880f, 1320f }; dur = 0.09f; vol = 0.35f; break;
                default: notes = new[] { 523f, 659f, 784f, 1046f }; dur = 0.14f; vol = 0.45f; break; // win
            }
            int wave = p == "bell" ? 1 : (p == "retro" ? 2 : 0);
            if (wave == 1)
            {
                dur *= 1.6f;
                for (int i = 0; i < notes.Length; i++) if (n != "bad") notes[i] *= 1.5f;
            }
            if (wave == 2) { dur *= 0.8f; vol *= 0.5f; }
            return Make(notes, dur, vol, rough, wave);
        }

        static AudioClip Make(float[] notes, float noteDur, float vol, bool rough, int wave)
        {
            int per = (int)(Rate * noteDur);
            var data = new float[per * notes.Length];
            float phase = 0f;
            for (int n = 0; n < notes.Length; n++)
                for (int i = 0; i < per; i++)
                {
                    float t = (float)i / per;
                    phase += 2f * Mathf.PI * notes[n] / Rate;
                    float w;
                    if (wave == 1) w = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(2f * phase) + 0.15f * Mathf.Sin(3.01f * phase)) / 1.5f;
                    else if (wave == 2) w = Mathf.Sign(Mathf.Sin(phase));
                    else w = Mathf.Sin(phase);
                    if (rough) w = 0.6f * w + 0.4f * Mathf.Sign(w) * 0.5f;
                    float env = Mathf.Pow(1f - t, 1.5f) * Mathf.Min(1f, i / 120f);
                    data[n * per + i] = w * env * vol;
                }
            var clip = AudioClip.Create("sfx", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Play(string name, float pitch = 1f)
        {
            if (!On || src == null) return;
            src.pitch = pitch;
            src.PlayOneShot(Get(pack, name));
        }

        // Plays a sample of any pack without switching to it (store preview).
        public static void Preview(string p)
        {
            if (!On || src == null) return;
            src.pitch = 1f;
            src.PlayOneShot(Get(p, "win"));
        }

        public static void Toggle()
        {
            On = !On;
            PlayerPrefs.SetInt("tf_sound", On ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
