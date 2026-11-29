using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Audio;

namespace Warsztat.Interaction
{
    /// <summary>
    /// FUNKCJONALNOŚĆ 2 – logika: przedmiot, który można podnieść, upuścić i rzucić.
    /// Fizykę zapewniają Rigidbody + Collider, chwytanie w VR – XRGrabInteractable.
    /// Przedmiot, który wypadnie poza warsztat, wraca na miejsce startowe.
    /// Robot może przejąć przedmiot (AttachTo) i oddać go (ReleaseFromRobot).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class GrabbableItem : MonoBehaviour
    {
        [Tooltip("Nazwa wyświetlana na panelu i w zadaniach robota")]
        public string displayName = "Przedmiot";

        [Tooltip("Czy robot może poprosić o ten przedmiot")]
        public bool robotCanRequest;

        [Tooltip("Poniżej tej wysokości przedmiot wraca na miejsce startowe")]
        public float respawnBelowY = -1f;

        [Tooltip("Dźwięk uderzenia (puste = dźwięk generowany)")]
        public AudioClip impactClip;
        public float impactMinSpeed = 0.6f;

        /// <summary>Zdarzenia globalne – nasłuchuje ich robot i panel stanu.</summary>
        public static event System.Action<GrabbableItem> AnyGrabbed;
        public static event System.Action<GrabbableItem> AnyReleased;

        public bool IsHeld { get; private set; }
        public bool IsTakenByRobot { get; private set; }
        public bool IsLocked { get; private set; }
        public Rigidbody Body { get; private set; }

        XRGrabInteractable _grab;
        AudioSource _audio;
        Collider[] _colliders;
        Transform _originalParent;
        Vector3 _spawnPos;
        Quaternion _spawnRot;
        float _lastImpactTime;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            _grab = GetComponent<XRGrabInteractable>();
            _grab.movementType = XRBaseInteractable.MovementType.VelocityTracking; // fizyczne podążanie za dłonią
            _grab.throwOnDetach = true;                                           // puszczenie w ruchu = rzut
            _grab.useDynamicAttach = true;                                        // chwyt w miejscu dotknięcia

            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            if (impactClip == null) impactClip = SoundFactory.Thud;

            _colliders = GetComponentsInChildren<Collider>(true);
            _originalParent = transform.parent;
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
        }

        void OnEnable()
        {
            _grab.selectEntered.AddListener(OnSelectEntered);
            _grab.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            _grab.selectEntered.RemoveListener(OnSelectEntered);
            _grab.selectExited.RemoveListener(OnSelectExited);
        }

        void OnSelectEntered(SelectEnterEventArgs args) => SetHeld(true);
        void OnSelectExited(SelectExitEventArgs args) => SetHeld(false);

        /// <summary>Wywoływane przez XR lub przez sterowanie myszą (tryb Desktop).</summary>
        public void SetHeld(bool held)
        {
            if (IsHeld == held) return;
            IsHeld = held;
            if (held) AnyGrabbed?.Invoke(this);
            else AnyReleased?.Invoke(this);
        }

        /// <summary>Robot bierze przedmiot do ręki: wyłącza fizykę i chwytanie przez gracza.</summary>
        public void AttachTo(Transform holder)
        {
            if (IsHeld || IsTakenByRobot) return;
            IsTakenByRobot = true;
            _grab.enabled = false;
            foreach (var c in _colliders) c.enabled = false;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.interpolation = RigidbodyInterpolation.None;
            Body.isKinematic = true;
            transform.SetParent(holder, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>Robot oddaje przedmiot: przywraca fizykę i chwytanie.</summary>
        public void ReleaseFromRobot()
        {
            if (!IsTakenByRobot) return;
            transform.SetParent(_originalParent, true);
            foreach (var c in _colliders) c.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _grab.enabled = true;
            IsTakenByRobot = false;
        }

        /// <summary>Na stałe montuje przedmiot w danym miejscu (np. bezpiecznik w skrzynce).</summary>
        public void LockAt(Transform slot)
        {
            if (IsTakenByRobot) ReleaseFromRobot();
            IsLocked = true;
            _grab.enabled = false;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.isKinematic = true;
            transform.SetParent(slot, true);
            transform.SetPositionAndRotation(slot.position, slot.rotation);
        }

        void Update()
        {
            if (!IsHeld && !IsTakenByRobot && !IsLocked && transform.position.y < respawnBelowY)
                Respawn();
        }

        public void Respawn()
        {
            if (IsLocked) return;
            if (IsTakenByRobot) ReleaseFromRobot();
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = _spawnPos;
            Body.rotation = _spawnRot;
            transform.SetPositionAndRotation(_spawnPos, _spawnRot);
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < impactMinSpeed || Time.time - _lastImpactTime < 0.1f) return;
            _lastImpactTime = Time.time;
            _audio.PlayOneShot(impactClip, Mathf.Clamp01(speed / 4f));
        }
    }
}
