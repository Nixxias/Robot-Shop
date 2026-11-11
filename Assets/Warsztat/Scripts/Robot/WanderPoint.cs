using UnityEngine;

namespace Warsztat.Robot
{
    /// <summary>
    /// Punkt, do którego robot chodzi, gdy się nudzi. Robot staje tu, patrzy na lookAt
    /// i mówi komentarz ("{czas}" zostanie zastąpione aktualną godziną).
    /// </summary>
    public class WanderPoint : MonoBehaviour
    {
        public string label = "coś ciekawego";
        [TextArea] public string comment = "";
        public Transform lookAt;

        public string Comment => comment.Replace("{czas}", System.DateTime.Now.ToString("HH:mm"));
    }
}
