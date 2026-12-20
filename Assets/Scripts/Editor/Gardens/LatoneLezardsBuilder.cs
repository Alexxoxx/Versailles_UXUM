using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S2 — Arthur : Parterre de Latone, Bassin de Latone (fontaine 3) et Bassins des Lézards (fontaines 4–5).
    ///
    /// Menus :
    ///   Versailles UXUM/S2 Jardins/1. Construire les fontaines réutilisables (Latone, Lézard)
    ///   Versailles UXUM/S2 Jardins/2. Construire le prefab Latone + Lézards
    ///   Versailles UXUM/S2 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)
    ///
    /// Prefabs réutilisables (Assets/Prefabs/Fontaines) : Fontaine_Latone, Fontaine_Lezard — chacun avec un FountainSlot,
    /// des jets verticaux + en arc et un enfant "ValveAnchor" (vanne posée par l'intégration, S2 Enzo).
    ///
    /// Plan (m) — niveau de Latone y = −6, x −50 … 50 :
    ///   z 110 … 230  Parterre de Latone ; Bassin de Latone centré (0, 138) ; Lézards en (±30, 197)
    ///   z 230        balustrade de fin de niveau, ouverture |x| &lt; 6 pour l'escalier vers l'Allée Royale (S3 Enzo)
    /// </summary>
    public static class LatoneLezardsBuilder
    {
        public const string FountainDir = "Assets/Prefabs/Fontaines";
        public const string ZoneDir = "Assets/Prefabs/Latone";
        public const string LatonePath = FountainDir + "/Fontaine_Latone.prefab";
        public const string LezardPath = FountainDir + "/Fontaine_Lezard.prefab";
        public const string ZonePath = ZoneDir + "/Latone_Lezards.prefab";

        public const float Level = -6f;
        public const float StartZ = 110f, EndZ = 230f, HalfWidth = 50f, StairGapHalf = 6f;
        public static readonly Vector3 LatoneCenter = new Vector3(0f, Level, 138f);
        public static readonly Vector3 LezardNord = new Vector3(30f, Level, 197f);
        public static readonly Vector3 LezardSud = new Vector3(-30f, Level, 197f);

        [MenuItem("Versailles UXUM/S2 Jardins/1. Construire les fontaines réutilisables (Latone, Lézard)")]
        public static void BuildFountainPrefabs()
        {
            if (!GardenKitBuilder.Load("Stair_Flight_2m")) GardenKitBuilder.BuildKit();
            GardenKitBuilder.BuildMaterials();
            GardenKitBuilder.EnsureFolder(FountainDir);
            Save(BuildLatone(), LatonePath);
            Save(BuildLezard(), LezardPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S2 Jardins] Fontaines réutilisables construites dans " + FountainDir);
        }

        [MenuItem("Versailles UXUM/S2 Jardins/2. Construire le prefab Latone + Lézards")]
        public static void BuildAll()
        {
            BuildFountainPrefabs();
            // La Terrasse (S1) est régénérée pour y ajouter les ancres de vannes des fontaines 1-2.
            TerrasseParterreEauBuilder.BuildZonePrefab();
            GardenKitBuilder.EnsureFolder(ZoneDir);

            var root = new GameObject("Latone_Lezards");
            var ground = Group("Sols", root.transform);
            var edges = Group("Balustrades", root.transform);
            var plants = Group("Ifs & vases", root.transform);
            var fountains = Group("Fontaines", root.transform);

            BuildFloors(ground);
            BuildEdges(edges, plants);
            PlaceFountain(LatonePath, fountains, LatoneCenter, 3, "Bassin de Latone");
            PlaceFountain(LezardPath, fountains, LezardNord, 4, "Bassin des Lézards Nord");
            PlaceFountain(LezardPath, fountains, LezardSud, 5, "Bassin des Lézards Sud");

            PrefabUtility.SaveAsPrefabAsset(root, ZonePath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S2 Jardins] Prefab de zone créé : " + ZonePath);
        }

        [MenuItem("Versailles UXUM/S2 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)")]
        public static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(ZonePath)) BuildAll();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.54f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);
            foreach (var p in new[] { TerrasseParterreEauBuilder.PrefabPath, ZonePath })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (prefab) PrefabUtility.InstantiatePrefab(prefab);
            }
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, Level + 0.1f, 115f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f;
            var ctrl = player.AddComponent<SimpleFirstPersonController>();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            camGo.AddComponent<Camera>().fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            ctrl.cameraPivot = camGo.transform;
            Debug.Log("[Versailles_UXUM][S2 Jardins] Bac à sable prêt : Play, puis clic droit sur un FountainSlot › Basculer (test).");
        }

        // ------------------------------------------------------------------ Bassin de Latone (fontaine 3)

        static GameObject BuildLatone()
        {
            var root = new GameObject("Fontaine_Latone");
            var t = root.transform;
            var stone = GardenKitBuilder.MatStone;
            var marble = FountainFactory.RenduOr("M_Marbre_Blanc", GardenKitBuilder.MatStoneDark);
            var gilt = FountainFactory.RenduOr("M_Bronze_Dore", GardenKitBuilder.MatGold);

            FountainFactory.Basin(t, "Bassin", Vector3.zero, 30f, 24f);

            // Pyramide de 4 gradins de marbre au centre du bassin.
            float[] diam = { 15f, 11f, 7.5f, 4.5f };
            float[] top = { 1.0f, 1.9f, 2.8f, 3.6f };
            for (int i = 0; i < diam.Length; i++)
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Gradin_" + i, root, new Vector3(0, top[i] * 0.5f, 0),
                                      new Vector3(diam[i], top[i] * 0.5f, diam[i]), i % 2 == 0 ? marble : stone, false);

            FountainFactory.Statue(t, "Latone_et_ses_enfants", new Vector3(0, top[3], 0), 3.2f, gilt, marble);

            // Grenouilles crachant vers le sommet, gradin par gradin, + une couronne sur la margelle.
            var target = new Vector3(0, top[3] + 0.4f, 0);
            Ring(t, 10, diam[0] * 0.5f - 0.5f, top[0], target, gilt, 1.2f, 0.9f);
            Ring(t, 8, diam[1] * 0.5f - 0.45f, top[1], target, gilt, 1.0f, 0.8f);
            Ring(t, 6, diam[2] * 0.5f - 0.4f, top[2], target, gilt, 0.8f, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 14.2f, 0.62f, Mathf.Sin(a) * 11.2f);
                var aim = new Vector3(Mathf.Cos(a) * 7.8f, top[0], Mathf.Sin(a) * 7.8f);
                FountainFactory.Creature(t, "Grenouille_Margelle_" + i, p, aim, gilt, 1.3f);
                FountainFactory.ArcJet(t, p + new Vector3(0, 0.45f, 0), aim, 2.2f);
            }
            FountainFactory.VerticalJet(t, new Vector3(0, top[3] + 3.3f, 0), 9f, 0.18f, 80f);

            var slot = root.AddComponent<FountainSlot>();
            slot.index = 3;
            slot.displayName = "Bassin de Latone";
            slot.jets = root.GetComponentsInChildren<ParticleSystem>(true);
            FountainFactory.ValveAnchor(t, new Vector3(0, 0, -14.5f), Vector3.zero);
            return root;
        }

        static void Ring(Transform t, int count, float radius, float y, Vector3 target, Material mat, float apex, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + 0.5f) / count * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                FountainFactory.Creature(t, $"Grenouille_r{radius:0}_{i}", p, Vector3.zero, mat, scale);
                FountainFactory.ArcJet(t, p + new Vector3(0, 0.35f * scale, 0), target, apex + (target.y - y), 25f);
            }
        }

        // ------------------------------------------------------------------ Bassin des Lézards (fontaines 4–5)

        static GameObject BuildLezard()
        {
            var root = new GameObject("Fontaine_Lezard");
            var t = root.transform;
            var gilt = FountainFactory.RenduOr("M_Bronze_Dore", GardenKitBuilder.MatGold);
            var bronze = FountainFactory.RenduOr("M_Bronze", GardenKitBuilder.MatStoneDark);

            FountainFactory.Basin(t, "Bassin", Vector3.zero, 14f, 14f);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Rocher", root, new Vector3(0, 0.7f, 0), new Vector3(3.2f, 1.6f, 3.2f), GardenKitBuilder.MatStoneDark, false);
            FountainFactory.Statue(t, "Paysan_metamorphose", new Vector3(0, 1.2f, 0), 1.8f, gilt, bronze);

            var target = new Vector3(0, 1.6f, 0);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 6.3f, 0.62f, Mathf.Sin(a) * 6.3f);
                FountainFactory.Creature(t, "Lezard_" + i, p, Vector3.zero, gilt, 1.1f);
                FountainFactory.ArcJet(t, p + new Vector3(0, 0.4f, 0), target, 2.4f);
            }
            FountainFactory.VerticalJet(t, new Vector3(0, 3.1f, 0), 6f, 0.15f, 70f);

            var slot = root.AddComponent<FountainSlot>();
            slot.index = 4;
            slot.displayName = "Bassin des Lézards";
            slot.jets = root.GetComponentsInChildren<ParticleSystem>(true);
            FountainFactory.ValveAnchor(t, new Vector3(0, 0, -8.6f), Vector3.zero);
            return root;
        }

        // ------------------------------------------------------------------ parterre

        static void BuildFloors(Transform parent)
        {
            var gravel = GardenKitBuilder.Load("Floor_Gravel_10x10");
            var lawn = GardenKitBuilder.Load("Floor_Lawn_10x10");
            for (float x = -HalfWidth + 5f; x < HalfWidth; x += 10f)
                for (float z = StartZ + 5f; z < EndZ; z += 10f)
                {
                    // Gazon en quatre grands panneaux autour des Lézards, allée centrale et contre-allées en gravier.
                    bool lawnPanel = Mathf.Abs(x) > 10f && Mathf.Abs(x) < 40f && z > 165f;
                    Place(lawnPanel ? lawn : gravel, new Vector3(x, Level, z), 0, parent);
                }
        }

        static void BuildEdges(Transform parent, Transform plants)
        {
            var bal = GardenKitBuilder.Load("Balustrade_2m");
            var post = GardenKitBuilder.Load("Balustrade_Post");
            var vase = GardenKitBuilder.Load("Vase_Urn");

            // Fin du niveau de Latone : ouverture centrale pour l'escalier de l'Allée Royale (S3).
            for (float x = -HalfWidth + 1f; x < HalfWidth; x += GardenKitBuilder.Grid)
                if (Mathf.Abs(x) > StairGapHalf) Place(bal, new Vector3(x, Level, EndZ - 0.3f), 0, parent);
            foreach (float x in new[] { -HalfWidth, -StairGapHalf - 0.25f, StairGapHalf + 0.25f, HalfWidth })
                Place(post, new Vector3(x, Level, EndZ - 0.3f), 0, parent);

            foreach (float s in new[] { -1f, 1f })
            {
                for (float z = StartZ + 1f; z < EndZ; z += GardenKitBuilder.Grid)
                    Place(bal, new Vector3(s * HalfWidth, Level, z), 90, parent);
                for (float z = 170f; z <= 220f; z += 25f)
                    Place(vase, new Vector3(s * 11f, Level, z), 0, plants);
                for (float z = StartZ + 10f; z < EndZ; z += 10f)
                    Yew(plants, new Vector3(s * 44f, Level, z));
            }
            foreach (float x in new[] { -StairGapHalf - 2f, StairGapHalf + 2f })
                Place(vase, new Vector3(x, Level, EndZ - 2f), 0, plants);
        }

        static void Yew(Transform parent, Vector3 pos)
        {
            var t = new GameObject("If_taille").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Tronc", t.gameObject, new Vector3(0, 0.4f, 0), new Vector3(0.35f, 0.4f, 0.35f), GardenKitBuilder.MatStoneDark);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Cone_bas", t.gameObject, new Vector3(0, 1.6f, 0), new Vector3(2.0f, 2.0f, 2.0f), GardenKitBuilder.MatFoliage, false);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Cone_haut", t.gameObject, new Vector3(0, 2.9f, 0), new Vector3(1.2f, 1.6f, 1.2f), GardenKitBuilder.MatFoliage, false);
        }

        // ------------------------------------------------------------------ helpers

        static void PlaceFountain(string path, Transform parent, Vector3 pos, int index, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Fontaine {index:00} - {name}";
            go.transform.localPosition = pos;
            var slot = go.GetComponent<FountainSlot>();
            slot.index = index;
            slot.displayName = name;
        }

        static void Save(GameObject root, string path)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (!tr.GetComponent<ParticleSystem>())
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Place(GameObject prefab, Vector3 pos, float yaw, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }
    }
}
