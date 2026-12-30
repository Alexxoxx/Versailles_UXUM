using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM
{
    /// <summary>
    /// Caméra orthographique vue de dessus qui suit le visiteur et rend la minimap (RenderTexture du HUD).
    /// Orientation fixe : +Z (ouest, vers le Grand Canal) en haut ; la flèche du HUD tourne avec le visiteur.
    /// URP : le brouillard est coupé uniquement pendant le rendu de cette caméra (begin/endCameraRendering).
    /// S2 : les icônes MinimapIcon (état sec / actif des vannes) ne sont visibles que pendant ce rendu.
    /// S3 : les toits et plafonds (objets nommés « Toit… », convention de l'intérieur du Château) sont masqués pendant ce
    ///      rendu : la minimap montre la Galerie des Glaces et les salles quand le visiteur est dans le Château.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 120f;
        [Tooltip("Demi-hauteur visible de la carte (m).")]
        public float viewRadius = 45f;

        [Tooltip("Préfixe des objets masqués sur la minimap (toits, plafonds).")]
        public string hiddenPrefix = "Toit";

        Camera cam;
        bool savedFog;
        readonly List<Renderer> hidden = new List<Renderer>();
        float rescanTimer;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = viewRadius;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = height + 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.14f, 0.12f);
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
        }

        void LateUpdate()
        {
            rescanTimer -= Time.unscaledDeltaTime;
            if (rescanTimer <= 0f) { ScanHidden(); rescanTimer = 10f; }
            if (!target) return;
            cam.orthographicSize = viewRadius;
            transform.SetPositionAndRotation(
                new Vector3(target.position.x, target.position.y + height, target.position.z),
                Quaternion.Euler(90f, 0f, 0f));
        }

        void OnBegin(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            savedFog = RenderSettings.fog;
            RenderSettings.fog = false;
            MinimapIcon.SetVisible(true);
            foreach (var r in hidden) if (r) r.forceRenderingOff = true;
        }

        void OnEnd(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            RenderSettings.fog = savedFog;
            MinimapIcon.SetVisible(false);
            foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        }

        /// <summary>Recense les renderers « Toit… » (prefabs statiques : un balayage toutes les 10 s suffit).</summary>
        void ScanHidden()
        {
            hidden.Clear();
            if (string.IsNullOrEmpty(hiddenPrefix)) return;
            foreach (var r in FindObjectsByType<Renderer>())
                if (r.gameObject.name.StartsWith(hiddenPrefix, System.StringComparison.Ordinal)) hidden.Add(r);
        }
    }
}
