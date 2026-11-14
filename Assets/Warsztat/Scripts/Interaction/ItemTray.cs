using UnityEngine;
using Warsztat.Game;

namespace Warsztat.Interaction
{
    /// <summary>
    /// Koszyk dla robota: wykrywa przedmiot, który leży spokojnie w koszyku
    /// (nie jest trzymany i prawie się nie rusza). Robot sprawdza go, gdy jest wolny.
    /// </summary>
    public class ItemTray : MonoBehaviour
    {
        [Tooltip("Rozmiar obszaru wykrywania (nad dnem koszyka)")]
        public Vector3 areaSize = new Vector3(0.28f, 0.14f, 0.28f);
        public float maxSettledSpeed = 0.15f;

        readonly Collider[] _hits = new Collider[16];

        Vector3 Center => transform.position + transform.up * (areaSize.y * 0.5f);

        /// <summary>Zwraca pierwszy przedmiot leżący w koszyku albo null.</summary>
        public GrabbableItem GetSettledItem()
        {
            int n = Physics.OverlapBoxNonAlloc(Center, areaSize * 0.5f, _hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var item = _hits[i].GetComponentInParent<GrabbableItem>();
                if (item == null || item.IsHeld || item.IsTakenByRobot) continue;
                if (item.Body.linearVelocity.magnitude > maxSettledSpeed) continue;
                return item;
            }
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = GameColor.TrayGizmo.ToUnityColor();
            Gizmos.matrix = Matrix4x4.TRS(Center, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, areaSize);
        }
    }
}
