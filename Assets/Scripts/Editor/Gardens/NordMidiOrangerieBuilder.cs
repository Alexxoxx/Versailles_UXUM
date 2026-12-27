using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S3 — Arthur : Parterre du Nord (fontaines 6-8), Parterre du Midi (9-10), Cent-Marches et Orangerie (11).
    ///
    /// Menus :
    ///   Versailles UXUM/S3 Jardins/1. Construire les fontaines (Couronnes, Pyramide, Midi, Orangerie)
    ///   Versailles UXUM/S3 Jardins/2. Construire le prefab Nord + Midi + Orangerie
    ///   Versailles UXUM/S3 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)
    ///
    /// Repère commun (1 u = 1 m, +Z = ouest, +X = nord) :
    ///   Parterre du Nord   x   50 .. 150, z -20 .. 90, y = 0 : Couronne Est (95, 20) #6, Couronne Ouest (95, 70) #7,
    ///                      Pyramide (128, 45) #8 ; accès depuis la Terrasse par l'ouverture de la balustrade (z 40 .. 50).
    ///   Parterre du Midi   x -140 .. -50, z -20 .. 90, y = 0 : Bassins du Midi Est (-95, 20) #9 et Ouest (-95, 70) #10.
    ///   Cent-Marches       deux volées de 50 marches (z 0 .. 8 et 72 .. 80), x -140 → -165, de y = 0 à y = -10.
    ///   Orangerie          x -230 .. -140, z -10 .. 100, y = -10 : Bassin de l'Orangerie (-190, 45) #11,
    ///                      galerie à arcades dans le mur de soutènement (x = -140), orangers en caisse.
    /// Bosquets (haies de 4 m) en limite du domaine visitable.
    /// </summary>
    public static class NordMidiOrangerieBuilder
    {
        public const string FountainDir = "Assets/Prefabs/Fontaines";
        public const string ZoneDir = "Assets/Prefabs/Parterres";
        public const string ZonePath = ZoneDir + "/Nord_Midi_Orangerie.prefab";
        const string CouronnePath = FountainDir + "/Fontaine_Couronne.prefab";
        const string PyramidePath = FountainDir + "/Fontaine_Pyramide.prefab";
        const string MidiPath = FountainDir + "/Fontaine_Midi.prefab";
        const string OrangeriePath = FountainDir + "/Fontaine_Orangerie.prefab";

        public const float Z0 = -20f, Z1 = 90f, NordX0 = 50f, NordX1 = 150f, MidiX0 = -140f, MidiX1 = -50f, ChateauX = 38f;
        public const float OrLevel = -10f, OrX0 = -230f, OrX1 = -140f, OrZ0 = -10f, OrZ1 = 100f, CentMarchesX = -165f;
        public static readonly float[][] Flights = { new[] { 0f, 8f }, new[] { 72f, 80f } };
        const float LatoneLevel = -6f, TerraceEdgeZ = 80f;

        static Material matHedge, matOrange;

        [MenuItem("Versailles UXUM/S3 Jardins/1. Construire les fontaines (Couronnes, Pyramide, Midi, Orangerie)")]
        public static void BuildFountainPrefabs()
        {
            if (!GardenKitBuilder.Load("Stair_Flight_2m")) GardenKitBuilder.BuildKit();
            GardenKitBuilder.BuildMaterials();
            GardenKitBuilder.EnsureFolder(FountainDir);
            Save(BuildCouronne(), CouronnePath);
            Save(BuildPyramide(), PyramidePath);
            Save(BuildMidi(), MidiPath);
            Save(BuildOrangerie(), OrangeriePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S3 Jardins] Fontaines Couronne, Pyramide, Midi et Orangerie construites dans " + FountainDir);
        }

        [MenuItem("Versailles UXUM/S3 Jardins/2. Construire le prefab Nord + Midi + Orangerie")]
        public static void BuildAll()
        {
            BuildFountainPrefabs();
            // La Terrasse (S1) est régénérée : ses balustrades latérales s'ouvrent vers le Nord et le Midi (z 40 .. 50).
            TerrasseParterreEauBuilder.BuildZonePrefab();
            GardenKitBuilder.EnsureFolder(ZoneDir);
            matHedge = GardenKitBuilder.MatFoliage;
            matOrange = GardenKitBuilder.MakeMat("M_Orange", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.95f, 0.55f, 0.12f), 0.4f);

            var root = new GameObject("Nord_Midi_Orangerie");
            BuildNord(Group("Parterre du Nord", root.transform));
            BuildMidi(Group("Parterre du Midi", root.transform));
            BuildOrangerieZone(Group("Orangerie & Cent-Marches", root.transform));

            Save(root, ZonePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S3 Jardins] Prefab de zone créé : " + ZonePath);
        }

        [MenuItem("Versailles UXUM/S3 Jardins/3. Ouvrir une scène bac à sable (non sauvegardée)")]
        public static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(ZonePath)) BuildAll();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);
            foreach (var path in new[] { "Assets/Prefabs/Rendu/Ambiance_Versailles.prefab", TerrasseParterreEauBuilder.PrefabPath, ZonePath,
                                         "Assets/Prefabs/Latone/Latone_Lezards.prefab", "Assets/Prefabs/UI/HUD.prefab" })
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p) PrefabUtility.InstantiatePrefab(p);
            }
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player_Visitor.prefab");
            if (player)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(player);
                go.name = "Player";
                go.transform.SetPositionAndRotation(new Vector3(-40f, 0.1f, 45f), Quaternion.Euler(0, -90f, 0));
            }
            var vp = System.Type.GetType("VersaillesUXUM.EditorTools.ValvePlacer");
            vp?.GetMethod("PlaceValvesInOpenScene")?.Invoke(null, null);
            Debug.Log("[Versailles_UXUM][S3 Jardins] Bac à sable : départ sur la Terrasse face au Midi ; Cent-Marches vers l'Orangerie à x = -140.");
        }

        // ================================================================== fontaines réutilisables

        static GameObject NewFountain(string name)
        {
            var root = new GameObject(name);
            var slot = root.AddComponent<FountainSlot>();
            slot.displayName = name;
            return root;
        }

        static void Finish(GameObject root, Vector3 anchor)
        {
            FountainFactory.ValveAnchor(root.transform, anchor, Vector3.zero);
            root.GetComponent<FountainSlot>().jets = root.GetComponentsInChildren<ParticleSystem>(true);
        }

        /// <summary>Bassin des Couronnes : couronne dorée au centre, 8 jets en arc qui se rejoignent au-dessus (forme de couronne).</summary>
        static GameObject BuildCouronne()
        {
            var root = NewFountain("Fontaine_Couronne");
            var t = root.transform;
            FountainFactory.Basin(t, "Bassin", Vector3.zero, 16f, 16f);
            var gold = FountainFactory.RenduOr("M_Bronze_Dore", GardenKitBuilder.MatGold);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Socle", root, new Vector3(0, 0.7f, 0), new Vector3(1.6f, 0.4f, 1.6f), GardenKitBuilder.MatStone, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GardenKitBuilder.Part(PrimitiveType.Sphere, "Fleuron", root, new Vector3(Mathf.Cos(a) * 0.75f, 1.35f, Mathf.Sin(a) * 0.75f), Vector3.one * 0.4f, gold, false);
                FountainFactory.ArcJet(t, new Vector3(Mathf.Cos(a) * 5.6f, 0.65f, Mathf.Sin(a) * 5.6f), new Vector3(Mathf.Cos(a) * 0.6f, 1.2f, Mathf.Sin(a) * 0.6f), 3.2f, 25f);
            }
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Couronne", root, new Vector3(0, 1.3f, 0), new Vector3(1.5f, 0.12f, 1.5f), gold, false);
            FountainFactory.VerticalJet(t, new Vector3(0, 1.5f, 0), 5f, 0.12f, 60f);
            Finish(root, new Vector3(-10.5f, 0, 0));
            return root;
        }

        /// <summary>Fontaine de la Pyramide : quatre vasques superposées, jet sommital et nappes qui retombent de vasque en vasque.</summary>
        static GameObject BuildPyramide()
        {
            var root = NewFountain("Fontaine_Pyramide");
            var t = root.transform;
            FountainFactory.Basin(t, "Bassin", Vector3.zero, 14f, 14f);
            var gold = FountainFactory.RenduOr("M_Bronze_Dore", GardenKitBuilder.MatGold);
            var marble = FountainFactory.RenduOr("M_Marbre_Blanc", GardenKitBuilder.MatStone);
            float[] radius = { 3.0f, 2.1f, 1.3f, 0.7f };
            float[] top = { 1.6f, 2.8f, 3.8f, 4.6f };
            for (int i = 0; i < 4; i++)
            {
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Fut", root, new Vector3(0, top[i] - 0.6f, 0), new Vector3(0.6f, 0.6f, 0.6f), marble, false);
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Vasque", root, new Vector3(0, top[i] - 0.1f, 0), new Vector3(radius[i] * 2f, 0.1f, radius[i] * 2f), marble, false);
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Eau_vasque", root, new Vector3(0, top[i] + 0.01f, 0), new Vector3(radius[i] * 1.8f, 0.01f, radius[i] * 1.8f), GardenKitBuilder.MatWater, false);
                if (i < 3) // nappes : 6 filets d'eau qui retombent sur la vasque inférieure (ou le bassin)
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (k + 0.5f * i) * Mathf.PI / 3f;
                        var from = new Vector3(Mathf.Cos(a) * radius[i], top[i], Mathf.Sin(a) * radius[i]);
                        float lowerY = i == 0 ? 0.62f : top[i - 1];
                        var to = new Vector3(Mathf.Cos(a) * (radius[i] + 0.7f), lowerY, Mathf.Sin(a) * (radius[i] + 0.7f));
                        FountainFactory.ArcJet(t, from, to, 0.15f, 18f);
                    }
            }
            for (int k = 0; k < 4; k++) // tritons dorés aux angles de la première vasque
            {
                float a = k * Mathf.PI / 2f + Mathf.PI / 4f;
                FountainFactory.Creature(t, "Triton", new Vector3(Mathf.Cos(a) * 2.4f, 1.6f, Mathf.Sin(a) * 2.4f), new Vector3(Mathf.Cos(a) * 6f, 1.6f, Mathf.Sin(a) * 6f), gold, 1.2f);
            }
            FountainFactory.VerticalJet(t, new Vector3(0, top[3] + 0.1f, 0), 3.5f, 0.1f, 50f);
            Finish(root, new Vector3(-9.5f, 0, 0));
            return root;
        }

        /// <summary>Bassin du Midi : grand bassin rond, jet central de 7 m et quatre jets d'accompagnement.</summary>
        static GameObject BuildMidi()
        {
            var root = NewFountain("Fontaine_Midi");
            var t = root.transform;
            FountainFactory.Basin(t, "Bassin", Vector3.zero, 18f, 18f);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Champignon", root, new Vector3(0, 0.75f, 0), new Vector3(1.4f, 0.15f, 1.4f), GardenKitBuilder.MatStone, false);
            FountainFactory.VerticalJet(t, new Vector3(0, 0.9f, 0), 7f, 0.14f, 70f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f;
                FountainFactory.VerticalJet(t, new Vector3(Mathf.Cos(a) * 2.2f, 0.65f, Mathf.Sin(a) * 2.2f), 3f, 0.08f, 30f);
            }
            Finish(root, new Vector3(11f, 0, 0));
            return root;
        }

        /// <summary>Bassin de l'Orangerie : très grand bassin, jet de 10 m et couronne de 8 jets en arc.</summary>
        static GameObject BuildOrangerie()
        {
            var root = NewFountain("Fontaine_Orangerie");
            var t = root.transform;
            FountainFactory.Basin(t, "Bassin", Vector3.zero, 28f, 28f, 0.9f);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Champignon", root, new Vector3(0, 0.8f, 0), new Vector3(1.8f, 0.2f, 1.8f), GardenKitBuilder.MatStone, false);
            FountainFactory.VerticalJet(t, new Vector3(0, 1.0f, 0), 10f, 0.18f, 80f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                FountainFactory.ArcJet(t, new Vector3(Mathf.Cos(a) * 9f, 0.65f, Mathf.Sin(a) * 9f), new Vector3(Mathf.Cos(a) * 3.5f, 0.62f, Mathf.Sin(a) * 3.5f), 2.5f, 25f);
            }
            Finish(root, new Vector3(16.5f, 0, 0));
            return root;
        }

        // ================================================================== Parterre du Nord

        static void BuildNord(Transform p)
        {
            Slab(p, "Sol_Nord", NordX0, Z0, NordX1, Z1, 0f);
            Slab(p, "Sol_Nord_Aile", ChateauX, Z0, NordX0, 0f, 0f);   // le long de l'aile du Château
            foreach (var r in new[] { new Vector4(58, -14, 88, 13), new Vector4(102, -14, 118, 13), new Vector4(58, 27, 88, 38), new Vector4(102, 27, 118, 38),
                                      new Vector4(58, 52, 88, 63), new Vector4(102, 52, 118, 63), new Vector4(58, 77, 88, 86), new Vector4(102, 77, 118, 86),
                                      new Vector4(136, -14, 146, 36), new Vector4(136, 54, 146, 86) })
                LawnPanel(p, r, 0f);
            PlaceFountain(CouronnePath, p, new Vector3(95, 0, 20), 6, "Bassin de la Couronne Est");
            PlaceFountain(CouronnePath, p, new Vector3(95, 0, 70), 7, "Bassin de la Couronne Ouest");
            PlaceFountain(PyramidePath, p, new Vector3(128, 0, 45), 8, "Fontaine de la Pyramide");

            Hedge(p, ChateauX, Z0 - 2f, NordX1 + 2f, Z0, 0f);          // bosquets au nord-est
            Hedge(p, NordX1, Z0, NordX1 + 2f, Z1 + 2f, 0f);            // bosquets au nord
            Hedge(p, NordX0, Z1, NordX1, Z1 + 2f, 0f);                 // bosquets côté Latone
            Talus(p, NordX0, Z1, NordX1 + 2f, Z1 + 1f);
            Talus(p, NordX0, TerraceEdgeZ, NordX0 + 0.6f, Z1);         // dénivelé vers le palier de Latone
            BalustradeAlongZ(p, NordX0 + 0.3f, TerraceEdgeZ, Z1, 0f);
        }

        // ================================================================== Parterre du Midi

        static void BuildMidi(Transform p)
        {
            Slab(p, "Sol_Midi", MidiX0, Z0, MidiX1, Z1, 0f);
            Slab(p, "Sol_Midi_Aile", MidiX1, Z0, -ChateauX, 0f, 0f);
            foreach (var r in new[] { new Vector4(-88, -14, -58, 13), new Vector4(-118, -14, -102, 13), new Vector4(-88, 27, -58, 38), new Vector4(-118, 27, -102, 38),
                                      new Vector4(-88, 52, -58, 63), new Vector4(-118, 52, -102, 63), new Vector4(-88, 77, -58, 86), new Vector4(-118, 77, -102, 86) })
                LawnPanel(p, new Vector4(r.z, r.y, r.x, r.w), 0f);
            PlaceFountain(MidiPath, p, new Vector3(-95, 0, 20), 9, "Bassin du Midi Est");
            PlaceFountain(MidiPath, p, new Vector3(-95, 0, 70), 10, "Bassin du Midi Ouest");

            Hedge(p, MidiX0 - 2f, Z0 - 2f, -ChateauX, Z0, 0f);
            Hedge(p, MidiX0, Z1, MidiX1, Z1 + 2f, 0f);
            Talus(p, MidiX0, Z1, MidiX1, Z1 + 1f);
            Talus(p, MidiX1 - 0.6f, TerraceEdgeZ, MidiX1, Z1);
            BalustradeAlongZ(p, MidiX1 - 0.3f, TerraceEdgeZ, Z1, 0f);

            // Garde-corps au-dessus de l'Orangerie (x = -140), interrompu par les deux volées des Cent-Marches.
            var bal = GardenKitBuilder.Load("Balustrade_2m");
            for (float z = Z0 + 1f; z < Z1; z += GardenKitBuilder.Grid)
            {
                bool inFlight = false;
                foreach (var f in Flights) if (z > f[0] && z < f[1]) inFlight = true;
                if (!inFlight) Place(bal, new Vector3(MidiX0 + 0.3f, 0, z), 90, p);
            }
        }

        // ================================================================== Orangerie et Cent-Marches

        static void BuildOrangerieZone(Transform p)
        {
            Slab(p, "Sol_Orangerie", OrX0, OrZ0, OrX1, OrZ1, OrLevel);
            foreach (var r in new[] { new Vector4(-226, -6, -206, 38), new Vector4(-174, -6, -150, 38), new Vector4(-226, 52, -206, 96), new Vector4(-174, 52, -150, 96) })
                LawnPanel(p, r, OrLevel);
            PlaceFountain(OrangeriePath, p, new Vector3(-190, OrLevel, 45), 11, "Bassin de l'Orangerie");

            // Mur de soutènement (10 m) et galerie à arcades de l'Orangerie entre les deux volées.
            var stone = GardenKitBuilder.MatStone;
            var dark = GardenKitBuilder.MatStoneDark;
            Box(p, "Mur_Orangerie", new Vector3(MidiX0 + 0.25f, OrLevel * 0.5f, (Z0 + OrZ1) * 0.5f), new Vector3(0.5f, -OrLevel, OrZ1 - Z0), stone, true);
            for (float z = 12f; z <= 68f; z += 7f)
            {
                Box(p, "Arcade_Orangerie", new Vector3(MidiX0 - 0.05f, OrLevel + 3.5f, z), new Vector3(0.12f, 7f, 4.2f), dark, false);
                Box(p, "Clef_Arcade", new Vector3(MidiX0 - 0.1f, OrLevel + 7.3f, z), new Vector3(0.2f, 0.6f, 0.8f), stone, false);
                OrangeTree(p, new Vector3(MidiX0 - 3.5f, OrLevel, z + 3.5f));
            }
            for (float z = -4f; z <= 94f; z += 8f)
            {
                OrangeTree(p, new Vector3(-200f, OrLevel, z));
                OrangeTree(p, new Vector3(-180f, OrLevel, z));
            }

            foreach (var f in Flights) CentMarches(p, f[0], f[1]);

            Hedge(p, OrX0 - 2f, OrZ0 - 2f, OrX0, OrZ1 + 2f, OrLevel);
            Hedge(p, OrX0, OrZ0 - 2f, OrX1, OrZ0, OrLevel);
            Hedge(p, OrX0, OrZ1, OrX1, OrZ1 + 2f, OrLevel);
        }

        /// <summary>Volée des Cent-Marches : 50 marches de 0,20 m sur 0,50 m (x -140 → -165), massif plein, rampe invisible, parapets.</summary>
        static void CentMarches(Transform p, float z0, float z1)
        {
            var t = Group($"Cent-Marches z {z0:0}-{z1:0}", p);
            const int steps = 50;
            float run = MidiX0 - CentMarchesX, rise = -OrLevel, tread = run / steps, h = rise / steps;
            float zc = (z0 + z1) * 0.5f, w = z1 - z0;
            for (int i = 0; i < steps; i++)
            {
                float top = -(i + 1) * h;               // marche i : de x = -140 - i·tread vers l'Orangerie
                float x = MidiX0 - (i + 0.5f) * tread;
                Box(t, "Marche", new Vector3(x, (top + h + OrLevel) * 0.5f, zc), new Vector3(tread + 0.01f, top + h - OrLevel, w), GardenKitBuilder.MatStone, false);
            }
            float len = Mathf.Sqrt(run * run + rise * rise), ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = new GameObject("Rampe (collider)");
            ramp.transform.SetParent(t, false);
            ramp.transform.localPosition = new Vector3((MidiX0 + CentMarchesX) * 0.5f, OrLevel * 0.5f - 0.1f, zc);
            ramp.transform.localRotation = Quaternion.Euler(0, 0, ang); // monte vers +x
            ramp.AddComponent<BoxCollider>().size = new Vector3(len, 0.2f, w);
            foreach (float z in new[] { z0 - 0.25f, z1 + 0.25f })
            {
                var par = Box(t, "Parapet", new Vector3((MidiX0 + CentMarchesX) * 0.5f, OrLevel * 0.5f + 0.5f, z), new Vector3(len, 1f, 0.5f), GardenKitBuilder.MatStoneDark, true);
                par.transform.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        // ================================================================== helpers

        static void Slab(Transform p, string name, float x0, float z0, float x1, float z1, float y)
            => Box(p, name, new Vector3((x0 + x1) * 0.5f, y - 0.25f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.5f, z1 - z0), GardenKitBuilder.MatGravel, true);

        /// <summary>Panneau de gazon (x0, z0, x1, z1) bordé de buis taillé (0,5 m, bloque le passage), ifs en cône aux angles.</summary>
        static void LawnPanel(Transform p, Vector4 r, float y)
        {
            float x0 = Mathf.Min(r.x, r.z), x1 = Mathf.Max(r.x, r.z), z0 = r.y, z1 = r.w;
            var t = Group("Parterre", p);
            Box(t, "Gazon", new Vector3((x0 + x1) * 0.5f, y + 0.01f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.02f, z1 - z0), GardenKitBuilder.MatLawn, false);
            const float b = 0.35f, bh = 0.5f;
            Box(t, "Buis", new Vector3((x0 + x1) * 0.5f, y + bh * 0.5f, z0), new Vector3(x1 - x0, bh, b), matHedge, true);
            Box(t, "Buis", new Vector3((x0 + x1) * 0.5f, y + bh * 0.5f, z1), new Vector3(x1 - x0, bh, b), matHedge, true);
            Box(t, "Buis", new Vector3(x0, y + bh * 0.5f, (z0 + z1) * 0.5f), new Vector3(b, bh, z1 - z0), matHedge, true);
            Box(t, "Buis", new Vector3(x1, y + bh * 0.5f, (z0 + z1) * 0.5f), new Vector3(b, bh, z1 - z0), matHedge, true);
            foreach (var c in new[] { new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1) })
            {
                var yew = Group("If", t);
                yew.localPosition = c;
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Cone_bas", yew.gameObject, new Vector3(0, 0.9f, 0), new Vector3(1.4f, 0.9f, 1.4f), matHedge, false);
                GardenKitBuilder.Part(PrimitiveType.Cylinder, "Cone_haut", yew.gameObject, new Vector3(0, 2.4f, 0), new Vector3(0.8f, 0.6f, 0.8f), matHedge, false);
                GardenKitBuilder.Part(PrimitiveType.Sphere, "Pointe", yew.gameObject, new Vector3(0, 3.2f, 0), Vector3.one * 0.5f, matHedge, false);
            }
        }

        static void Hedge(Transform p, float x0, float z0, float x1, float z1, float y)
            => Box(p, "Bosquet", new Vector3((x0 + x1) * 0.5f, y + 2f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 4f, z1 - z0), matHedge, true);

        /// <summary>Mur de soutènement visible depuis le palier de Latone (y -6 .. 0).</summary>
        static void Talus(Transform p, float x0, float z0, float x1, float z1)
            => Box(p, "Talus", new Vector3((x0 + x1) * 0.5f, LatoneLevel * 0.5f - 0.25f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, -LatoneLevel - 0.5f, z1 - z0), GardenKitBuilder.MatStoneDark, true);

        static void BalustradeAlongZ(Transform p, float x, float z0, float z1, float y)
        {
            var bal = GardenKitBuilder.Load("Balustrade_2m");
            for (float z = z0 + 1f; z < z1; z += GardenKitBuilder.Grid) Place(bal, new Vector3(x, y, z), 90, p);
        }

        static void OrangeTree(Transform p, Vector3 pos)
        {
            var t = Group("Oranger en caisse", p);
            t.localPosition = pos;
            GardenKitBuilder.Part(PrimitiveType.Cube, "Caisse", t.gameObject, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.9f), GardenKitBuilder.MatStoneDark, true);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Tronc", t.gameObject, new Vector3(0, 1.3f, 0), new Vector3(0.12f, 0.5f, 0.12f), GardenKitBuilder.MatStoneDark, false);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Feuillage", t.gameObject, new Vector3(0, 2.2f, 0), new Vector3(1.4f, 1.3f, 1.4f), matHedge, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f;
                GardenKitBuilder.Part(PrimitiveType.Sphere, "Orange", t.gameObject, new Vector3(Mathf.Cos(a) * 0.62f, 2.1f + (i % 2) * 0.35f, Mathf.Sin(a) * 0.62f), Vector3.one * 0.14f, matOrange, false);
            }
        }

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

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
            => GardenKitBuilder.Part(PrimitiveType.Cube, name, parent.gameObject, pos, size, mat, collider);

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
