using UnityEngine;

namespace Warsztat.Game
{
    /// <summary>
    /// Zielona strzałka unosząca się nad bieżącym celem
    /// (robot, przycisk, potrzebna część, koszyk) – gracz zawsze wie, co zrobić dalej.
    /// </summary>
    public class ObjectiveMarker : MonoBehaviour
    {
        public Transform visual;
        Transform _target;
        float _offset;

        public void SetTarget(Transform target, float heightOffset)
        {
            _target = target;
            _offset = heightOffset;
        }

        void LateUpdate()
        {
            bool show = _target != null && _target.gameObject.activeInHierarchy;
            if (visual != null && visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show || visual == null) return;

            float bob = Mathf.Sin(Time.time * 4f) * 0.05f;
            transform.position = _target.position + Vector3.up * (_offset + bob);

            var camera = Camera.main;
            if (camera == null) return;
            Vector3 away = transform.position - camera.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                visual.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
