using UnityEngine;

namespace Warsztat.Game
{
    /// <summary>
    /// Świecący, obracający się znacznik unoszący się nad bieżącym celem
    /// (robot, przycisk, potrzebna część, koszyk) – gracz zawsze wie, co zrobić dalej.
    /// </summary>
    public class ObjectiveMarker : MonoBehaviour
    {
        public Transform visual;
        public float spinSpeed = 120f;

        Transform _target;
        float _offset;
        Vector3 _velocity;

        public void SetTarget(Transform target, float heightOffset)
        {
            if (target != _target && target != null && _target == null)
                transform.position = target.position + Vector3.up * heightOffset; // pojawia się od razu na miejscu
            _target = target;
            _offset = heightOffset;
        }

        void LateUpdate()
        {
            bool show = _target != null && _target.gameObject.activeInHierarchy;
            if (visual != null && visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show) return;

            Vector3 goal = _target.position + Vector3.up * (_offset + Mathf.Sin(Time.time * 3f) * 0.03f);
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref _velocity, 0.15f);
            if (visual != null) visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
