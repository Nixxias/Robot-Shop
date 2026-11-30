using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Warsztat.Player
{
    /// <summary>World-space menu driven by the rig's existing tracked UI pointers.</summary>
    public class VRGameMenu : MonoBehaviour
    {
        const int MenuLayer = 8;

        struct CameraState
        {
            public int cullingMask;
            public CameraClearFlags clearFlags;
            public Color backgroundColor;
        }

        GameMenu _menu;
        GameObject _rig;
        Canvas _canvas;
        RectTransform _content;
        Button _playButton;
        Text _title, _playLabel;
        InputAction _pause;
        readonly Vector3[] _frustumCorners = new Vector3[4];
        readonly Dictionary<Camera, CameraState> _cameraStates = new Dictionary<Camera, CameraState>();
        readonly Dictionary<GameObject, int> _rigVisualLayers = new Dictionary<GameObject, int>();
        readonly Dictionary<CurveInteractionCaster, LayerMask> _curveMasks = new Dictionary<CurveInteractionCaster, LayerMask>();
        readonly Dictionary<XRRayInteractor, LayerMask> _rayMasks = new Dictionary<XRRayInteractor, LayerMask>();
        readonly List<LocomotionProvider> _pausedLocomotion = new List<LocomotionProvider>();
        readonly Dictionary<XRBaseInteractor, InteractionLayerMask> _interactionLayers =
            new Dictionary<XRBaseInteractor, InteractionLayerMask>();

        public void Initialize(GameMenu menu, GameObject rig)
        {
            _menu = menu;
            _rig = rig;
            _pause = new InputAction("Workshop pause", InputActionType.Button);
            _pause.AddBinding("<XRController>/menuButton");
            _pause.AddBinding("<XRController>/secondaryButton");
            _pause.Enable();

            var events = EventSystem.current;
            if (events == null)
                events = new GameObject("VR Menu Event System", typeof(EventSystem)).GetComponent<EventSystem>();
            var module = events.GetComponent<XRUIInputModule>();
            if (module == null)
            {
                // Only one input module should drive this event system.
                foreach (var existing in events.GetComponents<BaseInputModule>()) existing.enabled = false;
                module = events.gameObject.AddComponent<XRUIInputModule>();
            }
            module.enabled = true;
            module.enableXRInput = true;

            var panel = new GameObject("Workshop VR Menu", typeof(RectTransform), typeof(Canvas),
                typeof(TrackedDeviceGraphicRaycaster), typeof(Image));
            panel.layer = MenuLayer;
            panel.transform.SetParent(transform, false);
            _canvas = panel.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 100;
            ((RectTransform)panel.transform).sizeDelta = new Vector2(640, 480);
            panel.transform.localScale = Vector3.one * 0.002f;
            panel.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.07f, 1f);
            _content = Rect(panel.transform, "Menu content", Vector2.zero, new Vector2(640, 480));
            _title = Label(_content, "ROBOT SHOP", new Vector2(0, 160), new Vector2(600, 70), 42);
            var play = MenuButton(_content, "Graj", 45, _menu.Resume);
            _playButton = play;
            _playLabel = play.GetComponentInChildren<Text>();
            MenuButton(_content, "Wyjście", -55, _menu.QuitGame);
            Label(_content, "Celuj i wciśnij Trigger (symulator: G).\nMenu lub B / Y: pauza / wznów",
                new Vector2(0, -165), new Vector2(600, 85), 23);
            Show(menu.IsOpen, false);
        }

        void Update()
        {
            if (_pause != null && _pause.WasPressedThisFrame()) _menu.TogglePause();
        }

        void LateUpdate()
        {
            if (_canvas == null || !_menu.IsOpen) return;
            HideWorkshop();
            var camera = _rig.GetComponentInChildren<Camera>();
            if (camera == null) return;
            // Cover the complete view, including asymmetric stereo projections, and
            // follow tracking while open so looking around cannot expose its edges.
            _canvas.worldCamera = camera;
            float distance = Mathf.Max(1.5f, camera.nearClipPlane + 0.1f);
            _canvas.transform.SetPositionAndRotation(camera.transform.position + camera.transform.forward * distance,
                camera.transform.rotation);
            Vector2 halfSize = Vector2.zero;
            if (camera.stereoEnabled)
            {
                IncludeFrustum(camera, distance, Camera.MonoOrStereoscopicEye.Left, ref halfSize);
                IncludeFrustum(camera, distance, Camera.MonoOrStereoscopicEye.Right, ref halfSize);
                halfSize.x += camera.stereoSeparation;
            }
            else IncludeFrustum(camera, distance, Camera.MonoOrStereoscopicEye.Mono, ref halfSize);
            Vector2 panelSize = halfSize * (2.02f / 0.002f);
            ((RectTransform)_canvas.transform).sizeDelta = panelSize;
            _content.localScale = Vector3.one * Mathf.Min(panelSize.x / 640f, panelSize.y / 480f) * 0.9f;

            // Grip is G in both bundled simulators. UI normally listens to Trigger,
            // so explicitly submit the hovered menu button for this shortcut.
            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
                ActivatePointedButton();
        }

        void IncludeFrustum(Camera camera, float distance, Camera.MonoOrStereoscopicEye eye, ref Vector2 halfSize)
        {
            camera.CalculateFrustumCorners(new UnityEngine.Rect(0, 0, 1, 1), distance, eye, _frustumCorners);
            foreach (var corner in _frustumCorners)
            {
                halfSize.x = Mathf.Max(halfSize.x, Mathf.Abs(corner.x));
                halfSize.y = Mathf.Max(halfSize.y, Mathf.Abs(corner.y));
            }
        }

        void ActivatePointedButton()
        {
            Button target = null;
            foreach (var interactor in _interactionLayers.Keys)
            {
                if (interactor == null || !interactor.isActiveAndEnabled) continue;
                RaycastResult hit;
                bool hasHit;
                if (interactor is NearFarInteractor nearFar)
                    hasHit = nearFar.TryGetCurrentUIRaycastResult(out hit);
                else if (interactor is XRRayInteractor ray)
                    hasHit = ray.TryGetCurrentUIRaycastResult(out hit);
                else continue;
                if (!hasHit || hit.gameObject == null) continue;
                var button = hit.gameObject.GetComponentInParent<Button>();
                if (button == null || !button.transform.IsChildOf(_content) || !button.IsInteractable()) continue;
                // G is shared by both simulated hands. Prefer Play / Resume
                // over Quit, regardless of controller order or hit distance.
                if (target == null || button == _playButton) target = button;
            }
            // Invoke only one button, even when both simulated hands point at it.
            if (target != null) target.onClick.Invoke();
        }

        public void Show(bool visible, bool hasStarted)
        {
            if (_canvas == null) return;
            _canvas.gameObject.SetActive(visible);
            _title.text = hasStarted ? "Pauza" : "ROBOT SHOP";
            _playLabel.text = hasStarted ? "Wznów" : "Graj";
            if (visible)
            {
                HideWorkshop();
                foreach (var provider in _rig.GetComponentsInChildren<LocomotionProvider>())
                {
                    if (!provider.enabled) continue;
                    _pausedLocomotion.Add(provider);
                    provider.enabled = false;
                }
                // Keep tracked UI rays active while preventing grabs and world selections.
                foreach (var interactor in _rig.GetComponentsInChildren<XRBaseInteractor>())
                {
                    if (_interactionLayers.ContainsKey(interactor)) continue;
                    _interactionLayers.Add(interactor, interactor.interactionLayers);
                    interactor.interactionLayers = 0;
                }
            }
            else RestoreRig();
        }

        void RestoreRig()
        {
            foreach (var entry in _curveMasks)
                if (entry.Key != null) entry.Key.raycastMask = entry.Value;
            _curveMasks.Clear();
            foreach (var entry in _rayMasks)
                if (entry.Key != null) entry.Key.raycastMask = entry.Value;
            _rayMasks.Clear();
            foreach (var entry in _cameraStates)
            {
                if (entry.Key == null) continue;
                entry.Key.cullingMask = entry.Value.cullingMask;
                entry.Key.clearFlags = entry.Value.clearFlags;
                entry.Key.backgroundColor = entry.Value.backgroundColor;
            }
            _cameraStates.Clear();
            foreach (var entry in _rigVisualLayers)
                if (entry.Key != null) entry.Key.layer = entry.Value;
            _rigVisualLayers.Clear();
            foreach (var provider in _pausedLocomotion)
                if (provider != null) provider.enabled = true;
            _pausedLocomotion.Clear();
            foreach (var entry in _interactionLayers)
                if (entry.Key != null) entry.Key.interactionLayers = entry.Value;
            _interactionLayers.Clear();
        }

        void HideWorkshop()
        {
            // The Starter Assets pointer mask includes Default, UI, and Teleport,
            // but excludes our dedicated menu layer. UI hit testing uses that same
            // mask, independently of the camera and XRI interaction layer masks.
            // While paused, also keep invisible workshop colliders out of the ray.
            foreach (var caster in _rig.GetComponentsInChildren<CurveInteractionCaster>(true))
            {
                if (!_curveMasks.ContainsKey(caster)) _curveMasks.Add(caster, caster.raycastMask);
                caster.raycastMask = 1 << MenuLayer;
            }
            foreach (var ray in _rig.GetComponentsInChildren<XRRayInteractor>(true))
            {
                if (!_rayMasks.ContainsKey(ray)) _rayMasks.Add(ray, ray.raycastMask);
                ray.raycastMask = 1 << MenuLayer;
            }
            // Depth testing lets nearby props cover a world-space canvas. Exclude
            // the workshop while retaining the rig's controller models and pointers.
            // Repeat to include rig visuals instantiated after initialization.
            foreach (var camera in _rig.GetComponentsInChildren<Camera>(true))
            {
                if (!_cameraStates.ContainsKey(camera))
                    _cameraStates.Add(camera, new CameraState
                    {
                        cullingMask = camera.cullingMask,
                        clearFlags = camera.clearFlags,
                        backgroundColor = camera.backgroundColor
                    });
                camera.cullingMask = 1 << MenuLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.045f, 0.07f, 1f);
            }
            // Include meshes, skinned hands, reticles, and aiming rays. Save each
            // object's original layer so gameplay rendering is restored on resume.
            foreach (var visual in _rig.GetComponentsInChildren<Renderer>(true))
            {
                if (!_rigVisualLayers.ContainsKey(visual.gameObject))
                    _rigVisualLayers.Add(visual.gameObject, visual.gameObject.layer);
                visual.gameObject.layer = MenuLayer;
            }
        }

        void OnDisable()
        {
            _pause?.Disable();
            RestoreRig();
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void OnDestroy() => _pause?.Dispose();

        static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Text Label(Transform parent, string text, Vector2 position, Vector2 size, int fontSize)
        {
            var label = Rect(parent, text, position, size).gameObject.AddComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        static Button MenuButton(Transform parent, string text, float y, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, text, new Vector2(0, y), new Vector2(500, 80));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.3f, 0.4f);
            colors.highlightedColor = new Color(0.2f, 0.6f, 0.7f);
            colors.pressedColor = new Color(0.08f, 0.2f, 0.28f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(rect, text, Vector2.zero, rect.sizeDelta, 32);
            return button;
        }
    }
}
