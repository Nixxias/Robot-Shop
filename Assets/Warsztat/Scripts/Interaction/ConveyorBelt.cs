using UnityEngine;
using Warsztat.Machine;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Taśmociąg: przesuwa leżące na nim przedmioty i przewija teksturę taśmy.
    /// Działa, gdy maszyna ma prąd (staje podczas awarii).
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        public Vector3 directionLocal = Vector3.back;
        public float speed = 0.35f;
        public Renderer beltRenderer;
        public MachineController machine;

        Material _mat;

        bool Running => machine == null || machine.IsPowered;

        void Awake()
        {
            if (beltRenderer != null) _mat = beltRenderer.material; // własna kopia materiału
        }

        void Update()
        {
            if (_mat == null || !Running) return;
            Vector2 o = _mat.mainTextureOffset;
            o.y += speed * Time.deltaTime * 2f;
            _mat.mainTextureOffset = o;
        }

        void OnCollisionStay(Collision collision)
        {
            if (!Running) return;
            Rigidbody rb = collision.rigidbody;
            if (rb == null || rb.isKinematic) return;
            var item = rb.GetComponent<GrabbableItem>();
            if (item != null && item.IsHeld) return;

            Vector3 dir = transform.TransformDirection(directionLocal).normalized * speed;
            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(dir.x, v.y, dir.z);
        }
    }
}
