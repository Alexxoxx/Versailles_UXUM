using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S2 — Alex : rendu URP du domaine.
    /// Menu : Versailles UXUM/S2 Rendu/1. Construire matériaux PBR, volume et ambiance
    ///
    /// 1. Améliore EN PLACE les matériaux communs v0.1 (Assets/Materials/M_*.mat) : tous les kits les référencent déjà,
    ///    donc l'eau Fresnel et l'or PBR apparaissent partout sans toucher aux prefabs des autres membres.
    ///      M_Water -> shader VersaillesUXUM/EauFresnel · M_Gold -> or métallique · M_Stone / M_Gravel / M_Foliage -> PBR
    /// 2. Crée la bibliothèque PBR Assets/Materials/Rendu (bronze, fer forgé, marbres, plomb) : les générateurs des
    ///    autres membres l'utilisent si elle existe (chargement par chemin, sans dépendance de compilation).
    /// 3. Crée le profil de Volume Assets/Settings/Rendu/VP_Versailles.asset (ACES, Bloom léger, Vignette, couleurs).
    /// 4. Crée le prefab Assets/Prefabs/Rendu/Ambiance_Versailles.prefab (soleil, Volume global, ReflectionProbe,
    ///    AmbianceVersailles : brouillard + lumière ambiante + post-traitement des caméras).
    /// </summary>
    public static class RenduBuilder
    {
        public const string LibDir = "Assets/Materials/Rendu";
        public const string ProfileDir = "Assets/Settings/Rendu";
        public const string ProfilePath = ProfileDir + "/VP_Versailles.asset";
        public const string PrefabDir = "Assets/Prefabs/Rendu";
        public const string PrefabPath = PrefabDir + "/Ambiance_Versailles.prefab";
        public const string WaterShader = "VersaillesUXUM/EauFresnel";

        [MenuItem("Versailles UXUM/S2 Rendu/1. Construire matériaux PBR, volume et ambiance")]
        public static void BuildAll()
        {
            UpgradeSharedMaterials();
            BuildLibrary();
            var profile = BuildVolumeProfile();
            BuildAmbiancePrefab(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S2 Rendu] Matériaux PBR, eau Fresnel, Volume et prefab d'ambiance construits.");
        }

        // ------------------------------------------------------------------ 1. matériaux communs v0.1

        static void UpgradeSharedMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var water = Shader.Find(WaterShader);

            var mWater = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Water.mat");
            if (mWater && water)
            {
                mWater.shader = water;
                mWater.SetColor("_ShallowColor", new Color(0.30f, 0.56f, 0.62f));
                mWater.SetColor("_DeepColor", new Color(0.08f, 0.20f, 0.27f));
                EditorUtility.SetDirty(mWater);
            }
            Tune("Assets/Materials/M_Gold.mat", lit, new Color(0.94f, 0.76f, 0.30f), metallic: 1.0f, smoothness: 0.80f);
            Tune("Assets/Materials/M_Stone.mat", lit, new Color(0.86f, 0.82f, 0.74f), metallic: 0f, smoothness: 0.28f);
            Tune("Assets/Materials/M_Gravel.mat", lit, new Color(0.78f, 0.71f, 0.56f), metallic: 0f, smoothness: 0.08f);
            Tune("Assets/Materials/M_Foliage.mat", lit, new Color(0.20f, 0.40f, 0.20f), metallic: 0f, smoothness: 0.12f);
        }

        static void Tune(string path, Shader shader, Color color, float metallic, float smoothness)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) return;
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ 2. bibliothèque PBR

        static void BuildLibrary()
        {
            EnsureFolder(LibDir);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Make("M_Bronze", lit, new Color(0.40f, 0.33f, 0.22f), 0.95f, 0.55f);       // bronze patiné des statues
            Make("M_Bronze_Dore", lit, new Color(0.86f, 0.66f, 0.30f), 1.00f, 0.72f);  // bronze doré (Latone, Apollon)
            Make("M_Fer_Forge", lit, new Color(0.11f, 0.12f, 0.13f), 0.85f, 0.42f);    // grilles, vannes
            Make("M_Marbre_Blanc", lit, new Color(0.93f, 0.91f, 0.88f), 0f, 0.78f);
            Make("M_Marbre_Rouge", lit, new Color(0.55f, 0.24f, 0.22f), 0f, 0.80f);    // marbre de Rance (Galerie)
            Make("M_Marbre_Vert", lit, new Color(0.22f, 0.34f, 0.28f), 0f, 0.80f);     // marbre de Campan
            Make("M_Plomb", lit, new Color(0.38f, 0.42f, 0.47f), 0.70f, 0.45f);        // toitures, sculptures en plomb
        }

        static void Make(string name, Shader shader, Color color, float metallic, float smoothness)
        {
            string path = $"{LibDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ 3. Volume global

        static VolumeProfile BuildVolumeProfile()
        {
            EnsureFolder(ProfileDir);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile)
            {
                // Reconstruction propre : on retire les anciens composants (sous-assets) avant de les recréer.
                foreach (var c in profile.components.ToArray()) Object.DestroyImmediate(c, true);
                profile.components.Clear();
            }
            else
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.8f));

            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            var color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.25f);
            color.contrast.Override(8f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        // ------------------------------------------------------------------ 4. prefab d'ambiance

        static void BuildAmbiancePrefab(VolumeProfile profile)
        {
            EnsureFolder(PrefabDir);
            var root = new GameObject("Ambiance_Versailles");

            var sunGo = new GameObject("Soleil");
            sunGo.transform.SetParent(root.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(38f, 205f, 0f); // fin de matinée, la façade Ouest reçoit la lumière rasante
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            var volGo = new GameObject("Volume_Global");
            volGo.transform.SetParent(root.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;

            var probeGo = new GameObject("ReflectionProbe_Jardins");
            probeGo.transform.SetParent(root.transform, false);
            probeGo.transform.localPosition = new Vector3(0f, 6f, 120f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(500f, 80f, 700f);
            probe.resolution = 128;
            probe.boxProjection = false;
            probe.importance = 0;

            var amb = root.AddComponent<AmbianceVersailles>();
            amb.sun = sun;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
