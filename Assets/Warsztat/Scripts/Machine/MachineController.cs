using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Warsztat.Game;
using Warsztat.Audio;
using Warsztat.Interaction;

namespace Warsztat.Machine
{
    /// <summary>
    /// Maszyna warsztatowa: włącza się/wyłącza przyciskiem, moc ustawia pokrętło.
    /// Kręci zębatkami, zmienia kolor lampki i buczy proporcjonalnie do prędkości.
    /// Produkuje mechanizm z części dostarczonej przez robota (wyższa moc = szybciej).
    /// Bez prądu (awaria) nie da się jej uruchomić.
    /// </summary>
    public class MachineController : MonoBehaviour
    {
        [Header("Elementy wizualne")]
        public Transform[] rotatingParts;
        public Renderer statusLamp;
        public Light statusLight;
        [Tooltip("Punkt, na który patrzy robot")]
        public Transform lookPoint;
        [Tooltip("Część, która drży podczas produkcji")]
        public Transform shakeTarget;

        [Header("Parametry")]
        public float maxDegreesPerSecond = 540f;
        public float acceleration = 400f;
        [Range(0f, 1f)] public float power = 0.5f;
        public Color offColor = GameColor.MachineStopped.ToUnityColor();
        public Color onColor = GameColor.MachineRunning.ToUnityColor();
        public Color noPowerColor = GameColor.MachineUnpowered.ToUnityColor();

        [Header("Produkcja")]
        public GameObject productPrefab;
        public Transform productSpawn;
        [Tooltip("Czas produkcji przy mocy 0% i 100%")]
        public float produceTimeAtMinPower = 5f;
        public float produceTimeAtMaxPower = 1.5f;
        public int maxProductsInScene = 12;

        public bool IsRunning { get; private set; }
        public bool IsPowered { get; private set; } = true;
        public bool IsProducing { get; private set; }
        public float Power => power;
        public int ProducedCount { get; private set; }
        public float NormalizedSpeed => _speed / maxDegreesPerSecond;
        public float CurrentProduceTime => Mathf.Lerp(produceTimeAtMinPower, produceTimeAtMaxPower, power);

        public event System.Action<bool> RunningChanged;
        public event System.Action<float> PowerChanged;
        public event System.Action<int> ProducedChanged;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        readonly Queue<GameObject> _products = new Queue<GameObject>();
        float _speed;
        AudioSource _hum, _fx;
        MaterialPropertyBlock _mpb;
        Vector3 _shakeRest;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _hum = gameObject.AddComponent<AudioSource>();
            _hum.clip = SoundFactory.Hum;
            _hum.loop = true;
            _hum.spatialBlend = 1f;
            _hum.volume = 0f;
            _hum.Play();
            _fx = gameObject.AddComponent<AudioSource>();
            _fx.playOnAwake = false;
            _fx.spatialBlend = 1f;
            if (lookPoint == null) lookPoint = transform;
            if (shakeTarget != null) _shakeRest = shakeTarget.localPosition;
            ApplyLamp();
        }

        public void Toggle() => SetRunning(!IsRunning);

        /// <summary>Zwraca false, jeśli nie da się włączyć (brak prądu).</summary>
        public bool SetRunning(bool running)
        {
            if (running && !IsPowered) return false;
            if (running == IsRunning) return true;
            IsRunning = running;
            ApplyLamp();
            RunningChanged?.Invoke(running);
            return true;
        }

        public void SetPowered(bool powered)
        {
            IsPowered = powered;
            if (!powered) SetRunning(false);
            ApplyLamp();
        }

        public void SetPower(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - power) < 0.001f) return;
            power = value;
            PowerChanged?.Invoke(power);
        }

        /// <summary>
        /// Przyjmuje część od robota (część wraca na swoje miejsce w warsztacie)
        /// i po czasie produkcji wypuszcza mechanizm na taśmociąg. Zwraca czas produkcji.
        /// </summary>
        public float Produce(GrabbableItem input)
        {
            if (input != null) input.Respawn();
            float t = CurrentProduceTime;
            StartCoroutine(ProduceRoutine(t));
            return t;
        }

        IEnumerator ProduceRoutine(float duration)
        {
            IsProducing = true;
            float e = 0f;
            while (e < duration)
            {
                e += Time.deltaTime;
                yield return null;
            }
            IsProducing = false;
            if (shakeTarget != null) shakeTarget.localPosition = _shakeRest;

            if (productPrefab != null && productSpawn != null)
            {
                var p = Instantiate(productPrefab, productSpawn.position, productSpawn.rotation);
                p.name = "Mechanizm";
                _products.Enqueue(p);
                while (_products.Count > maxProductsInScene)
                {
                    var old = _products.Dequeue();
                    if (old != null) Destroy(old);
                }
            }
            ProducedCount++;
            _fx.PlayOneShot(SoundFactory.Ding, 0.9f);
            ProducedChanged?.Invoke(ProducedCount);
        }

        void Update()
        {
            float boost = IsProducing ? 1.6f : 1f;
            float target = IsRunning ? Mathf.Lerp(0.15f, 1f, power) * maxDegreesPerSecond * boost : 0f;
            _speed = Mathf.MoveTowards(_speed, target, acceleration * Time.deltaTime);

            for (int i = 0; i < rotatingParts.Length; i++)
            {
                if (rotatingParts[i] == null) continue;
                float dir = i % 2 == 0 ? 1f : -1f; // sąsiednie zębatki kręcą się w przeciwne strony
                rotatingParts[i].Rotate(Vector3.up, dir * _speed * Time.deltaTime, Space.Self);
            }

            if (IsProducing && shakeTarget != null)
                shakeTarget.localPosition = _shakeRest + Random.insideUnitSphere * 0.004f;

            float k = Mathf.Clamp01(NormalizedSpeed);
            _hum.volume = k * 0.35f;
            _hum.pitch = 0.6f + k * 0.8f;
        }

        void ApplyLamp()
        {
            Color c = !IsPowered ? noPowerColor : (IsRunning ? onColor : offColor);
            if (statusLamp != null)
            {
                statusLamp.GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorId, c);
                _mpb.SetColor(BaseColorId, c);
                _mpb.SetColor(EmissionId, c * 2f);
                statusLamp.SetPropertyBlock(_mpb);
            }
            if (statusLight != null)
            {
                statusLight.color = c;
                statusLight.enabled = IsPowered;
            }
        }
    }
}
