using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Audio;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Szuflada w stole: w VR chwyć uchwyt i pociągnij (ruch tylko wzdłuż jednej osi),
    /// w trybie Desktop kliknij, żeby otworzyć/zamknąć. Przedmioty w środku jadą razem z szufladą.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    public class Drawer : MonoBehaviour, IDesktopClickable
    {
        [Tooltip("Kierunek otwierania w układzie rodzica")]
        public Vector3 openDirectionLocal = Vector3.back;
        public float maxOpen = 0.45f;
        public float speed = 1.2f;

        public bool IsOpen => _open > maxOpen * 0.5f;

        XRSimpleInteractable _interactable;
        Rigidbody _rb;
        AudioSource _audio;
        Vector3 _closedLocal;
        Transform _hand;
        float _open, _target, _grabOffset;

        void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _closedLocal = transform.localPosition;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
        }

        void OnEnable()
        {
            _interactable.selectEntered.AddListener(OnGrab);
            _interactable.selectExited.AddListener(OnRelease);
        }

        void OnDisable()
        {
            _interactable.selectEntered.RemoveListener(OnGrab);
            _interactable.selectExited.RemoveListener(OnRelease);
        }

        Vector3 Dir => openDirectionLocal.normalized;

        float Project(Vector3 world)
        {
            Vector3 local = transform.parent != null ? transform.parent.InverseTransformPoint(world) : world;
            return Vector3.Dot(local - _closedLocal, Dir);
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            _hand = args.interactorObject.transform;
            _grabOffset = _open - Project(_hand.position);
            _audio.PlayOneShot(SoundFactory.Click, 0.5f);
        }

        void OnRelease(SelectExitEventArgs args) => _hand = null;

        public void DesktopClick()
        {
            _target = _target > maxOpen * 0.5f ? 0f : maxOpen;
            _audio.PlayOneShot(SoundFactory.Click, 0.5f);
        }

        void Update()
        {
            if (_hand != null) _target = Mathf.Clamp(Project(_hand.position) + _grabOffset, 0f, maxOpen);
        }

        void FixedUpdate()
        {
            _open = Mathf.MoveTowards(_open, _target, speed * Time.fixedDeltaTime);
            Vector3 local = _closedLocal + Dir * _open;
            Vector3 world = transform.parent != null ? transform.parent.TransformPoint(local) : local;
            _rb.MovePosition(world);
        }
    }
}
