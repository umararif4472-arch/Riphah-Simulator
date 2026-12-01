// Synthesized audio, ported from game/game/audio.ts.
// Master gain 0.22, engine sawtooth lowpassed at 250 Hz, engine gain 0.018,
// engine pitch 42 + |speed| * 4. Tones and explosion noise are generated
// as AudioClips in code; no audio files are required.
using UnityEngine;
using System.Collections.Generic;

namespace SmashKarts.Runtime
{
    public sealed class SynthAudio : MonoBehaviour
    {
        private AudioSource _master, _engine;
        private bool _muted;
        private float _lastShot;
        // Generated clips are cached: creating an AudioClip per shot or
        // explosion leaked native audio memory for the whole session.
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioClip _noiseClip;

        public void StartAudio()
        {
            if (_master != null) return;
            _master = gameObject.AddComponent<AudioSource>();
            _master.playOnAwake = false;
            _master.volume = 0.75f;
            var motor = new GameObject("Engine Audio");
            motor.transform.SetParent(transform, false);
            _engine = motor.AddComponent<AudioSource>();
            _engine.playOnAwake = false;
            _engine.clip = SawClip(55f, 1f);
            _engine.loop = true;
            _engine.volume = 0.018f;
            var filter = motor.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 250f;
            _engine.Play();
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (_master != null) _master.mute = muted;
            if (_engine != null) _engine.mute = muted;
        }
        public void SetSpeed(double speed) { if (_engine != null) _engine.pitch = (42f + Mathf.Abs((float)speed) * 4f) / 55f; }

        private AudioClip SawClip(float freq, float duration)
        {
            int rate = 44100, n = (int)(rate * duration);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float phase = (i * freq / rate) % 1f;
                data[i] = phase * 2 - 1;
            }
            var clip = AudioClip.Create("saw", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip ToneClip(float startFreq, float endFreq, float duration, int wave = 0)
        {
            int rate = 44100, n = (int)(rate * duration);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(startFreq, endFreq, t);
                float phase = (i * f / rate) % 1f;
                float v = wave == 1 ? (phase * 2 - 1) : Mathf.Sin(phase * Mathf.PI * 2);
                data[i] = v * (1 - t);
            }
            var clip = AudioClip.Create("tone", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Tone(float freq, float end, float duration, float volume = 0.18f, int wave = 0)
        {
            if (_muted || _master == null) return;
            string key = freq + "|" + end + "|" + duration + "|" + wave;
            if (!_clips.TryGetValue(key, out var clip) || clip == null)
            {
                clip = ToneClip(freq, end, duration, wave);
                _clips[key] = clip;
            }
            _master.PlayOneShot(clip, volume);
        }

        public void Shot(bool heavy = false)
        {
            if (Time.time - _lastShot < 0.055f) return;
            _lastShot = Time.time;
            Tone(heavy ? 170 : 850, 70, heavy ? 0.2f : 0.065f, heavy ? 0.23f : 0.1f, 1);
        }

        public void Explosion(float volume = 1f)
        {
            if (_muted || _master == null) return;
            if (_noiseClip == null)
            {
                int rate = 44100, n = (int)(rate * 0.48f);
                var data = new float[n];
                for (int i = 0; i < n; i++) data[i] = (Random.value * 2 - 1) * (1 - i / (float)n);
                _noiseClip = AudioClip.Create("noise", n, 1, rate, false);
                _noiseClip.SetData(data, 0);
            }
            _master.PlayOneShot(_noiseClip, 0.5f * volume);
            Tone(110, 25, 0.3f, 0.3f * volume);
        }

        public void Pickup() => Tone(620, 1240, 0.18f, 0.15f);

        private void OnDestroy()
        {
            if (_engine != null && _engine.clip != null) Destroy(_engine.clip);
            if (_noiseClip != null) Destroy(_noiseClip);
            foreach (var clip in _clips.Values)
                if (clip != null) Destroy(clip);
        }
    }
}
