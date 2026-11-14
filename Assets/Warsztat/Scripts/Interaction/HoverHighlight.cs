using TMPro;
using UnityEngine;
using Warsztat.Game;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Warstwa widoku: podświetla obiekt, gdy celuje w niego dłoń VR albo kursor (tryb Desktop),
    /// żeby użytkownik wiedział, co może chwycić lub nacisnąć. W VR pokazuje też nazwę przedmiotu.
    /// </summary>
    public class HoverHighlight : MonoBehaviour
    {
        public Color tint = GameColor.Hover.ToUnityColor();
        [Range(0f, 1f)] public float strength = 0.45f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Renderer[] _renderers;
        Color[] _original;
        MaterialPropertyBlock _mpb;
        XRBaseInteractable _interactable;
        GrabbableItem _item;
        TextMeshPro _nameLabel;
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
                _original[i] = hasColor ? m.color : GameColor.White.ToUnityColor();
            }
            _interactable = GetComponent<XRBaseInteractable>();
            _item = GetComponent<GrabbableItem>();
        }

        void OnEnable()
        {
            if (_interactable == null) return;
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        void OnDisable()
        {
            if (_interactable != null)
            {
                _interactable.hoverEntered.RemoveListener(OnHoverEntered);
                _interactable.hoverExited.RemoveListener(OnHoverExited);
            }
            _hoverCount = 0;
            _desktopHover = false;
            Apply();
            if (_nameLabel != null) _nameLabel.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (_nameLabel != null) Destroy(_nameLabel.gameObject);
        }

        void LateUpdate()
        {
            if (_item == null) return;
            bool showName = _hoverCount > 0 && !_item.IsHeld && !_item.IsTakenByRobot && !_item.IsLocked;
            Camera camera = showName ? Camera.main : null;
            if (camera == null)
            {
                if (_nameLabel != null) _nameLabel.gameObject.SetActive(false);
                return;
            }

            if (_nameLabel == null)
            {
                _nameLabel = new GameObject("Nazwa przedmiotu").AddComponent<TextMeshPro>();
                _nameLabel.fontSize = 0.32f;
                _nameLabel.alignment = TextAlignmentOptions.Center;
                _nameLabel.rectTransform.sizeDelta = new Vector2(0.75f, 0.08f);
                _nameLabel.outlineColor = GameColor.Black.ToUnityColor();
                _nameLabel.outlineWidth = 0.25f;
            }

            float top = transform.position.y;
            foreach (var renderer in _renderers)
                top = Mathf.Max(top, renderer.bounds.max.y);

            var position = transform.position;
            position.y = top + 0.06f;
            _nameLabel.transform.SetPositionAndRotation(position, camera.transform.rotation);
            _nameLabel.text = _item.displayName;
            _nameLabel.gameObject.SetActive(true);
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
