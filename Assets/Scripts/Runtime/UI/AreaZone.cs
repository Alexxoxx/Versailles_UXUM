using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Zone nommée du domaine. Le HUD (haut gauche) affiche la zone où se trouve le visiteur.
    /// En cas de chevauchement, la zone de plus forte <see cref="priority"/> l'emporte (ex. : intérieur > jardin).
    /// Toutes les zones du domaine seront configurées en S3 (Enzo) ; en S1 seules des zones d'exemple existent.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class AreaZone : MonoBehaviour
    {
        public string areaName = "Zone";
        [TextArea(2, 5)] public string description = "";
        public int priority = 0;

        BoxCollider box;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        public bool Contains(Vector3 worldPos)
        {
            if (!box) box = GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(worldPos) - box.center;
            Vector3 h = box.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        void OnDrawGizmosSelected()
        {
            if (!box) box = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.86f, 0.71f, 0.33f, 0.15f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.86f, 0.71f, 0.33f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
