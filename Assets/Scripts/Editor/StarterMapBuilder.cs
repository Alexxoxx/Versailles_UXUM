using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// Generates the minimal v0.1 starter scene (40 x 40 m terrace, 1 basic central fountain,
    /// corner topiary trees, benches, sunlight and FPS player) using URP Lit materials.
    /// Menu: Versailles UXUM > Build Starter Map (v0.1)
    /// </summary>
    public static class StarterMapBuilder
    {
        public const string ScenePath = "Assets/Scenes/StarterGarden.unity";
        const string MatDir = "Assets/Materials";

        [MenuItem("Versailles UXUM/Build Starter Map (v0.1)")]
        public static void BuildStarterMap()
        {
            if (!AssetDatabase.IsValidFolder(MatDir))
                AssetDatabase.CreateFolder("Assets", "Materials");

            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var matGravel = MakeMat("M_Gravel", urpLit, new Color(0.76f, 0.70f, 0.56f), 0.12f);
            var matStone = MakeMat("M_Stone", urpLit, new Color(0.86f, 0.82f, 0.74f), 0.18f);
            var matWater = MakeMat("M_Water", urpLit, new Color(0.24f, 0.56f, 0.70f), 0.92f);
            var matFoliage = MakeMat("M_Foliage", urpLit, new Color(0.22f, 0.44f, 0.22f), 0.10f);
            var matGold = MakeMat("M_Gold", urpLit, new Color(0.90f, 0.74f, 0.28f), 0.78f, 0.72f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm directional sunlight
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(45f, 50f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.54f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);

            var env = new GameObject("Environment").transform;

            // 40 x 40 m starter terrace esplanade
            var ground = Prim(PrimitiveType.Cube, "Terrace_Ground", new Vector3(0, -0.25f, 0), new Vector3(40, 0.5f, 40), matGravel, env);
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic);

            // Low perimeter stone curbs
            Prim(PrimitiveType.Cube, "Curb_North", new Vector3(0, 0.35f, 20), new Vector3(40.8f, 0.7f, 0.8f), matStone, env);
            Prim(PrimitiveType.Cube, "Curb_South", new Vector3(0, 0.35f, -20), new Vector3(40.8f, 0.7f, 0.8f), matStone, env);
            Prim(PrimitiveType.Cube, "Curb_East", new Vector3(20, 0.35f, 0), new Vector3(0.8f, 0.7f, 40.8f), matStone, env);
            Prim(PrimitiveType.Cube, "Curb_West", new Vector3(-20, 0.35f, 0), new Vector3(0.8f, 0.7f, 40.8f), matStone, env);

            // Starter central fountain (basin rim + water + gilded centerpiece + simple jet particles)
            var fountain = new GameObject("Starter_Fountain").transform;
            fountain.SetParent(env, false);
            Prim(PrimitiveType.Cylinder, "Basin_Rim", new Vector3(0, 0.30f, 0), new Vector3(8.4f, 0.30f, 8.4f), matStone, fountain);
            var water = Prim(PrimitiveType.Cylinder, "Basin_Water", new Vector3(0, 0.48f, 0), new Vector3(7.4f, 0.14f, 7.4f), matWater, fountain);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            Prim(PrimitiveType.Cylinder, "Pedestal", new Vector3(0, 0.90f, 0), new Vector3(1.6f, 0.70f, 1.6f), matStone, fountain);
            Prim(PrimitiveType.Sphere, "Finial_Gold", new Vector3(0, 1.85f, 0), new Vector3(0.85f, 0.85f, 0.85f), matGold, fountain);

            var jetGo = new GameObject("WaterJet");
            jetGo.transform.SetParent(fountain, false);
            jetGo.transform.localPosition = new Vector3(0, 2.25f, 0);
            jetGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = jetGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startSpeed = 6.2f;
            main.startLifetime = 1.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startColor = new Color(0.86f, 0.95f, 1f, 0.9f);
            main.gravityModifier = 1.0f;
            var em = ps.emission;
            em.rateOverTime = 45f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 7f;
            sh.radius = 0.12f;

            // Four corner topiary trees + two stone benches
            foreach (float sx in new[] { -14f, 14f })
                foreach (float sz in new[] { -14f, 14f })
                {
                    var tree = new GameObject("Topiary_Tree").transform;
                    tree.SetParent(env, false);
                    tree.position = new Vector3(sx, 0, sz);
                    Prim(PrimitiveType.Cylinder, "Trunk", new Vector3(0, 0.6f, 0), new Vector3(0.4f, 0.6f, 0.4f), matStone, tree);
                    Prim(PrimitiveType.Sphere, "Crown", new Vector3(0, 2.2f, 0), new Vector3(2.2f, 2.8f, 2.2f), matFoliage, tree);
                }

            foreach (float sx in new[] { -8f, 8f })
                Prim(PrimitiveType.Cube, "Bench_Stone", new Vector3(sx, 0.28f, -10f), new Vector3(2.2f, 0.56f, 0.65f), matStone, env);

            // First-person player facing the central fountain
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0.1f, -14f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            var ctrl = player.AddComponent<SimpleFirstPersonController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            ctrl.cameraPivot = camGo.transform;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM] Starter map v0.1 built: " + ScenePath);
        }

        static Material MakeMat(string name, Shader shader, Color color, float smoothness, float metallic = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat; // S2 : ne pas écraser les matériaux améliorés par le rendu (eau Fresnel, or PBR)
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject Prim(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
