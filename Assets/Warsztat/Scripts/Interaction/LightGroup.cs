using UnityEngine;
using Warsztat.Game;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Grupa lamp: świecą, gdy włącznik jest włączony I jest prąd (awaria gasi je niezależnie od włącznika).
    /// Gasi światła i żarówki oraz przyciemnia światło otoczenia; okno i lampka maszyny zostają.
    /// </summary>
    public class LightGroup : MonoBehaviour
    {
        public WallSwitch wallSwitch;
        public Light[] lights;
        public Renderer[] bulbs;
        [Range(0f, 1f)] public float darkAmbientFactor = 0.2f;

        public bool IsPowered { get; private set; } = true;
        public bool IsLit { get; private set; } = true;

        /// <summary>Wywoływane, gdy światło faktycznie zapala się lub gaśnie.</summary>
        public event System.Action<bool> LightsChanged;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Color _ambient;
        MaterialPropertyBlock _mpb;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _ambient = RenderSettings.ambientLight;
        }

        void Start() => Refresh(true);

        void OnEnable() { if (wallSwitch != null) wallSwitch.Toggled += OnSwitch; }
        void OnDisable()
        {
            if (wallSwitch != null) wallSwitch.Toggled -= OnSwitch;
            RenderSettings.ambientLight = _ambient;
        }

        void OnSwitch(bool on) => Refresh(false);

        public void SetPowered(bool powered)
        {
            IsPowered = powered;
            Refresh(false);
        }

        void Refresh(bool force)
        {
            bool lit = IsPowered && (wallSwitch == null || wallSwitch.isOn);
            if (!force && lit == IsLit) return;
            IsLit = lit;

            foreach (var l in lights) if (l != null) l.enabled = lit;
            RenderSettings.ambientLight = lit ? _ambient : _ambient * darkAmbientFactor;

            foreach (var r in bulbs)
            {
                if (r == null) continue;
                if (lit)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                _mpb.Clear();
                _mpb.SetColor(EmissionId, GameColor.Black.ToUnityColor());
                Color dimmed = GameColor.LampUnpowered.ToUnityColor();
                _mpb.SetColor(ColorId, dimmed);
                _mpb.SetColor(BaseColorId, dimmed);
                r.SetPropertyBlock(_mpb);
            }

            if (!force) LightsChanged?.Invoke(lit);
        }
    }
}
