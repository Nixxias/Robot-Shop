using UnityEngine;

namespace Warsztat.Game
{
    public enum GameColor
    {
        Green,
        Amber,
        Red,
        Black,
        White,
        GoalMarker,
        Hover,
        MachineRunning,
        MachineStopped,
        MachineUnpowered,
        FuseReady,
        FuseWarning,
        FuseWarningDim,
        RobotEyes,
        RobotHurt,
        RadioPlaying,
        RadioStopped,
        LampUnpowered,
        TrayGizmo
    }

    public static class GamePalette
    {
        public static Color ToUnityColor(this GameColor color) => color switch
        {
            GameColor.Green => new Color32(124, 252, 124, 255),
            GameColor.Amber => new Color32(255, 213, 74, 255),
            GameColor.Red => new Color32(255, 107, 91, 255),
            GameColor.Black => Color.black,
            GameColor.White => Color.white,
            GameColor.GoalMarker => new Color(0.10f, 0.95f, 0.27f),
            GameColor.Hover => new Color(1f, 0.85f, 0.3f),
            GameColor.MachineRunning => new Color(0.1f, 0.95f, 0.25f),
            GameColor.MachineStopped => new Color(0.85f, 0.1f, 0.1f),
            GameColor.MachineUnpowered => new Color(0.05f, 0.05f, 0.05f),
            GameColor.FuseReady => new Color(0.1f, 0.9f, 0.2f),
            GameColor.FuseWarning => new Color(1f, 0.1f, 0.05f),
            GameColor.FuseWarningDim => new Color(0.2f, 0f, 0f),
            GameColor.RobotEyes => new Color(0.2f, 0.9f, 1f),
            GameColor.RobotHurt => new Color(1f, 0.3f, 0.2f),
            GameColor.RadioPlaying => new Color(0.2f, 1f, 0.3f),
            GameColor.RadioStopped => new Color(0.3f, 0.05f, 0.05f),
            GameColor.LampUnpowered => new Color(0.25f, 0.25f, 0.25f),
            GameColor.TrayGizmo => new Color(0.2f, 0.6f, 1f, 0.5f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(color), color, null)
        };

        public static string ToRichTextHex(this GameColor color) =>
            "#" + ColorUtility.ToHtmlStringRGB(color.ToUnityColor());
    }
}
