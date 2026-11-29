using UnityEngine;
using UnityEngine.InputSystem;

namespace Warsztat.Player
{
    /// <summary>Start and pause state shared by desktop and VR menus.</summary>
    [DefaultExecutionOrder(-900)]
    public class GameMenu : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public bool BlocksInput => IsOpen || _closedFrame == Time.frameCount;

        bool _hasStarted;
        int _closedFrame = -1;
        float _previousTimeScale;
        bool _previousAudioPause;
        GUIStyle _titleStyle, _subtitleStyle, _buttonStyle;
        VRGameMenu _vrMenu;

        public void ConfigureVR(GameObject rig)
        {
            _vrMenu = gameObject.AddComponent<VRGameMenu>();
            _vrMenu.Initialize(this, rig);
        }

        public void TogglePause()
        {
            if (!_hasStarted) return;
            if (IsOpen) Resume();
            else Open();
        }

        void Awake() => Open();

        void Update()
        {
            if (!_hasStarted || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            TogglePause();
        }

        void Open()
        {
            if (IsOpen) return;
            _previousTimeScale = Time.timeScale;
            _previousAudioPause = AudioListener.pause;
            IsOpen = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_vrMenu != null) _vrMenu.Show(true, _hasStarted);
        }

        public void Resume()
        {
            _hasStarted = true;
            _closedFrame = Time.frameCount;
            RestoreSimulation();
            Cursor.lockState = _vrMenu == null ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = false;
        }

        void RestoreSimulation()
        {
            if (!IsOpen) return;
            Time.timeScale = _previousTimeScale;
            AudioListener.pause = _previousAudioPause;
            IsOpen = false;
            if (_vrMenu != null) _vrMenu.Show(false, _hasStarted);
        }

        void OnDisable()
        {
            RestoreSimulation();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void QuitGame()
        {
            RestoreSimulation();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnGUI()
        {
            if (!IsOpen || _vrMenu != null) return;

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
                };
                _subtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true
                };
                _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }

            // Scale the panel down on small windows while keeping its buttons usable.
            Matrix4x4 previousMatrix = GUI.matrix;
            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            GUI.depth = -100;
            GUI.color = new Color(0.04f, 0.06f, 0.09f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;

            float scale = Mathf.Min(1f, Screen.width / 480f, Screen.height / 420f);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(Screen.width / 2f, Screen.height / 2f, 0f),
                Quaternion.identity, Vector3.one * scale);
            GUILayout.BeginArea(new Rect(-220f, -170f, 440f, 340f), GUI.skin.box);
            GUILayout.Space(24f);
            GUILayout.Label(_hasStarted ? "Pauza" : "ROBOT SHOP", _titleStyle, GUILayout.Height(56f));
            GUILayout.Label(_hasStarted ? "Przerwa w pracy warsztatowej." : "Warsztat R-1", _subtitleStyle);
            GUILayout.Space(28f);
            if (GUILayout.Button(_hasStarted ? "Wznów" : "Graj", _buttonStyle, GUILayout.Height(56f)))
                Resume();
            GUILayout.Space(12f);
            if (GUILayout.Button("Wyjście", _buttonStyle, GUILayout.Height(56f)))
                QuitGame();
            GUILayout.Space(16f);
            GUILayout.Label(_hasStarted ? "Naciśnij ESC aby wznowić" : "Pomóż R-1 zrealizować zlecenie warsztatowe.", _subtitleStyle);
            GUILayout.EndArea();
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }
    }
}
