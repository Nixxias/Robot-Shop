using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Audio;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Włącznik ścienny (światło, wentylator). Przełączany dłonią VR albo kliknięciem.
    /// Dźwignia odchyla się w górę/dół, słychać kliknięcie, inne skrypty dostają zdarzenie Toggled.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class WallSwitch : MonoBehaviour, IDesktopClickable
    {
        public string label = "Włącznik";
        public bool isOn = true;
        public Transform lever;
        public float leverAngle = 25f;

        public event System.Action<bool> Toggled;

        XRSimpleInteractable _interactable;
        AudioSource _audio;
        float _lastToggle = -10f;

        void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            ApplyLever();
        }

        void OnEnable() => _interactable.selectEntered.AddListener(OnSelect);
        void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelect);
        void OnSelect(SelectEnterEventArgs args) => Toggle();

        public void DesktopClick() => Toggle();

        public void Toggle()
        {
            if (Time.time - _lastToggle < 0.3f) return;
            _lastToggle = Time.time;
            isOn = !isOn;
            ApplyLever();
            _audio.PlayOneShot(SoundFactory.Click, 0.8f);
            Toggled?.Invoke(isOn);
        }

        void ApplyLever()
        {
            if (lever != null) lever.localRotation = Quaternion.Euler(isOn ? -leverAngle : leverAngle, 0f, 0f);
        }
    }
}
