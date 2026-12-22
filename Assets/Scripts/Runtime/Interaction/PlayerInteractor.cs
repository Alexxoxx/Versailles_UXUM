using UnityEngine;
using UnityEngine.InputSystem;

namespace VersaillesUXUM
{
    /// <summary>
    /// Sélection et activation (verbe ACTIVATE) : rayon depuis le centre de la caméra (réticule), objet visé à moins de
    /// <see cref="reach"/> m du visiteur, touche E ou clic gauche pendant que la souris est capturée.
    /// Fonctionne en 1re comme en 3e personne (les colliders du visiteur sont ignorés).
    /// Créé automatiquement au chargement de la scène s'il n'existe pas (aucune modification du prefab du visiteur).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }

        public Transform player;
        public float reach = 3.6f;
        public float maxRayDistance = 30f;
        public LayerMask mask = ~(1 << 2);

        /// <summary>Interactable actuellement visé (null sinon) — lu par le HUD.</summary>
        public Interactable Current { get; private set; }
        /// <summary>Faux tant que la souris n'est pas capturée (écran de pause / premier clic).</summary>
        public bool InputActive { get; private set; }

        readonly RaycastHit[] hits = new RaycastHit[24];
        bool lockedLastFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Ensure();
            Ensure();
        }

        static void Ensure()
        {
            if (FindAnyObjectByType<PlayerInteractor>()) return;
            if (!FindAnyObjectByType<CharacterController>()) return;
            new GameObject("PlayerInteractor").AddComponent<PlayerInteractor>();
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (!player)
            {
                var cc = FindAnyObjectByType<CharacterController>();
                if (cc) player = cc.transform;
            }
            var cam = Camera.main;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            InputActive = locked && lockedLastFrame; // le clic qui capture la souris n'active rien
            lockedLastFrame = locked;

            Interactable found = cam && player ? Pick(cam) : null;
            if (found != Current)
            {
                if (Current) Current.SetHighlighted(false);
                Current = found;
                if (Current) Current.SetHighlighted(true);
            }

            if (!Current || !InputActive || !Current.CanInteract) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool pressed = (kb != null && kb.eKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (pressed) Current.Interact();
        }

        Interactable Pick(Camera cam)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int n = Physics.RaycastNonAlloc(ray, hits, maxRayDistance, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit? nearest = null;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(player)) continue;
                if (hits[i].distance < best) { best = hits[i].distance; nearest = hits[i]; }
            }
            if (nearest == null) return null;
            var hit = nearest.Value;
            Vector3 eye = player.position + Vector3.up * 1.6f;
            if (Vector3.Distance(eye, hit.point) > reach) return null;
            return hit.collider.GetComponentInParent<Interactable>();
        }
    }
}
