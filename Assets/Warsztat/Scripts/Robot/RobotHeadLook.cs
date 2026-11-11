using UnityEngine;

namespace Warsztat.Robot
{
    /// <summary>
    /// Animacja "Turn": płynnie obraca głowę robota w stronę celu z ograniczeniem kątów,
    /// żeby głowa nie wykręcała się nienaturalnie. Brak celu = powrót do pozycji neutralnej.
    /// </summary>
    public class RobotHeadLook : MonoBehaviour
    {
        public Transform target;
        public float maxYaw = 75f;
        public float maxPitch = 35f;
        public float speed = 6f;

        Quaternion _rest;

        void Awake() => _rest = transform.localRotation;

        void LateUpdate()
        {
            Quaternion goal = _rest;

            if (target != null)
            {
                Quaternion parentRot = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
                Vector3 local = Quaternion.Inverse(parentRot * _rest) * (target.position - transform.position);
                float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;

                // cel daleko za plecami – nie wykręcaj głowy
                if (Mathf.Abs(yaw) <= maxYaw + 40f)
                    goal = _rest * Quaternion.Euler(Mathf.Clamp(pitch, -maxPitch, maxPitch),
                                                    Mathf.Clamp(yaw, -maxYaw, maxYaw), 0f);
            }

            transform.localRotation = Quaternion.Slerp(transform.localRotation, goal,
                                                       1f - Mathf.Exp(-speed * Time.deltaTime));
        }
    }
}
