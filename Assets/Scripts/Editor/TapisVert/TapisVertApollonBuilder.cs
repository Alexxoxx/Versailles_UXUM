using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S3 — Enzo : Allée Royale / Tapis Vert (praticable) et Bassin d'Apollon (fontaine 12) face au Grand Canal.
    ///
    /// Menus :
    ///   Versailles UXUM/S3 Tapis Vert & Zones/1. Construire le Tapis Vert + Bassin d'Apollon
    ///   Versailles UXUM/S3 Tapis Vert & Zones/3. Ouvrir une scène bac à sable (non sauvegardée)
    ///
    /// Repère commun (1 u = 1 m, +Z = ouest) :
    ///   z 230 .. 242   escalier de 20 marches (y -6 → -10) dans l'axe, ouverture |x| &lt; 6 de la balustrade de Latone (Arthur, S2)
    ///   z 230 .. 390   Allée Royale à y = -10 : Tapis Vert central (24 m), allées de gravier, statues, vases, arbres, bosquets
    ///   z 390 .. 510   Bassin d'Apollon (0, -10, 450), ovale 44 × 32 m, char d'Apollon doré, fontaine n° 12
    ///   z > 510        perspective du Grand Canal (non praticable : balustrade à z = 510)
    /// Réutilise le kit d'Arthur (GardenKitBuilder, FountainFactory) : mêmes matériaux, même ancre de vanne « ValveAnchor ».
    /// </summary>
    public static class TapisVertApollonBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/TapisVert";
        public const string ZonePath = PrefabDir + "/TapisVert_Apollon.prefab";
        public const string ApollonPath = "Assets/Prefabs/TapisVert/Fontaine_Apollon.prefab";

        public const float Level = -10f, LatoneLevel = -6f;
        public const float StartZ = 230f, StairEndZ = 242f, AlleeEndZ = 390f, ApollonEndZ = 510f;
        public const float AlleeHalf = 40f, ApollonHalf = 60f, StairHalf = 6f, TapisHalf = 12f;
        public static readonly Vector3 ApollonCenter = new Vector3(0f, Level, 450f);

        [MenuItem("Versailles UXUM/S3 Tapis Vert & Zones/1. Construire le Tapis Vert + Bassin d'Apollon")]
        public static void BuildAll()
        {
            if (!GardenKitBuilder.Load("Balustrade_2m")) GardenKitBuilder.BuildKit();
            GardenKitBuilder.BuildMaterials();
            GardenKitBuilder.EnsureFolder(PrefabDir);
            Save(BuildApollon(), ApollonPath);

            var root = new GameObject("TapisVert_Apollon");
            BuildStairs(Group("Escalier de Latone vers l'Allée Royale", root.transform));
            BuildAllee(Group("Allée Royale - Tapis Vert", root.transform));
            BuildApollonZone(Group("Bassin d'Apollon", root.transform));
            BuildGrandCanal(Group("Perspective du Grand Canal", root.transform));
            Save(root, ZonePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S3 Tapis Vert] Prefab de zone créé : " + ZonePath);
        }

        [MenuItem("Versailles UXUM/S3 Tapis Vert & Zones/3. Ouvrir une scène bac à sable (non sauvegardée)")]
        public static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(ZonePath)) BuildAll();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);
            foreach (var path in new[] { "Assets/Prefabs/Rendu/Ambiance_Versailles.prefab", "Assets/Prefabs/Latone/Latone_Lezards.prefab", ZonePath,
                                         ZonesBuilder.PrefabPath, HudPrefabBuilder.PrefabPath })
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p) PrefabUtility.InstantiatePrefab(p);
            }
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player_Visitor.prefab");
            if (player)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(player);
                go.name = "Player";
                go.transform.position = new Vector3(0, LatoneLevel + 0.1f, 222f);
            }
            ValvePlacer.PlaceValvesInOpenScene();
            Debug.Log("[Versailles_UXUM][S3 Tapis Vert] Bac à sable : descendez l'escalier, suivez le Tapis Vert jusqu'au Bassin d'Apollon (vanne n° 12).");
        }

        // ------------------------------------------------------------------ fontaine n° 12

        static GameObject BuildApollon()
        {
            var root = new GameObject("Fontaine_Apollon");
            var slot = root.AddComponent<FountainSlot>();
            slot.index = 12;
            slot.displayName = "Bassin d'Apollon";
            var t = root.transform;
            FountainFactory.Basin(t, "Bassin", Vector3.zero, 44f, 32f, 1f);
            var gold = FountainFactory.RenduOr("M_Bronze_Dore", GardenKitBuilder.MatGold);

            // Char d'Apollon surgissant des eaux, tourné vers le Château (-Z) : 4 chevaux, char, Apollon, 4 tritons.
            var group = new GameObject("Char d'Apollon").transform;
            group.SetParent(t, false);
            group.localPosition = new Vector3(0, 0.6f, 0);
            GardenKitBuilder.Part(PrimitiveType.Cube, "Rocher", group.gameObject, new Vector3(0, 0.3f, 1.2f), new Vector3(5f, 0.8f, 6f), GardenKitBuilder.MatStoneDark, false);
            GardenKitBuilder.Part(PrimitiveType.Cube, "Char", group.gameObject, new Vector3(0, 1.3f, 2.2f), new Vector3(2.2f, 1.2f, 1.8f), gold, false);
            foreach (float s in new[] { -1f, 1f })
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Roue", group.gameObject, new Vector3(s * 1.2f, 1.1f, 2.4f), new Vector3(1.6f, 0.08f, 1.6f), gold, false)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90);
            FountainFactory.Statue(group, "Apollon", new Vector3(0, 1.8f, 2.4f), 2.8f, gold, gold);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.95f + i * 1.3f;
                var horse = FountainFactory.Creature(group, "Cheval", new Vector3(x, 0.6f, -0.6f), new Vector3(x * 1.6f, 0.6f, -6f), gold, 2.4f);
                GardenKitBuilder.Part(PrimitiveType.Cube, "Encolure", horse.gameObject, new Vector3(0, 1.25f, 1.0f), new Vector3(0.38f, 0.9f, 0.4f), gold, false)
                    .transform.localRotation = Quaternion.Euler(-30, 0, 0);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f + Mathf.PI / 4f;
                var pos = new Vector3(Mathf.Cos(a) * 6.5f, 0.6f, Mathf.Sin(a) * 5f);
                FountainFactory.Creature(t, "Triton", pos, Vector3.zero, gold, 1.6f);
                FountainFactory.ArcJet(t, pos + Vector3.up * 0.8f, new Vector3(Mathf.Cos(a) * 2.5f, 1.2f, Mathf.Sin(a) * 2f), 3.5f, 30f);
            }
            FountainFactory.VerticalJet(t, new Vector3(0, 2.2f, 2.4f), 12f, 0.2f, 90f);
            for (int k = 0; k < 10; k++) // gerbes le long de l'ovale
            {
                float a = k * Mathf.PI * 2f / 10f;
                FountainFactory.VerticalJet(t, new Vector3(Mathf.Cos(a) * 17f, 0.62f, Mathf.Sin(a) * 12f), 4f, 0.08f, 25f);
            }
            FountainFactory.ValveAnchor(t, new Vector3(0, 0, -18.5f), Vector3.zero);
            slot.jets = root.GetComponentsInChildren<ParticleSystem>(true);
            return root;
        }

        // ------------------------------------------------------------------ escalier z 230 → 242

        static void BuildStairs(Transform p)
        {
            const int steps = 20;
            float run = StairEndZ - StartZ, rise = LatoneLevel - Level, tread = run / steps, h = rise / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = LatoneLevel - (i + 1) * h + h;   // première marche au niveau de Latone
                Box(p, "Marche", new Vector3(0, (top + Level) * 0.5f, StartZ + (i + 0.5f) * tread), new Vector3(StairHalf * 2f, top - Level, tread + 0.01f), GardenKitBuilder.MatStone, false);
            }
            float len = Mathf.Sqrt(run * run + rise * rise), ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = new GameObject("Rampe (collider)");
            ramp.transform.SetParent(p, false);
            ramp.transform.localPosition = new Vector3(0, (LatoneLevel + Level) * 0.5f - 0.1f, (StartZ + StairEndZ) * 0.5f);
            ramp.transform.localRotation = Quaternion.Euler(ang, 0, 0); // descend vers +z
            ramp.AddComponent<BoxCollider>().size = new Vector3(StairHalf * 2f, 0.2f, len);
            foreach (float s in new[] { -1f, 1f })
            {
                var par = Box(p, "Parapet", new Vector3(s * (StairHalf + 0.25f), (LatoneLevel + Level) * 0.5f + 0.5f, (StartZ + StairEndZ) * 0.5f), new Vector3(0.5f, 1f, len), GardenKitBuilder.MatStoneDark, true);
                par.transform.localRotation = Quaternion.Euler(ang, 0, 0);
            }
            // Mur de soutènement sous la terrasse de Latone (vu depuis l'Allée Royale).
            Box(p, "Mur_Latone", new Vector3(0, (Level + LatoneLevel - 0.5f) * 0.5f, StartZ - 0.25f), new Vector3(AlleeHalf * 2f + 20f, LatoneLevel - 0.5f - Level, 0.5f), GardenKitBuilder.MatStoneDark, true);
            foreach (float s in new[] { -1f, 1f })
                Place(GardenKitBuilder.Load("Vase_Urn"), new Vector3(s * (StairHalf + 2.5f), Level, StairEndZ + 1.5f), p);
        }

        // ------------------------------------------------------------------ Allée Royale

        static void BuildAllee(Transform p)
        {
            Slab(p, "Sol_Allee_Royale", -AlleeHalf, StartZ, AlleeHalf, AlleeEndZ, Level);
            Box(p, "Tapis_Vert", new Vector3(0, Level + 0.01f, (StairEndZ + 2f + AlleeEndZ - 2f) * 0.5f), new Vector3(TapisHalf * 2f, 0.02f, AlleeEndZ - StairEndZ - 4f), GardenKitBuilder.MatLawn, false);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(p, "Bordure", new Vector3(s * TapisHalf, Level + 0.08f, (StairEndZ + AlleeEndZ) * 0.5f), new Vector3(0.3f, 0.16f, AlleeEndZ - StairEndZ - 4f), GardenKitBuilder.MatStone, false);
                Box(p, "Bosquet", new Vector3(s * (AlleeHalf + 1f), Level + 2.5f, (StartZ + AlleeEndZ) * 0.5f), new Vector3(2f, 5f, AlleeEndZ - StartZ), GardenKitBuilder.MatFoliage, true);
                var marble = FountainFactory.RenduOr("M_Marbre_Blanc", GardenKitBuilder.MatStone);
                for (float z = 255f; z < AlleeEndZ - 5f; z += 20f) // statues et vases alternés (les « Termes » de l'Allée Royale)
                {
                    if (((int)(z / 20f)) % 2 == 0) FountainFactory.Statue(p, "Statue", new Vector3(s * (TapisHalf + 2.5f), Level, z), 3.2f, marble, GardenKitBuilder.MatStone);
                    else Place(GardenKitBuilder.Load("Vase_Urn"), new Vector3(s * (TapisHalf + 2.5f), Level, z), p);
                }
                for (float z = 248f; z < AlleeEndZ; z += 12f) // marronniers taillés
                    Tree(p, new Vector3(s * 24f, Level, z));
            }
        }

        // ------------------------------------------------------------------ Bassin d'Apollon

        static void BuildApollonZone(Transform p)
        {
            Slab(p, "Sol_Apollon", -ApollonHalf, AlleeEndZ, ApollonHalf, ApollonEndZ, Level);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ApollonPath);
            var f = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p);
            f.name = "Fontaine 12 - Bassin d'Apollon";
            f.transform.localPosition = ApollonCenter;
            foreach (float s in new[] { -1f, 1f })
            {
                Box(p, "Bosquet", new Vector3(s * (ApollonHalf + 1f), Level + 2.5f, (AlleeEndZ + ApollonEndZ) * 0.5f), new Vector3(2f, 5f, ApollonEndZ - AlleeEndZ + 2f), GardenKitBuilder.MatFoliage, true);
                Box(p, "Bosquet", new Vector3(s * (AlleeHalf + ApollonHalf) * 0.5f, Level + 2.5f, AlleeEndZ + 1f), new Vector3(ApollonHalf - AlleeHalf, 5f, 2f), GardenKitBuilder.MatFoliage, true);
                for (float z = 400f; z < ApollonEndZ; z += 12f) Tree(p, new Vector3(s * 52f, Level, z));
            }
            // Balustrade de fin de visite face au Grand Canal (z = 510).
            var bal = GardenKitBuilder.Load("Balustrade_2m");
            for (float x = -ApollonHalf + 1f; x < ApollonHalf; x += GardenKitBuilder.Grid) Place(bal, new Vector3(x, Level, ApollonEndZ - 0.3f), p);
        }

        // ------------------------------------------------------------------ Grand Canal (décor, non praticable)

        static void BuildGrandCanal(Transform p)
        {
            const float canalHalf = 31f, canalEnd = 1600f, crossZ = 1050f, crossHalf = 40f, crossLen = 520f;
            Box(p, "Eau_Grand_Canal", new Vector3(0, Level - 0.4f, (ApollonEndZ + 6f + canalEnd) * 0.5f), new Vector3(canalHalf * 2f, 0.1f, canalEnd - ApollonEndZ - 6f), GardenKitBuilder.MatWater, false);
            Box(p, "Eau_Bras_Transversal", new Vector3(0, Level - 0.4f, crossZ), new Vector3(crossLen * 2f, 0.1f, crossHalf * 2f), GardenKitBuilder.MatWater, false);
            Box(p, "Rond_Grand_Canal", new Vector3(0, Level - 0.35f, ApollonEndZ + 30f), new Vector3(canalHalf * 2f + 30f, 0.1f, 46f), GardenKitBuilder.MatWater, false);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(p, "Quai", new Vector3(s * (canalHalf + 0.5f), Level - 0.2f, (ApollonEndZ + canalEnd) * 0.5f), new Vector3(1f, 0.4f, canalEnd - ApollonEndZ), GardenKitBuilder.MatStone, false);
                Box(p, "Pelouse", new Vector3(s * (canalHalf + 30f), Level - 0.1f, (ApollonEndZ + canalEnd) * 0.5f), new Vector3(58f, 0.2f, canalEnd - ApollonEndZ), GardenKitBuilder.MatLawn, false);
                Box(p, "Futaie", new Vector3(s * (canalHalf + 64f), Level + 7f, (ApollonEndZ + canalEnd) * 0.5f), new Vector3(10f, 14f, canalEnd - ApollonEndZ), GardenKitBuilder.MatFoliage, false);
            }
        }

        // ------------------------------------------------------------------ helpers

        static void Tree(Transform p, Vector3 pos)
        {
            var t = Group("Arbre", p);
            t.localPosition = pos;
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Tronc", t.gameObject, new Vector3(0, 2f, 0), new Vector3(0.5f, 2f, 0.5f), GardenKitBuilder.MatStoneDark, true);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Houppier", t.gameObject, new Vector3(0, 5.5f, 0), new Vector3(5f, 4.5f, 5f), GardenKitBuilder.MatFoliage, false);
        }

        static void Slab(Transform p, string name, float x0, float z0, float x1, float z1, float y)
            => Box(p, name, new Vector3((x0 + x1) * 0.5f, y - 0.25f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.5f, z1 - z0), GardenKitBuilder.MatGravel, true);

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
            => GardenKitBuilder.Part(PrimitiveType.Cube, name, parent.gameObject, pos, size, mat, collider);

        static GameObject Place(GameObject prefab, Vector3 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Save(GameObject root, string path)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (!tr.GetComponent<ParticleSystem>())
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
