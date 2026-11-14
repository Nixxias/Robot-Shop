using UnityEngine;
using Warsztat.Game;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Audio;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Radio: włącza/wyłącza muzykę (generowaną w kodzie, 120 BPM).
    /// Głośnik pulsuje w rytm, a robot tańczy, gdy jest wolny.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class RadioController : MonoBehaviour, IDesktopClickable
    {
        public float bpm = 120f;
        public Renderer indicator;
        public Transform speaker;
        [Range(0f, 1f)] public float volume = 0.5f;

        public bool IsPlaying { get; private set; }
        public event System.Action<bool> PlayingChanged;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        XRSimpleInteractable _interactable;
        AudioSource _music, _fx;
        MaterialPropertyBlock _mpb;
        Vector3 _speakerScale;
        float _lastToggle = -10f;

        void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _mpb = new MaterialPropertyBlock();
            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = SoundFactory.Music;
            _music.loop = true;
            _music.playOnAwake = false;
            _music.spatialBlend = 0.7f;
            _music.volume = volume;
            _fx = gameObject.AddComponent<AudioSource>();
            _fx.playOnAwake = false;
            _fx.spatialBlend = 1f;
            if (speaker != null) _speakerScale = speaker.localScale;
            ApplyIndicator();
        }

        void OnEnable() => _interactable.selectEntered.AddListener(OnSelect);
        void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelect);
        void OnSelect(SelectEnterEventArgs args) => Toggle();

        public void DesktopClick() => Toggle();

        public void Toggle()
        {
            if (Time.time - _lastToggle < 0.3f) return;
            _lastToggle = Time.time;
            IsPlaying = !IsPlaying;
            _fx.PlayOneShot(SoundFactory.Click, 0.8f);
            if (IsPlaying) _music.Play(); else _music.Stop();
            ApplyIndicator();
            PlayingChanged?.Invoke(IsPlaying);
        }

        /// <summary>Faza bitu 0..1 – używa jej robot do tańca w rytm.</summary>
        public float BeatPhase => IsPlaying ? (_music.time * bpm / 60f) % 1f : 0f;

        void Update()
        {
            if (speaker == null) return;
            float pulse = IsPlaying ? Mathf.Exp(-BeatPhase * 6f) * 0.12f : 0f;
            speaker.localScale = _speakerScale * (1f + pulse);
        }

        void ApplyIndicator()
        {
            if (indicator == null) return;
            Color c = (IsPlaying ? GameColor.RadioPlaying : GameColor.RadioStopped).ToUnityColor();
            indicator.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, c);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(EmissionId, IsPlaying ? c * 2f : GameColor.Black.ToUnityColor());
            indicator.SetPropertyBlock(_mpb);
        }
    }
}
