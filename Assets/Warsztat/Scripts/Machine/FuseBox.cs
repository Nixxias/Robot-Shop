using UnityEngine;
using Warsztat.Game;
using Warsztat.Audio;

namespace Warsztat.Machine
{
    /// <summary>
    /// Skrzynka elektryczna. Podczas awarii lampka miga na czerwono, a drzwiczki są otwarte.
    /// Robot wkłada tu bezpiecznik (Repair), co przywraca prąd w warsztacie.
    /// </summary>
    public class FuseBox : MonoBehaviour
    {
        public Renderer indicator;
        public Transform door;
        [Tooltip("Miejsce, w którym staje robot")]
        public Transform robotStandPoint;
        [Tooltip("Gdzie robot odkłada bezpiecznik")]
        public Transform fuseSlot;

        public bool IsBroken { get; private set; }

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        MaterialPropertyBlock _mpb;
        AudioSource _audio;
        Quaternion _doorClosed;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            if (door != null) _doorClosed = door.localRotation;
            SetIndicator(GameColor.FuseReady.ToUnityColor());
        }

        public void Break()
        {
            IsBroken = true;
            _audio.PlayOneShot(SoundFactory.Thud, 1f);
        }

        public void Repair()
        {
            IsBroken = false;
            _audio.PlayOneShot(SoundFactory.Ding, 0.8f);
            SetIndicator(GameColor.FuseReady.ToUnityColor());
        }

        void Update()
        {
            if (door != null)
            {
                Quaternion target = IsBroken ? _doorClosed * Quaternion.Euler(0f, 100f, 0f) : _doorClosed;
                door.localRotation = Quaternion.Slerp(door.localRotation, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            }
            if (IsBroken)
                SetIndicator((Mathf.Repeat(Time.time, 0.8f) < 0.4f ? GameColor.FuseWarning : GameColor.FuseWarningDim).ToUnityColor());
        }

        void SetIndicator(Color c)
        {
            if (indicator == null) return;
            indicator.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, c);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(EmissionId, c * 2f);
            indicator.SetPropertyBlock(_mpb);
        }
    }
}
