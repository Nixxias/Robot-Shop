using UnityEngine;
using UnityEngine.XR;

namespace Warsztat.Player
{
    /// <summary>
    /// Wybiera sterowanie: VR (gogle) albo Desktop (mysz + klawiatura).
    /// Auto = VR, gdy gogle są podłączone i aktywne; w przeciwnym razie Desktop.
    /// Do testów z XR Device Simulator ustaw tryb na VR.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class PlayerModeSelector : MonoBehaviour
    {
        public enum Mode { Auto, VR, Desktop }

        public Mode mode = Mode.Auto;
        public GameObject xrRig;
        public GameObject desktopRig;

        void Awake()
        {
            bool vr = mode == Mode.VR || (mode == Mode.Auto && XRSettings.isDeviceActive);
            if (xrRig == null) vr = false;

            if (xrRig != null) xrRig.SetActive(vr);
            if (desktopRig != null) desktopRig.SetActive(!vr);

            if (vr)
                gameObject.AddComponent<GameMenu>().ConfigureVR(xrRig);

            Debug.Log($"[Warsztat] Tryb gracza: {(vr ? "VR" : "Desktop (WASD + mysz)")}");
        }
    }
}
