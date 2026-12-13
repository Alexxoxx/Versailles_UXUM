using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM
{
    /// <summary>
    /// Avatar low-poly du visiteur (généré par le menu « Versailles UXUM/S1 Caméra/Créer le prefab Player_Visitor »).
    /// - Masqué en 1re personne : les renderers passent en « ShadowsOnly » (le visiteur garde son ombre au sol).
    /// - Petite animation procédurale de marche (balancement bras/jambes) tirée de la vitesse du CharacterController.
    /// </summary>
    public class VisitorAvatar : MonoBehaviour
    {
        [Header("Membres animés (optionnels)")]
        public Transform leftArm, rightArm, leftLeg, rightLeg;

        [Header("Animation de marche")]
        public float swingAngle = 28f;
        public float strideFrequency = 1.6f;

        public bool HiddenInFirstPerson { get; private set; }

        Renderer[] renderers;
        CharacterController cc;
        float phase, amount;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            cc = GetComponentInParent<CharacterController>();
        }

        public void SetFirstPersonHidden(bool hidden)
        {
            if (renderers == null) Awake();
            HiddenInFirstPerson = hidden;
            foreach (var r in renderers)
                if (r) r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        void Update()
        {
            if (!cc) return;
            Vector3 v = cc.velocity; v.y = 0f;
            float speed = v.magnitude;
            amount = Mathf.MoveTowards(amount, Mathf.Clamp01(speed / 4.5f), Time.deltaTime * 4f);
            phase += Time.deltaTime * strideFrequency * Mathf.Max(speed, 0.01f) * Mathf.PI * 0.5f;

            float a = Mathf.Sin(phase) * swingAngle * amount;
            Swing(leftArm, a);
            Swing(rightArm, -a);
            Swing(leftLeg, -a);
            Swing(rightLeg, a);
        }

        static void Swing(Transform limb, float angle)
        {
            if (limb) limb.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
