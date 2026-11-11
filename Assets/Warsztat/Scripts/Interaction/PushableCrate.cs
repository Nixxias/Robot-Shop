using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Ciężka skrzynka, którą można tylko przesuwać po podłodze:
    /// nie da się jej podnieść ani przewrócić (zamrożona oś Y i obrót X/Z).
    /// </summary>
    [RequireComponent(typeof(GrabbableItem))]
    public class PushableCrate : MonoBehaviour
    {
        public float mass = 12f;
        public float drag = 2f;

        void Start()
        {
            var rb = GetComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = drag;
            rb.angularDamping = 4f;
            rb.constraints = RigidbodyConstraints.FreezePositionY |
                             RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationZ;

            var grab = GetComponent<XRGrabInteractable>();
            grab.trackRotation = false;   // skrzynka nie obraca się razem z dłonią
            grab.throwOnDetach = false;   // nie da się nią rzucić

            var friction = new PhysicsMaterial("Skrzynka")
            {
                dynamicFriction = 0.6f,
                staticFriction = 0.7f,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            foreach (var c in GetComponentsInChildren<Collider>())
                c.sharedMaterial = friction;
        }
    }
}
