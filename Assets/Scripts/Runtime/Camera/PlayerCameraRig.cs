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
        [Tooltip("Temps d'amortissement de la bascule 1re <-> 3e personne (s, plus grand = plus doux).")]
        public float transitionSmoothTime = 0.18f;
        [Tooltip("Distance minimale œil-caméra en dessous de laquelle l'avatar est masqué pour éviter de traverser la tête (m).")]
        public float avatarHideDistance = 0.65f;
        [Tooltip("Vitesse de retour de la caméra après une collision (m/s).")]
        public float recoverSpeed = 6f;

        public ViewMode Mode { get; private set; }
        /// <summary>0 = 1re personne, 1 = 3e personne (valeur lissée).</summary>
        public float Blend => blend;

        float blend, blendTarget, blendVelocity, collisionLimit;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            if (!viewCamera) viewCamera = Camera.main;
            if (!avatar) avatar = GetComponentInChildren<VisitorAvatar>(true);
            Mode = startMode;
            blend = blendTarget = Mode == ViewMode.ThirdPerson ? 1f : 0f;
            blendVelocity = 0f;
            collisionLimit = thirdPersonDistance + 2f;
            if (avatar) avatar.SetFirstPersonHidden(Mode == ViewMode.FirstPerson);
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
        }

        void LateUpdate()
        {
            if (!cameraPivot || !viewCamera) return;

            // Amortissement critique (SmoothDamp) : trajectoire directe vers l'arrière-droite,
            // accélération douce, atterrissage très fluide et inversion sans à-coup si on réappuie sur V.
            blend = transitionSmoothTime > 0.001f
                ? Mathf.SmoothDamp(blend, blendTarget, ref blendVelocity, transitionSmoothTime, Mathf.Infinity, Time.deltaTime)
                : blendTarget;
            if (Mathf.Abs(blend - blendTarget) < 0.0005f && Mathf.Abs(blendVelocity) < 0.001f)
            {
                blend = blendTarget;
                blendVelocity = 0f;
            }

            Vector3 eye = cameraPivot.position;
            Quaternion look = cameraPivot.rotation;
            Vector3 fullOffset = new Vector3(shoulderOffset, heightOffset, -thirdPersonDistance);
            Vector3 desiredPos = eye + look * (fullOffset * blend);

            // Anti-traversée le long du rayon direct œil -> position désirée
            Vector3 toDesired = desiredPos - eye;
            float desiredLen = toDesired.magnitude;
            float allowedLen = desiredLen > 0.001f
                ? ClampRay(eye, toDesired / desiredLen, desiredLen)
                : 0f;

            // La limite de collision se réduit immédiatement contre un mur et récupère en douceur sans brider la transition
            float maxFree = Mathf.Max(thirdPersonDistance + 2f, desiredLen);
            float targetLimit = allowedLen < desiredLen - 0.001f ? allowedLen : maxFree;
            collisionLimit = targetLimit < collisionLimit
                ? targetLimit
                : Mathf.MoveTowards(collisionLimit, targetLimit, recoverSpeed * Time.deltaTime);

            float finalLen = Mathf.Min(desiredLen, collisionLimit);
            Vector3 camPos = desiredLen > 0.001f ? eye + (toDesired / desiredLen) * finalLen : eye;
            viewCamera.transform.SetPositionAndRotation(camPos, look);

            // Masque l'avatar dès que la caméra entre dans la zone de sécurité autour de la tête
            // (évite de voir l'intérieur des yeux / du bouc en 3->1, en 1->3 ou collé contre un mur).
            if (avatar)
            {
                bool hideAvatar = finalLen < avatarHideDistance || (Mode == ViewMode.FirstPerson && blend <= 0.01f);
                avatar.SetFirstPersonHidden(hideAvatar);
            }
        }

        /// <summary>Distance maximale libre entre l'œil et la caméra sans traverser d'obstacle.</summary>
        float ClampRay(Vector3 origin, Vector3 dir, float wanted)
        {
            if (wanted <= 0.001f) return 0f;
            return NearestHit(origin, dir, wanted + collisionMargin, out float d)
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
    }
}
