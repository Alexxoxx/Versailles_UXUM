using UnityEngine;
using UnityEngine.InputSystem;

namespace VersaillesUXUM
{
    /// <summary>
    /// Caméra 1re / 3e personne du visiteur (bascule avec la touche V).
    ///
    /// - Le <see cref="SimpleFirstPersonController"/> continue de piloter le yaw (corps) et le pitch (cameraPivot).
    /// - Ce rig place la caméra (qui n'est PAS enfant du pivot) en LateUpdate :
    ///     1re personne : à la position du pivot (yeux) ;
    ///     3e personne  : derrière l'épaule, à <see cref="thirdPersonDistance"/> m, le long de l'axe de visée.
    /// - Transition lissée (SmoothStep) entre les deux modes.
    /// - Anti-traversée : SphereCast du pivot vers la position désirée ; la caméra s'arrête devant
    ///   les murs, haies et balustrades (les colliders du visiteur lui-même sont ignorés).
    /// - L'avatar (<see cref="VisitorAvatar"/>) est masqué en 1re personne (il garde son ombre portée).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerCameraRig : MonoBehaviour
    {
        public enum ViewMode { FirstPerson, ThirdPerson }

        [Header("Références")]
        [Tooltip("Pivot de visée (yeux) que le SimpleFirstPersonController fait tourner en pitch.")]
        public Transform cameraPivot;
        [Tooltip("Caméra pilotée par le rig (ne doit pas être enfant du pivot).")]
        public Camera viewCamera;
        public VisitorAvatar avatar;

        [Header("Mode")]
        public ViewMode startMode = ViewMode.FirstPerson;
        public Key toggleKey = Key.V;

        [Header("3e personne")]
        public float thirdPersonDistance = 3.6f;
        public float shoulderOffset = 0.45f;
        public float heightOffset = 0.25f;
        [Tooltip("Rayon de la sphère de collision caméra (m).")]
        public float collisionRadius = 0.25f;
        [Tooltip("Marge gardée entre la caméra et l'obstacle (m).")]
        public float collisionMargin = 0.12f;
        public LayerMask collisionMask = ~0;

        [Header("Transition")]
        [Tooltip("Durée de la bascule 1re <-> 3e personne (s).")]
        public float transitionTime = 0.35f;
        [Tooltip("Vitesse de retour de la caméra après une collision (m/s).")]
        public float recoverSpeed = 6f;

        public ViewMode Mode { get; private set; }
        /// <summary>0 = 1re personne, 1 = 3e personne (valeur lissée).</summary>
        public float Blend => blend;

        float blend, blendTarget, currentDistance;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            if (!viewCamera) viewCamera = Camera.main;
            if (!avatar) avatar = GetComponentInChildren<VisitorAvatar>(true);
            Mode = startMode;
            blend = blendTarget = Mode == ViewMode.ThirdPerson ? 1f : 0f;
            currentDistance = thirdPersonDistance;
            ApplyAvatarVisibility();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb[toggleKey].wasPressedThisFrame) Toggle();
        }

        public void Toggle() => SetMode(Mode == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson);

        public void SetMode(ViewMode mode)
        {
            Mode = mode;
            blendTarget = mode == ViewMode.ThirdPerson ? 1f : 0f;
            // En passant en 3e personne l'avatar doit être visible dès le début du recul.
            if (mode == ViewMode.ThirdPerson) ApplyAvatarVisibility(forceVisible: true);
        }

        void LateUpdate()
        {
            if (!cameraPivot || !viewCamera) return;

            float speed = transitionTime > 0.001f ? Time.deltaTime / transitionTime : 1f;
            blend = Mathf.MoveTowards(blend, blendTarget, speed);
            float t = Mathf.SmoothStep(0f, 1f, blend);

            Vector3 eye = cameraPivot.position;
            Quaternion look = cameraPivot.rotation;

            // Point d'ancrage au-dessus de l'épaule, puis recul le long de l'axe de visée.
            Vector3 shoulder = eye + look * new Vector3(shoulderOffset, heightOffset, 0f) * t;
            float wanted = thirdPersonDistance * t;
            float allowed = ClampDistance(eye, shoulder, -(look * Vector3.forward), wanted);

            // Rapprochement immédiat (collision), éloignement progressif (pas de "pop" brutal).
            currentDistance = allowed < currentDistance
                ? allowed
                : Mathf.MoveTowards(currentDistance, allowed, recoverSpeed * Time.deltaTime);

            Vector3 back = look * Vector3.back;
            viewCamera.transform.SetPositionAndRotation(shoulder + back * currentDistance, look);

            if (Mode == ViewMode.FirstPerson && blend <= 0.02f) ApplyAvatarVisibility();
        }

        /// <summary>
        /// Distance maximale possible entre l'épaule et la caméra sans traverser de collider.
        /// Vérifie aussi le segment œil -> épaule pour ne pas passer l'épaule à travers un mur proche.
        /// </summary>
        float ClampDistance(Vector3 eye, Vector3 shoulder, Vector3 dirBack, float wanted)
        {
            if (wanted <= 0.001f) return 0f;

            Vector3 toShoulder = shoulder - eye;
            if (toShoulder.sqrMagnitude > 0.0001f &&
                NearestHit(eye, toShoulder.normalized, toShoulder.magnitude, out _))
                return 0f;

            return NearestHit(shoulder, dirBack, wanted + collisionMargin, out float d)
                ? Mathf.Max(0f, d - collisionMargin)
                : wanted;
        }

        bool NearestHit(Vector3 origin, Vector3 dir, float maxDist, out float distance)
        {
            distance = maxDist;
            int n = Physics.SphereCastNonAlloc(origin, collisionRadius, dir, hits, maxDist, collisionMask, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var col = hits[i].collider;
                if (!col || col.transform.IsChildOf(transform)) continue; // ignore le visiteur lui-même
                if (hits[i].distance <= 0f) continue;                    // sphère déjà en contact au départ
                if (hits[i].distance < distance) { distance = hits[i].distance; found = true; }
            }
            return found;
        }

        void ApplyAvatarVisibility(bool forceVisible = false)
        {
            if (!avatar) return;
            avatar.SetFirstPersonHidden(!forceVisible && Mode == ViewMode.FirstPerson);
        }
    }
}
