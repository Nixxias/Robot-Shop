using UnityEngine;

namespace Warsztat.Audio
{
    /// <summary>
    /// Generuje wszystkie dźwięki w kodzie (projekt nie potrzebuje plików audio):
    /// stuknięcie, piknięcie, kliknięcie, dzwonek, buczenie maszyny, "głos" robota i muzykę radia.
    /// </summary>
    public static class SoundFactory
    {
        const int SampleRate = 44100;
        static readonly System.Random Rng = new System.Random(7);

        static AudioClip _thud, _beep, _hum, _click, _ding, _chirp, _music;

        public static AudioClip Thud => _thud != null ? _thud : (_thud = Make("Stukniecie", 0.15f, t =>
            Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 30f) +
            Noise() * 0.35f * Mathf.Exp(-t * 70f)));

        public static AudioClip Beep => _beep != null ? _beep : (_beep = Make("Pikniecie", 0.12f, t =>
            Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Clamp01((0.12f - t) * 40f) * 0.6f));

        public static AudioClip Click => _click != null ? _click : (_click = Make("Klikniecie", 0.04f, t =>
            Noise() * Mathf.Exp(-t * 180f) * 0.8f));

        public static AudioClip Ding => _ding != null ? _ding : (_ding = Make("Dzwonek", 0.8f, t =>
            (Mathf.Sin(2f * Mathf.PI * 1318.5f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 2637f * t)) *
            Mathf.Exp(-t * 5f) * 0.45f));

        // krótki "ćwierk" robota – przesuw częstotliwości z drżeniem
        public static AudioClip Chirp => _chirp != null ? _chirp : (_chirp = Make("GlosRobota", 0.22f, t =>
        {
            float f = Mathf.Lerp(700f, 1500f, Mathf.PingPong(t * 14f, 1f));
            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Clamp01((0.22f - t) * 25f) * 0.35f;
        }));

        // 1 s pętli: częstotliwości całkowite => pętla bez trzasków
        public static AudioClip Hum => _hum != null ? _hum : (_hum = Make("Buczenie", 1f, t =>
            0.5f * Mathf.Sin(2f * Mathf.PI * 110f * t) +
            0.25f * Mathf.Sin(2f * Mathf.PI * 220f * t) +
            0.1f * Mathf.Sin(2f * Mathf.PI * 330f * t)));

        // 8 s pętli muzycznej, 120 BPM: akordy C – a – F – G, arpeggio + bas + stopa
        static readonly float[][] Chords =
        {
            new[] { 261.63f, 329.63f, 392.00f, 523.25f },  // C
            new[] { 220.00f, 261.63f, 329.63f, 440.00f },  // a
            new[] { 174.61f, 220.00f, 261.63f, 349.23f },  // F
            new[] { 196.00f, 246.94f, 293.66f, 392.00f },  // G
        };

        public static AudioClip Music => _music != null ? _music : (_music = Make("MuzykaRadio", 8f, t =>
        {
            int chord = Mathf.FloorToInt(t / 2f) % 4;
            float[] notes = Chords[chord];

            float eighthPos = t * 4f;
            int eighth = Mathf.FloorToInt(eighthPos);
            float tauE = (eighthPos - eighth) / 4f;                 // czas od początku ósemki [s]
            float arp = Mathf.Sin(2f * Mathf.PI * notes[eighth % 4] * t) * Mathf.Exp(-tauE * 9f) * 0.22f;

            float beatPos = t * 2f;
            float tauB = (beatPos - Mathf.Floor(beatPos)) / 2f;     // czas od początku ćwierćnuty [s]
            float bass = Mathf.Sin(2f * Mathf.PI * notes[0] * 0.5f * t) * Mathf.Exp(-tauB * 5f) * 0.25f;
            float kick = Mathf.Sin(2f * Mathf.PI * 55f * tauB) * Mathf.Exp(-tauB * 25f) * 0.45f;

            return arp + bass + kick;
        }));

        static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);

        static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
        {
            int n = Mathf.CeilToInt(SampleRate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
                data[i] = Mathf.Clamp(wave(i / (float)SampleRate), -1f, 1f);

            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
