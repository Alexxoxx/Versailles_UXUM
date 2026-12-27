using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VersaillesUXUM
{
    /// <summary>
    /// S2 — Alex : ambiance « fin de matinée à Versailles » appliquée au chargement de la scène.
    /// Posé sur le prefab Assets/Prefabs/Rendu/Ambiance_Versailles.prefab (soleil + Volume global + ReflectionProbe).
    ///   - lumière ambiante en dégradé ciel / horizon / sol, soleil principal (RenderSettings.sun) ;
    ///   - brouillard atmosphérique exponentiel léger (profondeur des perspectives de Le Nôtre) ;
    ///   - active le post-traitement URP (ACES, Bloom, Vignette du Volume) sur les caméras de jeu,
    ///     y compris celles créées après coup (caméra du visiteur, survol final).
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbianceVersailles : MonoBehaviour
    {
        public Light sun;

        [Header("Lumière ambiante")]
        public Color skyColor = new Color(0.62f, 0.72f, 0.86f);
        public Color equatorColor = new Color(0.66f, 0.62f, 0.54f);
        public Color groundColor = new Color(0.30f, 0.27f, 0.22f);

        [Header("Brouillard")]
        public bool fog = true;
        public Color fogColor = new Color(0.78f, 0.83f, 0.88f);
        [Range(0f, 0.02f)] public float fogDensity = 0.0032f;

        [Header("Post-traitement")]
        public bool enablePostProcessing = true;

        void OnEnable()
        {
            Apply();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        [ContextMenu("Appliquer maintenant")]
        public void Apply()
        {
            if (sun) RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyColor;
            RenderSettings.ambientEquatorColor = equatorColor;
            RenderSettings.ambientGroundColor = groundColor;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }

        void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (!enablePostProcessing || cam.cameraType != CameraType.Game || cam.targetTexture != null) return; // pas la minimap
            var data = cam.GetUniversalAdditionalCameraData();
            if (data && !data.renderPostProcessing)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }
    }
}
