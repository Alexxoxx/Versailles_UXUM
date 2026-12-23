using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Objet sur lequel le verbe unique ACTIVATE (touche E ou clic gauche) peut s'appliquer.
    /// Le PlayerInteractor sélectionne l'Interactable visé (réticule) ; le HUD affiche le prompt
    /// « [E] / Clic  &lt;ActionLabel&gt; » et l'objet est mis en surbrillance dorée.
    /// Nécessite un Collider (non trigger) sur l'objet ou un de ses enfants.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Objet";
        [Tooltip("Renderers remplacés par le matériau de surbrillance quand l'objet est visé.")]
        public Renderer[] highlightRenderers = new Renderer[0];
        public Material highlightMaterial;

        public virtual string ActionLabel => "Activer";
        public virtual bool CanInteract => true;
        public bool IsHighlighted { get; private set; }

        Material[][] originals;

        /// <summary>Appelé par le PlayerInteractor quand le visiteur appuie sur E / clic gauche.</summary>
        public abstract void Interact();

        public void SetHighlighted(bool on)
        {
            if (on == IsHighlighted || !highlightMaterial) { IsHighlighted = on; return; }
            IsHighlighted = on;
            if (originals == null)
            {
                originals = new Material[highlightRenderers.Length][];
                for (int i = 0; i < highlightRenderers.Length; i++)
                    originals[i] = highlightRenderers[i] ? highlightRenderers[i].sharedMaterials : null;
            }
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                var r = highlightRenderers[i];
                if (!r || originals[i] == null) continue;
                if (on)
                {
                    var mats = new Material[originals[i].Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = highlightMaterial;
                    r.sharedMaterials = mats;
                }
                else r.sharedMaterials = originals[i];
            }
        }

        protected virtual void OnDisable() => SetHighlighted(false);
    }
}
