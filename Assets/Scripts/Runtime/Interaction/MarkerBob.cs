using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>Marqueur doré flottant au-dessus d'une vanne : rotation lente + flottement, pour être repéré de loin.</summary>
    public class MarkerBob : MonoBehaviour
    {
        public float spinSpeed = 70f;
        public float bobHeight = 0.15f;
        public float bobSpeed = 1.6f;

        Vector3 basePos;
        float phase;

        void Awake()
        {
            basePos = transform.localPosition;
            phase = Random.value * 10f;
        }

        void Update()
        {
            transform.localPosition = basePos + Vector3.up * Mathf.Sin((Time.time + phase) * bobSpeed) * bobHeight;
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
