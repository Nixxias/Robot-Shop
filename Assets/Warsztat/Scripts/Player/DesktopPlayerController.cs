using UnityEngine;
using UnityEngine.InputSystem;
using Warsztat.Interaction;
using Warsztat.Machine;

namespace Warsztat.Player
{
    /// <summary>
    /// Sterowanie bez gogli – do testów i demonstracji na zwykłym komputerze.
    ///  WASD – chodzenie, mysz – rozglądanie,
    ///  LPM – podnieś / upuść przedmiot, naciśnij przycisk, włącznik, radio, szufladę, porozmawiaj z robotem,
    ///  PPM (trzymając przedmiot) – rzuć, kółko myszy na pokrętle – zmiana mocy,
    ///  R – przywróć przedmioty na miejsca, Esc – menu pauzy.
    /// </summary>
    public class DesktopPlayerController : MonoBehaviour
    {
        public float moveSpeed = 1.6f;
        public float lookSensitivity = 0.12f;
        public float reach = 2.5f;
        public float throwSpeed = 4f;
        public Vector2 roomHalfSize = new Vector2(2.7f, 2.7f);

        Camera _cam;
        float _yaw, _pitch;
        GrabbableItem _held;
        float _holdDistance = 0.7f;
        HoverHighlight _hover;
        GrabbableItem _aimedItem;
        MachineDial _aimedDial;
        GameMenu _menu;

        void Awake()
        {
            _menu = GetComponent<GameMenu>();
            if (_menu == null) _menu = gameObject.AddComponent<GameMenu>();
        }

        void Start()
        {
            _cam = GetComponentInChildren<Camera>();
            _yaw = transform.eulerAngles.y;
            Cursor.lockState = _menu.IsOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = _menu.IsOpen;
        }

        void Update()
        {
            if (_menu.BlocksInput)
            {
                ClearAim();
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null)
            {
                ClearAim();
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                ClearAim();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            // rozglądanie
            Vector2 d = mouse.delta.ReadValue() * lookSensitivity;
            _yaw += d.x;
            _pitch = Mathf.Clamp(_pitch - d.y, -80f, 80f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // chodzenie
            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            Vector3 move = transform.right * x + transform.forward * z;
            if (move.sqrMagnitude > 1f) move.Normalize();
            Vector3 p = transform.position + move * (moveSpeed * Time.deltaTime);
            p.x = Mathf.Clamp(p.x, -roomHalfSize.x, roomHalfSize.x);
            p.z = Mathf.Clamp(p.z, -roomHalfSize.y, roomHalfSize.y);
            transform.position = p;

            UpdateAim();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_held != null) Release(false);
                else Interact();
            }
            if (_held != null && mouse.rightButton.wasPressedThisFrame) Release(true);

            float scroll = mouse.scroll.ReadValue().y;
            if (_aimedDial != null && Mathf.Abs(scroll) > 0.01f) _aimedDial.Nudge(Mathf.Sign(scroll) * 15f);

            if (kb.rKey.wasPressedThisFrame)
            {
                if (_held != null) Release(false);
                foreach (var item in FindObjectsByType<GrabbableItem>(FindObjectsSortMode.None))
                    if (!item.IsTakenByRobot) item.Respawn();
            }
        }

        void FixedUpdate()
        {
            if (_menu.BlocksInput || _held == null) return;
            Rigidbody rb = _held.Body;
            Vector3 target = _cam.transform.position + _cam.transform.forward * _holdDistance;
            Vector3 v = (target - rb.position) / Time.fixedDeltaTime;
            rb.linearVelocity = Vector3.ClampMagnitude(v * 0.5f, 8f);
            rb.angularVelocity *= 0.8f;
        }

        bool Aim(out RaycastHit hit) =>
            Physics.Raycast(_cam.transform.position, _cam.transform.forward, out hit, reach, ~0, QueryTriggerInteraction.Ignore);

        void UpdateAim()
        {
            HoverHighlight newHover = null;
            _aimedItem = null;
            _aimedDial = null;
            if (_held == null && Aim(out var hit))
            {
                newHover = hit.collider.GetComponentInParent<HoverHighlight>();
                _aimedItem = hit.collider.GetComponentInParent<GrabbableItem>();
                _aimedDial = hit.collider.GetComponentInParent<MachineDial>();
            }
            SetHover(newHover);
        }

        void OnDisable() => ClearAim();

        void ClearAim()
        {
            _aimedItem = null;
            _aimedDial = null;
            SetHover(null);
        }

        void SetHover(HoverHighlight newHover)
        {
            if (newHover == _hover) return;
            if (_hover != null) _hover.SetDesktopHover(false);
            _hover = newHover;
            if (_hover != null) _hover.SetDesktopHover(true);
        }

        void Interact()
        {
            if (!Aim(out var hit)) return;

            var clickable = hit.collider.GetComponentInParent<IDesktopClickable>();
            if (clickable != null) { clickable.DesktopClick(); return; }

            var item = hit.collider.GetComponentInParent<GrabbableItem>();
            if (item != null)
            {
                _held = item;
                _holdDistance = Mathf.Clamp(hit.distance, 0.5f, 1.2f);
                item.Body.useGravity = false;
                item.SetHeld(true);
                ClearAim();
            }
        }

        void Release(bool throwIt)
        {
            Rigidbody rb = _held.Body;
            rb.useGravity = true;
            if (throwIt) rb.linearVelocity += _cam.transform.forward * throwSpeed;
            _held.SetHeld(false);
            _held = null;
        }

        void OnGUI()
        {
            if (_menu.BlocksInput || Cursor.lockState != CursorLockMode.Locked) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            float centerX = Screen.width / 2f;
            float centerY = Screen.height / 2f;
            GUI.Label(new Rect(centerX - 20, centerY - 20, 40, 40), _hover != null ? "[+]" : "+", style);
            if (_aimedItem != null)
            {
                var name = new GUIContent(_aimedItem.displayName);
                float width = style.CalcSize(name).x + 24f;
                var rect = new Rect(centerX - width / 2f, centerY + 24f, width, 32f);
                GUI.Box(rect, GUIContent.none);
                GUI.Label(rect, name, style);
            }
            GUI.Label(new Rect(12, Screen.height - 34, 1100, 30),
                "WASD – ruch | LPM – chwyć / upuść / naciśnij / rozmawiaj | PPM – rzuć | kółko na pokrętle – moc | R – reset przedmiotów | Esc – menu pauzy");
        }
    }
}
