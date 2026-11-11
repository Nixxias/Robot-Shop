using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Warsztat.Machine
{
    /// <summary>
    /// Pokrętło mocy: chwyć je w VR i obróć nadgarstek (albo kółko myszy w trybie Desktop).
    /// Obrót w zakresie minAngle..maxAngle ustawia moc maszyny 0..100%.
    /// Oś obrotu = lokalna oś Y pokrętła.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class MachineDial : MonoBehaviour
    {
        public MachineController machine;
        public float minAngle = -135f;
        public float maxAngle = 135f;
        public float sensitivity = 1.5f;

        XRSimpleInteractable _interactable;
        Transform _hand;
        Quaternion _baseRot;
        Vector3 _grabRef;
        float _angle, _angleAtGrab;

        public float Value => Mathf.InverseLerp(minAngle, maxAngle, _angle);

        void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _baseRot = transform.localRotation;
        }

        void Start()
        {
            // pozycja startowa zgodna z mocą ustawioną w maszynie
            float p = machine != null ? machine.Power : 0.5f;
            SetAngle(Mathf.Lerp(minAngle, maxAngle, p));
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

        Vector3 WorldAxis()
        {
            Quaternion parent = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            return parent * _baseRot * Vector3.up;
        }

        Vector3 HandReference(Vector3 axis)
        {
            Vector3 v = Vector3.ProjectOnPlane(_hand.up, axis);
            if (v.sqrMagnitude < 1e-4f) v = Vector3.ProjectOnPlane(_hand.right, axis);
            return v;
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            _hand = args.interactorObject.transform;
            _grabRef = HandReference(WorldAxis());
            _angleAtGrab = _angle;
        }

        void OnRelease(SelectExitEventArgs args) => _hand = null;

        void Update()
        {
            if (_hand == null) return;
            Vector3 axis = WorldAxis();
            Vector3 now = HandReference(axis);
            float delta = Vector3.SignedAngle(_grabRef, now, axis);
            SetAngle(_angleAtGrab + delta * sensitivity);
        }

        /// <summary>Obrót o zadany kąt (tryb Desktop – kółko myszy).</summary>
        public void Nudge(float degrees) => SetAngle(_angle + degrees);

        void SetAngle(float angle)
        {
            _angle = Mathf.Clamp(angle, minAngle, maxAngle);
            transform.localRotation = _baseRot * Quaternion.AngleAxis(_angle, Vector3.up);
            if (machine != null) machine.SetPower(Value);
        }
    }
}
