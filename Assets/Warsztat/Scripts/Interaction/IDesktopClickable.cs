namespace Warsztat.Interaction
{
    /// <summary>
    /// Obiekt, który w trybie Desktop reaguje na kliknięcie lewym przyciskiem myszy
    /// (przycisk maszyny, włącznik, radio, szuflada, robot).
    /// </summary>
    public interface IDesktopClickable
    {
        void DesktopClick();
    }
}
