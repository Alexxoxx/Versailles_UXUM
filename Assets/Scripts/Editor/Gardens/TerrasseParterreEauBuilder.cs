using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Arthur : assemble la Terrasse du Château, les 2 bassins du Parterre d'Eau (fontaines 1–2)
    /// et les Degrés de Latone à partir du kit modulaire, dans un prefab de zone (pas de scène partagée).
    ///
    /// Menus :
    ///   Versailles UXUM/S1 Jardins/2. Construire le prefab Terrasse + Parterre d'Eau + Degrés de Latone
    ///   Versailles UXUM/S1 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)
    ///
    /// Plan (m) — façade du Château à z = 0, axe Est -> Ouest = +Z :
    ///   z   0 .. 10  Terrasse dallée (y = 0), x -50 .. 50
    ///   z  10 .. 80  Parterre d'Eau (gravier), bassins Nord x [8, 40] et Sud x [-40, -8], z [22, 62]
    ///   z  80        Balustrade + mur de soutènement de 6 m ; Degrés de Latone au centre (|x| < 8)
    ///   z  80 .. 110 Palier bas de Latone (y = -6) — le Bassin de Latone (S2) commence à z = 110
    /// </summary>
    public static class TerrasseParterreEauBuilder
    {
        public const string ZoneDir = "Assets/Prefabs/Terrasse";
        public const string PrefabPath = ZoneDir + "/Terrasse_ParterreEau_Latone.prefab";

        const float HalfWidth = 50f;
        public const float SideOpeningZ = 45f, SideOpeningHalf = 5f; // S3 : accès au Nord et au Midi
        const float EdgeZ = 80f;     // bord de la terrasse haute
        const float Lower = -6f;     // niveau de Latone
        const float LowerEndZ = 110f;
        const float StairHalf = 8f;  // Degrés de Latone : 8 volées de 2 m

        [MenuItem("Versailles UXUM/S1 Jardins/2. Construire le prefab Terrasse + Parterre d'Eau + Degrés de Latone")]
        public static GameObject BuildZonePrefab()
        {
            if (!GardenKitBuilder.Load("Stair_Flight_2m")) GardenKitBuilder.BuildKit();
            GardenKitBuilder.BuildMaterials();
            GardenKitBuilder.EnsureFolder(ZoneDir);

            var root = new GameObject("Terrasse_ParterreEau_Latone");
            var ground = Group("Sols", root.transform);
            var edges = Group("Balustrades & murs", root.transform);
            var pools = Group("Bassins", root.transform);
            var fountains = Group("Fontaines", root.transform);
            var props = Group("Ornements", root.transform);

            BuildFloors(ground);
            BuildEdges(edges, props);
            BuildPool(pools, 8f, 40f, 22f, 62f);
            BuildPool(pools, -40f, -8f, 22f, 62f);
            MakeBasinFountain(fountains, 1, "Bassin Nord du Parterre d'Eau", new Vector3(24f, 0f, 42f));
            MakeBasinFountain(fountains, 2, "Bassin Sud du Parterre d'Eau", new Vector3(-24f, 0f, 42f));

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S1 Jardins] Prefab de zone créé : " + PrefabPath);
            return prefab;
        }

        [MenuItem("Versailles UXUM/S1 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)")]
        public static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab = BuildZonePrefab();

            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun) { sun.color = new Color(1f, 0.95f, 0.86f); sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f); }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.54f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);

            PrefabUtility.InstantiatePrefab(prefab);

            // Visiteur minimal (même contrôleur que la v0.1) posé sur la terrasse, regard vers l'ouest.
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0.1f, 4f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f;
            var ctrl = player.AddComponent<SimpleFirstPersonController>();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            camGo.AddComponent<Camera>().fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            ctrl.cameraPivot = camGo.transform;
            Debug.Log("[Versailles_UXUM][S1 Jardins] Bac à sable prêt : Play pour visiter (scène non sauvegardée, ne pas committer).");
        }

        // ------------------------------------------------------------------ sols

        static void BuildFloors(Transform parent)
        {
            var paving = GardenKitBuilder.Load("Floor_Paving_10x10");
            var gravel = GardenKitBuilder.Load("Floor_Gravel_10x10");
            var lawn = GardenKitBuilder.Load("Floor_Lawn_10x10");

            for (float x = -HalfWidth + 5f; x < HalfWidth; x += 10f)
            {
                Place(paving, new Vector3(x, 0, 5f), 0, parent);                       // terrasse dallée
                for (float z = 15f; z < EdgeZ; z += 10f)
                    Place(Mathf.Abs(x) > 42f ? lawn : gravel, new Vector3(x, 0, z), 0, parent); // allées + bandes de gazon
                for (float z = EdgeZ + 5f; z < LowerEndZ; z += 10f)
                    Place(gravel, new Vector3(x, Lower, z), 0, parent);                 // palier de Latone
            }
        }

        // ------------------------------------------------------------------ balustrades, mur, Degrés de Latone

        static void BuildEdges(Transform parent, Transform props)
        {
            var wall = GardenKitBuilder.Load("Wall_Retaining_2m");
            var bal = GardenKitBuilder.Load("Balustrade_2m");
            var post = GardenKitBuilder.Load("Balustrade_Post");
            var flight = GardenKitBuilder.Load("Stair_Flight_2m");
            var vase = GardenKitBuilder.Load("Vase_Urn");

            // Bord ouest de la terrasse (z = 80) : volées d'escalier au centre, mur + balustrade ailleurs.
            for (float x = -HalfWidth + 1f; x < HalfWidth; x += GardenKitBuilder.Grid)
            {
                if (Mathf.Abs(x) < StairHalf) Place(flight, new Vector3(x, 0, EdgeZ), 0, parent);
                else
                {
                    Place(wall, new Vector3(x, Lower, EdgeZ + 0.5f), 0, parent);
                    Place(bal, new Vector3(x, 0, EdgeZ - 0.3f), 0, parent);
                }
            }
            foreach (float x in new[] { -HalfWidth, -StairHalf - 0.25f, StairHalf + 0.25f, HalfWidth })
                Place(post, new Vector3(x, 0, EdgeZ - 0.3f), 0, parent);

            // Garde-corps latéraux de la terrasse haute (x = ±50) et murets du palier bas.
            // S3 : ouverture z 40 .. 50 vers le Parterre du Nord (+x) et le Parterre du Midi (-x).
            foreach (float s in new[] { -1f, 1f })
            {
                for (float z = 1f; z < EdgeZ; z += GardenKitBuilder.Grid)
                    if (Mathf.Abs(z - SideOpeningZ) > SideOpeningHalf)
                        Place(bal, new Vector3(s * HalfWidth, 0, z), 90, parent);
                for (float z = EdgeZ + 1f; z < LowerEndZ; z += GardenKitBuilder.Grid)
                    Place(bal, new Vector3(s * HalfWidth, Lower, z), 90, parent);
                for (float z = 0f; z <= EdgeZ; z += 10f)
                    Place(post, new Vector3(s * HalfWidth, 0, z), 0, parent);
            }

            // Vases Médicis en tête et en pied des Degrés de Latone.
            foreach (float x in new[] { -StairHalf - 2f, StairHalf + 2f })
            {
                Place(vase, new Vector3(x, 0, EdgeZ - 2f), 0, props);
                Place(vase, new Vector3(x, Lower, EdgeZ + 20f), 0, props);
            }
        }

        // ------------------------------------------------------------------ Parterre d'Eau

        static void BuildPool(Transform parent, float x0, float x1, float z0, float z1)
        {
            var rim = GardenKitBuilder.Load("PoolRim_2m");
            var corner = GardenKitBuilder.Load("PoolRim_Corner");
            var water = GardenKitBuilder.Load("Water_1x1");

            var pool = Group($"Bassin x[{x0},{x1}]", parent);
            var w = Place(water, new Vector3((x0 + x1) * 0.5f, 0.34f, (z0 + z1) * 0.5f), 0, pool);
            w.transform.localScale = new Vector3(x1 - x0, 1f, z1 - z0);

            for (float x = x0 + 1f; x < x1; x += GardenKitBuilder.Grid)
            {
                Place(rim, new Vector3(x, 0, z0), 0, pool);
                Place(rim, new Vector3(x, 0, z1), 180, pool);
            }
            for (float z = z0 + 1f; z < z1; z += GardenKitBuilder.Grid)
            {
                Place(rim, new Vector3(x0, 0, z), 90, pool);
                Place(rim, new Vector3(x1, 0, z), -90, pool);
            }
            foreach (var c in new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) })
                Place(corner, new Vector3(c.x, 0, c.y), 0, pool);
        }

        /// <summary>3 jets verticaux alignés sur l'axe du bassin (central plus haut), regroupés sous un FountainSlot.</summary>
        static void MakeBasinFountain(Transform parent, int index, string name, Vector3 center)
        {
            var root = new GameObject($"Fontaine {index:00} - {name}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = center;

            float[] zs = { -12f, 0f, 12f };
            float[] speeds = { 9f, 12.5f, 9f };
            var jets = new ParticleSystem[zs.Length];
            for (int i = 0; i < zs.Length; i++)
            {
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Nozzle_" + i, root, new Vector3(0, 0.38f, zs[i]),
                                      new Vector3(0.5f, 0.06f, 0.5f), GardenKitBuilder.MatGold, false);
                jets[i] = MakeJet(root.transform, new Vector3(0, 0.45f, zs[i]), speeds[i], i == 1 ? 0.2f : 0.14f);
            }

            var slot = root.AddComponent<FountainSlot>();
            slot.index = index;
            slot.displayName = name;
            slot.jets = jets;

            // S2 : ancre de la vanne de fontainier, sur l'allée centrale (x = ±6,6), tournée vers le bassin.
            float side = Mathf.Sign(center.x);
            FountainFactory.ValveAnchor(root.transform, new Vector3(-side * 17.4f, 0f, 0f), Vector3.zero);
        }

        static ParticleSystem MakeJet(Transform parent, Vector3 pos, float speed, float radius)
        {
            var go = new GameObject("Jet");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startSpeed = speed;
            main.startLifetime = speed / 9.81f * 2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(0.86f, 0.95f, 1f, 0.85f);
            main.gravityModifier = 1f;
            main.maxParticles = 600;
            var em = ps.emission; em.rateOverTime = 70f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = radius;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = GardenKitBuilder.MatJet;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // ------------------------------------------------------------------ helpers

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
