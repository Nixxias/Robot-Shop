using UnityEngine;
using Warsztat.Audio;

namespace Warsztat.Interaction
{
    /// <summary>Wentylator sufitowy: rozpędza się i zwalnia płynnie po przełączeniu włącznika.</summary>
    public class FanController : MonoBehaviour
    {
        public WallSwitch wallSwitch;
        public Transform rotor;
        public float maxSpeed = 540f;
        public float acceleration = 250f;

        float _speed;
        AudioSource _audio;

        void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = SoundFactory.Hum;
            _audio.loop = true;
            _audio.spatialBlend = 1f;
            _audio.volume = 0f;
            _audio.pitch = 0.35f;
            _audio.Play();
        }

        void Update()
        {
            float target = wallSwitch != null && wallSwitch.isOn ? maxSpeed : 0f;
            _speed = Mathf.MoveTowards(_speed, target, acceleration * Time.deltaTime);
            if (rotor != null) rotor.Rotate(Vector3.up, _speed * Time.deltaTime, Space.Self);
            float k = _speed / maxSpeed;
            _audio.volume = k * 0.12f;
            _audio.pitch = 0.3f + k * 0.15f;
        }
    }
}
