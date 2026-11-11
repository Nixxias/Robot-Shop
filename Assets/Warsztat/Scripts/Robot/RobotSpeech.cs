using TMPro;
using UnityEngine;
using Warsztat.Audio;

namespace Warsztat.Robot
{
    /// <summary>
    /// Dymek z tekstem nad robotem + "ćwierkanie" przy każdej wypowiedzi.
    /// Tło dopasowuje się do długości tekstu, dymek zawsze jest zwrócony do kamery.
    /// </summary>
    public class RobotSpeech : MonoBehaviour
    {
        public Transform bubble;
        public TMP_Text text;
        public Transform background;
        public float maxWidth = 0.9f;
        public float secondsPerChar = 0.06f;
        public float minDuration = 2.5f;

        public string LastMessage { get; private set; } = "";

        AudioSource _audio;
        float _hideAt;

        void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            if (bubble != null) bubble.gameObject.SetActive(false);
        }

        public void Say(string message, float duration = -1f)
        {
            if (string.IsNullOrEmpty(message) || text == null || bubble == null) return;
            LastMessage = message;
            text.text = message;
            if (duration <= 0f) duration = Mathf.Max(minDuration, message.Length * secondsPerChar);
            _hideAt = Time.time + duration;
            bubble.gameObject.SetActive(true);

            if (background != null)
            {
                Vector2 size = text.GetPreferredValues(message, maxWidth, 0f);
                background.localScale = new Vector3(Mathf.Min(size.x, maxWidth) + 0.08f, size.y + 0.06f, 1f);
            }

            _audio.pitch = Random.Range(0.85f, 1.25f);
            _audio.PlayOneShot(SoundFactory.Chirp, 0.7f);
        }

        void LateUpdate()
        {
            if (bubble == null || !bubble.gameObject.activeSelf) return;
            if (Time.time > _hideAt)
            {
                bubble.gameObject.SetActive(false);
                return;
            }
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = bubble.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 1e-4f) bubble.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }
    }
}
