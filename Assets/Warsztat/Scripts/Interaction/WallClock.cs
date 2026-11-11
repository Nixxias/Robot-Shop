using UnityEngine;

namespace Warsztat.Interaction
{
    /// <summary>Zegar ścienny pokazujący prawdziwą godzinę (wskazówki obracają się wokół lokalnej osi Z).</summary>
    public class WallClock : MonoBehaviour
    {
        public Transform hourHand, minuteHand, secondHand;

        void Update()
        {
            System.DateTime now = System.DateTime.Now;
            float s = now.Second + now.Millisecond / 1000f;
            float m = now.Minute + s / 60f;
            float h = now.Hour % 12 + m / 60f;
            Set(secondHand, s * 6f);
            Set(minuteHand, m * 6f);
            Set(hourHand, h * 30f);
        }

        // ujemny kąt = zgodnie ze wskazówkami zegara dla patrzącego na tarczę
        static void Set(Transform t, float degrees)
        {
            if (t != null) t.localRotation = Quaternion.Euler(0f, 0f, -degrees);
        }
    }
}
