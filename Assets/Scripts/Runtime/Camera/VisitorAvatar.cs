using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM
{
    /// <summary>
    /// Avatar articulé du visiteur (généré par « Versailles UXUM/S1 Caméra/1. Créer le prefab Player_Visitor »).
    /// - Masqué en 1re personne : les renderers passent en « ShadowsOnly » (le visiteur garde son ombre au sol).
    /// - Animation procédurale réaliste : hanches + flexion des genoux, épaules + flexion des coudes,
    ///   contre-rotation du buste, léger rebond de pas (sans affecter la caméra), respiration à l'arrêt
    ///   et suivi discret du regard vertical sur la tête.
    /// </summary>
    public class VisitorAvatar : MonoBehaviour
    {
        [Header("Membres principaux")]
        public Transform torso;
        public Transform head;
        public Transform leftArm, rightArm;
        public Transform leftForearm, rightForearm;
        public Transform leftLeg, rightLeg;
        public Transform leftShin, rightShin;

        [Header("Suivi du regard (optionnel)")]
        public Transform cameraPivot;

        [Header("Animation de marche")]
        public float swingAngle = 30f;
        public float kneeBendMax = 44f;
        public float elbowBendBase = 10f;
        public float elbowBendSwing = 26f;
        public float strideFrequency = 1.55f;

        public bool HiddenInFirstPerson { get; private set; }

        Renderer[] renderers;
        bool visibilityInitialized;
        CharacterController cc;
        Vector3 torsoBasePos;
        float phase, amount, sprintBlend, idleTime;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            cc = GetComponentInParent<CharacterController>();
            if (torso) torsoBasePos = torso.localPosition;
        }

        public void SetFirstPersonHidden(bool hidden)
        {
            if (renderers == null) Awake();
            if (visibilityInitialized && HiddenInFirstPerson == hidden) return;
            visibilityInitialized = true;
            HiddenInFirstPerson = hidden;
            foreach (var r in renderers)
                if (r) r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            idleTime += dt;

            float speed = 0f;
            if (cc)
            {
                Vector3 v = cc.velocity;
                v.y = 0f;
                speed = v.magnitude;
            }

            float targetAmt = Mathf.Clamp01(speed / 4.2f);
            float targetSprint = Mathf.Clamp01((speed - 4.8f) / 3.5f);
            amount = Mathf.MoveTowards(amount, targetAmt, dt * 6f);
            sprintBlend = Mathf.MoveTowards(sprintBlend, targetSprint, dt * 5f);

            // Cadence proportionnelle à la vitesse réelle pour éviter l'effet de glissement des pieds
            float stepRate = strideFrequency * Mathf.Lerp(0.85f, 1.25f, sprintBlend);
            phase += dt * stepRate * Mathf.Max(speed, 0.01f) * Mathf.PI * 0.48f;

            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);
            float amp = swingAngle * Mathf.Lerp(1f, 1.32f, sprintBlend) * amount;

            // --- Jambes : hanche + flexion naturelle du genou lors du rappel arrière / levée de jambe
            float legL = -s * amp;
            float legR = s * amp;
            float kneeL = Mathf.Clamp01(Mathf.Sin(phase - 0.65f) * 0.65f + 0.35f) * kneeBendMax * amount;
            float kneeR = Mathf.Clamp01(Mathf.Sin(phase + Mathf.PI - 0.65f) * 0.65f + 0.35f) * kneeBendMax * amount;

            SetPitch(leftLeg, legL);
            SetPitch(rightLeg, legR);
            SetPitch(leftShin, kneeL);
            SetPitch(rightShin, kneeR);

            // --- Bras : balancement opposé aux jambes + léger angle naturel des coudes
            float idleArm = Mathf.Sin(idleTime * 1.4f) * 1.6f * (1f - amount);
            float armL = s * amp * 0.78f + idleArm;
            float armR = -s * amp * 0.78f - idleArm;
            float elbowL = -(elbowBendBase + Mathf.Clamp01(-s) * elbowBendSwing * amount + sprintBlend * 22f * amount);
            float elbowR = -(elbowBendBase + Mathf.Clamp01(s) * elbowBendSwing * amount + sprintBlend * 22f * amount);

            if (leftArm) leftArm.localRotation = Quaternion.Euler(armL, 0f, -4.5f);
            if (rightArm) rightArm.localRotation = Quaternion.Euler(armR, 0f, 4.5f);
            SetPitch(leftForearm, elbowL);
            SetPitch(rightForearm, elbowR);

            // --- Buste : contre-rotation douce, inclinaison en course, rebond de pas + respiration au repos
            if (torso)
            {
                float breath = Mathf.Sin(idleTime * 2.1f) * 0.008f * (1f - amount);
                float bob = Mathf.Abs(c) * 0.032f * amount * Mathf.Lerp(1f, 1.4f, sprintBlend);
                torso.localPosition = torsoBasePos + new Vector3(0f, breath + bob, 0f);

                float lean = (4f + 7f * sprintBlend) * amount;
                float twist = s * 5.5f * amount;
                float roll = c * 1.8f * amount;
                torso.localRotation = Quaternion.Euler(lean, twist, roll);
            }

            // --- Tête : suit discrètement l'inclinaison verticale du regard
            if (head)
            {
                float headPitch = 0f;
                if (cameraPivot)
                {
                    float p = cameraPivot.localEulerAngles.x;
                    if (p > 180f) p -= 360f;
                    headPitch = Mathf.Clamp(p * 0.45f, -24f, 22f);
                }
                float headYaw = -s * 3.5f * amount;
                head.localRotation = Quaternion.Euler(headPitch, headYaw, 0f);
            }
        }

        static void SetPitch(Transform t, float angle)
        {
            if (t) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
