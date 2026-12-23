using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM
{
    /// <summary>
    /// Caméra orthographique vue de dessus qui suit le visiteur et rend la minimap (RenderTexture du HUD).
    /// Orientation fixe : +Z (ouest, vers le Grand Canal) en haut ; la flèche du HUD tourne avec le visiteur.
    /// URP : le brouillard est coupé uniquement pendant le rendu de cette caméra (begin/endCameraRendering).
    /// S2 : les icônes MinimapIcon (état sec / actif des vannes) ne sont visibles que pendant ce rendu.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 120f;
        [Tooltip("Demi-hauteur visible de la carte (m).")]
        public float viewRadius = 45f;

        Camera cam;
        bool savedFog;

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
        }

        void OnEnd(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            RenderSettings.fog = savedFog;
            MinimapIcon.SetVisible(false);
        }
    }
}
