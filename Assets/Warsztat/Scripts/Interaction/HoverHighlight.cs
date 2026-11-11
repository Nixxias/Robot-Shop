using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Warstwa widoku: podświetla obiekt, gdy celuje w niego dłoń VR albo kursor (tryb Desktop),
    /// żeby użytkownik wiedział, co może chwycić lub nacisnąć.
    /// </summary>
    public class HoverHighlight : MonoBehaviour
    {
        public Color tint = new Color(1f, 0.85f, 0.3f);
        [Range(0f, 1f)] public float strength = 0.45f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Renderer[] _renderers;
        Color[] _original;
        MaterialPropertyBlock _mpb;
        XRBaseInteractable _interactable;
        int _hoverCount;
        bool _desktopHover;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>();
            _original = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var m = _renderers[i].sharedMaterial;
                bool hasColor = m != null && (m.HasProperty(BaseColorId) || m.HasProperty(ColorId));
                _original[i] = hasColor ? m.color : Color.white;
            }
            _interactable = GetComponent<XRBaseInteractable>();
        }

        void OnEnable()
        {
            if (_interactable == null) return;
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        void OnDisable()
        {
            if (_interactable == null) return;
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
            _interactable.hoverExited.RemoveListener(OnHoverExited);
        }

        void OnHoverEntered(HoverEnterEventArgs a) { _hoverCount++; Apply(); }
        void OnHoverExited(HoverExitEventArgs a) { _hoverCount = Mathf.Max(0, _hoverCount - 1); Apply(); }

        public void SetDesktopHover(bool on) { _desktopHover = on; Apply(); }

        void Apply()
        {
            bool on = _hoverCount > 0 || _desktopHover;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Color c = on ? Color.Lerp(_original[i], tint, strength) : _original[i];
                _renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorId, c);
                _mpb.SetColor(BaseColorId, c);
                _renderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
