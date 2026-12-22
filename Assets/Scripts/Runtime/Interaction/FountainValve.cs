using System.Collections;
using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Vanne de fontainier (« regard ») : ACTIVATE fait tourner le volant, puis ouvre (ou referme) l'alimentation
    /// de sa fontaine. Retours : rotation du volant, cliquetis 3D, marqueur doré et icône de minimap
    /// orange (sèche) → bleue (active), jets d'eau, toast + compteur du HUD via GrandesEauxManager.
    /// Une fois les 12 fontaines ouvertes, les vannes restent ouvertes pour la finale.
    /// </summary>
    public class FountainValve : Interactable
    {
        public FountainSlot fountain;
        [Tooltip("Volant qui tourne autour de son axe local Y.")]
        public Transform wheel;
        public Renderer marker;
        public Renderer minimapIcon;
        public float turnDuration = 1.1f;

        public static readonly Color DryColor = new Color(1f, 0.55f, 0.10f);
        public static readonly Color RunningColor = new Color(0.30f, 0.80f, 1f);

        public bool IsOpen { get; private set; }
        public bool IsTurning { get; private set; }

        public override string ActionLabel => IsOpen ? "Fermer la vanne" : "Ouvrir la vanne";
        public override bool CanInteract => fountain && !IsTurning && !(IsOpen && GrandesEauxManager.IsCompleted);

        AudioSource audioSource;
        MaterialPropertyBlock block;

        void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 2f;
            audioSource.maxDistance = 25f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            block = new MaterialPropertyBlock();
        }

        void Start()
        {
            if (fountain) IsOpen = fountain.IsRunning;
            if (fountain && (string.IsNullOrEmpty(displayName) || displayName == "Objet"))
                displayName = "Vanne — " + fountain.displayName;
            RefreshColors();
        }

        public override void Interact()
        {
            if (!CanInteract) return;
            StartCoroutine(Turn(!IsOpen));
        }

        IEnumerator Turn(bool open)
        {
            IsTurning = true;
            audioSource.PlayOneShot(Sons.Cliquetis, 0.9f);
            float t = 0f;
            Quaternion start = wheel ? wheel.localRotation : Quaternion.identity;
            while (t < turnDuration)
            {
                t += Time.deltaTime;
                if (wheel) wheel.localRotation = start * Quaternion.Euler(0f, (open ? 1f : -1f) * 360f * Mathf.SmoothStep(0f, 1f, t / turnDuration), 0f);
                yield return null;
            }
            IsOpen = open;
            IsTurning = false;
            RefreshColors();
            GrandesEauxManager.SetRunning(fountain, open);
        }

        void RefreshColors()
        {
            var c = IsOpen ? RunningColor : DryColor;
            foreach (var r in new[] { marker, minimapIcon })
            {
                if (!r) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                block.SetColor("_EmissionColor", c * 1.5f);
                r.SetPropertyBlock(block);
            }
        }
    }
}
