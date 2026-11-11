using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Audio;
using Warsztat.Interaction;

namespace Warsztat.Machine
{
    /// <summary>
    /// Przycisk START/STOP: wybranie go dłonią VR (grip/trigger) albo kliknięcie (Desktop)
    /// przełącza maszynę. Grzybek wciska się wizualnie; bez prądu słychać tylko stuknięcie.
    /// Zdarzenie Pressed wykorzystuje też GameManager (np. "zagraj ponownie").
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class MachineButton : MonoBehaviour, IDesktopClickable
    {
        public MachineController machine;
        [Tooltip("Kierunek wciskania w układzie rodzica")]
        public Vector3 pressDirectionLocal = Vector3.forward;
        public float pressDepth = 0.012f;
        public float cooldown = 0.35f;

        public event System.Action Pressed;

        XRSimpleInteractable _interactable;
        AudioSource _audio;
        Vector3 _restPos;
        float _lastPress = -10f;
        float _pressAnim;

        void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _restPos = transform.localPosition;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
        }

        void OnEnable() => _interactable.selectEntered.AddListener(OnSelect);
        void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelect);

        void OnSelect(SelectEnterEventArgs args) => Press();

        public void DesktopClick() => Press();

        public void Press()
        {
            if (Time.time - _lastPress < cooldown) return;
            _lastPress = Time.time;
            _pressAnim = 1f;

            bool ok = machine == null || machine.SetRunning(!machine.IsRunning);
            _audio.PlayOneShot(ok ? SoundFactory.Beep : SoundFactory.Thud, 0.6f);
            Pressed?.Invoke();
        }

        void Update()
        {
            _pressAnim = Mathf.MoveTowards(_pressAnim, 0f, Time.deltaTime * 4f);
            transform.localPosition = _restPos + pressDirectionLocal.normalized * (pressDepth * _pressAnim);
        }
    }
}
