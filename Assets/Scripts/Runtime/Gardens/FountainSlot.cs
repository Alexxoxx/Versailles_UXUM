using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Emplacement d'une des 12 fontaines du cahier des charges (numéro 1..12 + nom historique).
    /// Regroupe ses jets (ParticleSystem) et permet de les allumer / couper.
    ///
    /// S1 : posé par le kit Terrasse / Parterre d'Eau (fontaines 1–2), sèches par défaut.
    /// S2 : sera piloté par FountainValve / GrandesEauxManager (Enzo) — garder cette API stable :
    ///      <see cref="index"/>, <see cref="displayName"/>, <see cref="IsRunning"/>, <see cref="SetRunning"/>.
    /// </summary>
    public class FountainSlot : MonoBehaviour
    {
        [Range(1, 12)] public int index = 1;
        public string displayName = "Fontaine";
        public bool startRunning = false;
        public ParticleSystem[] jets = new ParticleSystem[0];

        public bool IsRunning { get; private set; }

        void Awake()
        {
            if (jets == null || jets.Length == 0) jets = GetComponentsInChildren<ParticleSystem>(true);
            SetRunning(startRunning);
        }

        public void SetRunning(bool running)
        {
            IsRunning = running;
            foreach (var ps in jets)
            {
                if (!ps) continue;
                if (running) ps.Play(true);
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        [ContextMenu("Basculer (test)")]
        public void Toggle() => SetRunning(!IsRunning);

        void OnDrawGizmos()
        {
            Gizmos.color = IsRunning ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 1.2f);
        }
    }
}
