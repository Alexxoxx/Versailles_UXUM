using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S3 — Alex : intérieur visitable du corps central du Château, derrière la façade Ouest (Enzo, S1).
    ///
    /// Menus :
    ///   Versailles UXUM/S3 Château/1. Construire l'intérieur (Galerie Basse, Escaliers, Galerie des Glaces)
    ///   Versailles UXUM/S3 Château/2. Ouvrir une scène bac à sable (non sauvegardée)
    ///
    /// Repère commun : façade à z = 0 (parement vers +Z), mur intérieur de façade à z = -1, corps de logis jusqu'à z = -20,
    /// x de -38 à 38. Niveaux : rez-de-chaussée y = 0, étage noble y = 6,4 (bandeau de la façade), plafond y = 13, toit y = 17.
    ///
    ///   Rez-de-chaussée  « Galerie Basse » : vestibule à colonnes, entrée par les 3 portes centrales de la façade.
    ///   Escaliers d'honneur : deux volées droites le long de x (z -19 .. -15) : nord x 6 → 22, sud x -6 → -22, 6,4 m de montée.
    ///   Étage noble : Antichambre (z -20 .. -11), Salons de la Guerre (x 34 .. 38) et de la Paix (x -38 .. -34),
    ///                 Galerie des Glaces (x -34 .. 34, z -11 .. -1) : 17 fenêtres de la façade face à 17 arcades de miroirs,
    ///                 parquet de Versailles, pilastres de marbre, 8 lustres, sonde de réflexion à projection de boîte.
    ///
    /// Les toits et plafonds sont nommés « Toit_* » : la minimap (Enzo, S3) les masque pour montrer l'intérieur.
    /// Le portail de la façade est ouvert et le volume plein « Corps_de_logis » retiré dans FacadeOuestBuilder (même PR).
    /// </summary>
    public static class InterieurChateauBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/Interieur";
        public const string PrefabPath = PrefabDir + "/Chateau_Interieur.prefab";
        const string MatDir = "Assets/Materials/Interieur";
        const string TexDir = "Assets/Textures/Interieur";

        public const float X0 = -38f, X1 = 38f, ZBack = -20f, ZFront = -1f;
        public const float Etage = 6.4f, Plafond = 13f, Toit = 17f;
        public const float GalerieZ0 = -11f, GalerieX = 34f;
        public const float StairZ0 = -19f, StairZ1 = -15f, StairX0 = 6f, StairX1 = 22f;

        static Material mMarbreSol, mParquet, mMur, mMurEtage, mMiroir, mOr, mMarbreRouge, mCristal, mPlafondPeint, mPlomb, mPierre;

        [MenuItem("Versailles UXUM/S3 Château/1. Construire l'intérieur (Galerie Basse, Escaliers, Galerie des Glaces)")]
        public static void BuildAll()
        {
            EnsureFolder(PrefabDir);
            EnsureFolder(MatDir);
            EnsureFolder(TexDir);
            BuildMaterials();

            var root = new GameObject("Chateau_Interieur");
            BuildShell(Group("Enveloppe", root.transform));
            BuildGalerieBasse(Group("Galerie Basse", root.transform));
            BuildStairs(Group("Escaliers d'honneur", root.transform));
            BuildEtage(Group("Etage noble", root.transform));
            BuildGalerieDesGlaces(Group("Galerie des Glaces", root.transform));

            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (!tr.GetComponent<Light>() && !tr.GetComponent<ReflectionProbe>())
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S3 Château] Intérieur construit : " + PrefabPath);
        }

        [MenuItem("Versailles UXUM/S3 Château/2. Ouvrir une scène bac à sable (non sauvegardée)")]
        public static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) BuildAll();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);
            foreach (var path in new[] { "Assets/Prefabs/Rendu/Ambiance_Versailles.prefab", "Assets/Prefabs/Chateau/Facade_Ouest.prefab",
                                         PrefabPath, "Assets/Prefabs/Terrasse/Terrasse_ParterreEau_Latone.prefab", "Assets/Prefabs/UI/HUD.prefab" })
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p) PrefabUtility.InstantiatePrefab(p);
            }
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player_Visitor.prefab");
            if (player)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(player);
                go.name = "Player";
                go.transform.SetPositionAndRotation(new Vector3(0, 0.1f, 6f), Quaternion.Euler(0, 180f, 0));
            }
            Debug.Log("[Versailles_UXUM][S3 Château] Bac à sable : entrez par les portes centrales, montez l'escalier nord (x > 6), " +
                      "traversez le Salon de la Guerre puis la Galerie des Glaces.");
        }

        // ------------------------------------------------------------------ enveloppe (murs, dalles, toit)

        static void BuildShell(Transform p)
        {
            // Sol du rez-de-chaussée (marbre en damier), dessus à y = 0.
            Box(p, "Sol_RdC", new Vector3(0, -0.25f, (ZBack + 0f) * 0.5f), new Vector3(X1 - X0, 0.5f, -ZBack), mMarbreSol, true);
            // Mur du fond et murs pignons (pleine hauteur).
            Box(p, "Mur_Fond", new Vector3(0, Toit * 0.5f, ZBack - 0.25f), new Vector3(X1 - X0 + 1f, Toit, 0.5f), mMur, true);
            foreach (float s in new[] { -1f, 1f })
                Box(p, s > 0 ? "Mur_Nord" : "Mur_Sud", new Vector3(s * (X1 + 0.25f), Toit * 0.5f, (ZBack + ZFront) * 0.5f),
                    new Vector3(0.5f, Toit, ZFront - ZBack + 0.5f), mMur, true);
            // Plafond de l'étage et toit (masqués sur la minimap : préfixe « Toit »).
            Box(p, "Toit_Plafond_Etage", new Vector3(0, Plafond + 0.2f, (ZBack + ZFront) * 0.5f), new Vector3(X1 - X0, 0.4f, ZFront - ZBack), mPlafondPeint, false);
            Box(p, "Toit_Chateau", new Vector3(0, Toit + 0.15f, (ZBack + ZFront) * 0.5f - 0.25f), new Vector3(X1 - X0 + 1f, 0.3f, ZFront - ZBack + 0.5f), mPlomb, true);
        }

        // ------------------------------------------------------------------ rez-de-chaussée

        static void BuildGalerieBasse(Transform p)
        {
            for (float x = -30f; x <= 30f; x += 10f)
                foreach (float z in new[] { -6.5f, -13f })
                {
                    if (z < StairZ1 + 1f && Mathf.Abs(x) > StairX0 - 1f && Mathf.Abs(x) < StairX1 + 1f) continue;
                    Box(p, "Pilier", new Vector3(x, 3f, z), new Vector3(1f, 6f, 1f), mPierre, true);
                    Box(p, "Chapiteau", new Vector3(x, 5.8f, z), new Vector3(1.3f, 0.4f, 1.3f), mPierre, false);
                }
            // Plafond voûté du rez-de-chaussée = sous-face de la dalle de l'étage (BuildEtage) ; deux lanternes.
            foreach (float x in new[] { -16f, 16f })
                Lantern(p, new Vector3(x, 5.2f, -8f), 10f, 1.6f);
        }

        // ------------------------------------------------------------------ escaliers d'honneur

        static void BuildStairs(Transform p)
        {
            foreach (float s in new[] { 1f, -1f })
            {
                var t = Group(s > 0 ? "Escalier Nord (vers Salon de la Guerre)" : "Escalier Sud (vers Salon de la Paix)", p);
                const int steps = 40;
                float run = StairX1 - StairX0, rise = Etage;
                float tread = run / steps, h = rise / steps;
                float zc = (StairZ0 + StairZ1) * 0.5f, width = StairZ1 - StairZ0;
                for (int i = 0; i < steps; i++)
                {
                    float top = (i + 1) * h;
                    float x = s * (StairX0 + (i + 0.5f) * tread);
                    Box(t, "Marche", new Vector3(x, top * 0.5f, zc), new Vector3(tread + 0.01f, top, width), mMarbreSol, false);
                }
                // Rampe invisible : le CharacterController monte sans à-coups (pente 21,8°).
                float len = Mathf.Sqrt(run * run + rise * rise);
                float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                var ramp = new GameObject("Rampe (collider)");
                ramp.transform.SetParent(t, false);
                ramp.transform.localPosition = new Vector3(s * (StairX0 + run * 0.5f), rise * 0.5f - 0.1f, zc);
                ramp.transform.localRotation = Quaternion.Euler(0, 0, s * ang);
                ramp.AddComponent<BoxCollider>().size = new Vector3(len, 0.2f, width);
                // Rampe d'appui dorée côté vide (z = -15) et garde-corps de la trémie à l'étage.
                var rail = Box(t, "Main_courante", new Vector3(s * (StairX0 + run * 0.5f), rise * 0.5f + 1f, StairZ1 - 0.1f), new Vector3(len, 0.08f, 0.08f), mOr, false);
                rail.transform.localRotation = Quaternion.Euler(0, 0, s * ang);
                Box(t, "Garde_corps_tremie", new Vector3(s * (StairX0 + run * 0.5f), Etage + 0.5f, StairZ1 + 0.1f), new Vector3(run, 1f, 0.15f), mOr, true);
                Box(t, "Garde_corps_tremie_bout", new Vector3(s * (StairX0 - 0.1f), Etage + 0.5f, zc), new Vector3(0.15f, 1f, width), mOr, true);
            }
        }

        // ------------------------------------------------------------------ étage noble (dalle, antichambre, salons)

        static void BuildEtage(Transform p)
        {
            float slabY = Etage - 0.2f, t = 0.4f;
            // Dalle percée des deux trémies d'escalier.
            Box(p, "Dalle_Etage_Avant", new Vector3(0, slabY, (StairZ1 + ZFront) * 0.5f), new Vector3(X1 - X0, t, ZFront - StairZ1), mMarbreSol, true);
            Box(p, "Dalle_Etage_Fond", new Vector3(0, slabY, (ZBack + StairZ0) * 0.5f), new Vector3(X1 - X0, t, StairZ0 - ZBack), mMarbreSol, true);
            float zc = (StairZ0 + StairZ1) * 0.5f, w = StairZ1 - StairZ0;
            Box(p, "Dalle_Etage_Centre", new Vector3(0, slabY, zc), new Vector3(StairX0 * 2f, t, w), mMarbreSol, true);
            foreach (float s in new[] { -1f, 1f })
                Box(p, "Dalle_Etage_Aile", new Vector3(s * (StairX1 + X1) * 0.5f, slabY, zc), new Vector3(X1 - StairX1, t, w), mMarbreSol, true);

            // Mur des miroirs (gallery side z = -11) entre les deux salons ; parois des salons ouvertes sur l'antichambre.
            float h = Plafond - Etage, yc = Etage + h * 0.5f;
            Box(p, "Mur_Miroirs", new Vector3(0, yc, GalerieZ0 - 0.25f), new Vector3(GalerieX * 2f, h, 0.5f), mMurEtage, true);
            foreach (float s in new[] { -1f, 1f })
            {
                // Cloison salon / galerie (x = ±34) avec porte centrale 2,4 m.
                float dz0 = -7.2f, dz1 = -4.8f;
                Box(p, "Cloison_Salon", new Vector3(s * (GalerieX + 0.2f), yc, (GalerieZ0 + dz0) * 0.5f), new Vector3(0.4f, h, dz0 - GalerieZ0), mMurEtage, true);
                Box(p, "Cloison_Salon", new Vector3(s * (GalerieX + 0.2f), yc, (dz1 + ZFront) * 0.5f), new Vector3(0.4f, h, ZFront - dz1), mMurEtage, true);
                Box(p, "Cloison_Salon_Linteau", new Vector3(s * (GalerieX + 0.2f), Etage + 4f + (h - 4f) * 0.5f, (dz0 + dz1) * 0.5f), new Vector3(0.4f, h - 4f, dz1 - dz0), mMurEtage, true);
                Box(p, "Chambranle_Or", new Vector3(s * GalerieX, Etage + 4.1f, (dz0 + dz1) * 0.5f), new Vector3(0.5f, 0.2f, dz1 - dz0 + 0.4f), mOr, false);
                // Médaillon doré du salon (Louis XIV à cheval au Salon de la Guerre).
                var med = Prim(PrimitiveType.Cylinder, s > 0 ? "Medaillon_Salon_Guerre" : "Medaillon_Salon_Paix", p,
                               new Vector3(s * (X1 - 0.05f), Etage + 3.6f, -6f), new Vector3(2.6f, 0.05f, 2.6f), mOr, false);
                med.transform.localRotation = Quaternion.Euler(0, 0, 90);
                Lantern(p, new Vector3(s * 36f, Plafond - 1.2f, -6f), 9f, 1.4f);
                Lantern(p, new Vector3(s * 24f, Plafond - 1.2f, -16f), 12f, 1.4f);
            }
        }

        // ------------------------------------------------------------------ Galerie des Glaces

        static void BuildGalerieDesGlaces(Transform p)
        {
            float zc = (GalerieZ0 + ZFront) * 0.5f, depth = ZFront - GalerieZ0;
            // Parquet de Versailles (surface visuelle sur la dalle).
            Box(p, "Parquet", new Vector3(0, Etage + 0.01f, zc), new Vector3(GalerieX * 2f, 0.02f, depth), mParquet, false);

            // 17 arcades de miroirs face aux 17 fenêtres (x = -32 .. 32, pas de 4 m), pilastres de marbre rouge entre elles.
            for (int k = 0; k < 17; k++)
            {
                float x = -32f + k * 4f;
                var arc = Group($"Arcade_{k + 1:00}", p);
                arc.localPosition = new Vector3(x, Etage, GalerieZ0);
                Box(arc, "Miroir", new Vector3(0, 3.0f, 0.04f), new Vector3(2.0f, 4.6f, 0.04f), mMiroir, false);
                for (int r = 1; r < 3; r++) Box(arc, "Petit_bois", new Vector3(0, 0.7f + r * 1.53f, 0.07f), new Vector3(2.0f, 0.04f, 0.03f), mOr, false);
                Box(arc, "Petit_bois", new Vector3(0, 3.0f, 0.07f), new Vector3(0.04f, 4.6f, 0.03f), mOr, false);
                Box(arc, "Cadre_bas", new Vector3(0, 0.66f, 0.06f), new Vector3(2.2f, 0.12f, 0.1f), mOr, false);
                for (int v = 0; v < 5; v++) // cintre
                {
                    float a = Mathf.Lerp(160f, 20f, v / 4f) * Mathf.Deg2Rad;
                    var vo = Box(arc, "Cintre", new Vector3(Mathf.Cos(a) * 1.05f, 5.0f + Mathf.Sin(a) * 0.45f, 0.06f), new Vector3(0.55f, 0.1f, 0.1f), mOr, false);
                    vo.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f);
                }
                Box(arc, "Pilastre_Miroirs", new Vector3(2f, 3.3f, 0.12f), new Vector3(0.5f, 6.6f, 0.2f), mMarbreRouge, false);
                Box(arc, "Chapiteau_Or", new Vector3(2f, 6.45f, 0.16f), new Vector3(0.6f, 0.3f, 0.26f), mOr, false);
            }
            // Pilastres côté fenêtres (entre les baies de la façade, x = -34 .. 34) et corniche dorée.
            for (int k = 0; k <= 17; k++)
            {
                float x = -34f + k * 4f;
                Box(p, "Pilastre_Fenetres", new Vector3(x, Etage + 3.3f, ZFront - 0.1f), new Vector3(0.5f, 6.6f, 0.2f), mMarbreRouge, false);
            }
            foreach (float z in new[] { GalerieZ0 + 0.15f, ZFront - 0.15f })
                Box(p, "Corniche_Or", new Vector3(0, Plafond - 0.2f, z), new Vector3(GalerieX * 2f, 0.4f, 0.3f), mOr, false);

            // Voûte peinte (masquée sur la minimap) avec nervures dorées.
            Box(p, "Toit_Voute_Galerie", new Vector3(0, Plafond - 0.02f, zc), new Vector3(GalerieX * 2f, 0.04f, depth), mPlafondPeint, false);
            for (float x = -32f; x <= 32f; x += 8f)
                Box(p, "Toit_Nervure", new Vector3(x, Plafond - 0.08f, zc), new Vector3(0.25f, 0.1f, depth), mOr, false);

            // 8 lustres de cristal ; 4 portent une lumière (limite de lumières par objet en URP / WebGL).
            for (int i = 0; i < 8; i++)
            {
                float x = -28f + i * 8f;
                Chandelier(p, new Vector3(x, Plafond - 1.9f, zc), i % 2 == 0);
            }
            // Orangers en caisse et banquettes le long des fenêtres.
            for (float x = -30f; x <= 30f; x += 12f)
            {
                Box(p, "Banquette", new Vector3(x + 2f, Etage + 0.25f, ZFront - 1.1f), new Vector3(1.6f, 0.5f, 0.6f), mMarbreRouge, true);
                Box(p, "Caisse_Oranger", new Vector3(x - 2f, Etage + 0.45f, GalerieZ0 + 0.9f), new Vector3(0.9f, 0.9f, 0.9f), mOr, true);
                Prim(PrimitiveType.Sphere, "Oranger", p, new Vector3(x - 2f, Etage + 1.6f, GalerieZ0 + 0.9f), new Vector3(1.3f, 1.4f, 1.3f),
                     AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Foliage.mat") ?? mMarbreRouge, false);
            }

            // Sonde de réflexion à projection de boîte : les miroirs reflètent fenêtres, lustres et parquet.
            var probeGo = new GameObject("Reflection Probe Galerie");
            probeGo.transform.SetParent(p, false);
            probeGo.transform.localPosition = new Vector3(0, Etage + (Plafond - Etage) * 0.5f, zc);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.boxProjection = true;
            probe.size = new Vector3(GalerieX * 2f, Plafond - Etage, depth);
            probe.resolution = 256;
            probe.importance = 2;
            probe.blendDistance = 0.5f;
        }

        static void Chandelier(Transform p, Vector3 pos, bool withLight)
        {
            var t = Group("Lustre", p);
            t.localPosition = pos;
            Box(t, "Tige", new Vector3(0, 1.2f, 0), new Vector3(0.05f, 1.6f, 0.05f), mOr, false);
            Prim(PrimitiveType.Cylinder, "Couronne", t, Vector3.zero, new Vector3(1.6f, 0.04f, 1.6f), mOr, false);
            Prim(PrimitiveType.Cylinder, "Couronne_haute", t, new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.03f, 1.0f), mOr, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Prim(PrimitiveType.Sphere, "Pampille", t, new Vector3(Mathf.Cos(a) * 0.8f, -0.2f, Mathf.Sin(a) * 0.8f), Vector3.one * 0.16f, mCristal, false);
                if (i % 2 == 0)
                    Prim(PrimitiveType.Sphere, "Pampille", t, new Vector3(Mathf.Cos(a) * 0.5f, 0.35f, Mathf.Sin(a) * 0.5f), Vector3.one * 0.12f, mCristal, false);
            }
            Prim(PrimitiveType.Sphere, "Goutte", t, new Vector3(0, -0.55f, 0), new Vector3(0.3f, 0.45f, 0.3f), mCristal, false);
            if (withLight) AddLight(t, new Vector3(0, -0.3f, 0), 14f, 2.4f);
        }

        static void Lantern(Transform p, Vector3 pos, float range, float intensity)
        {
            var t = Group("Lanterne", p);
            t.localPosition = pos;
            Prim(PrimitiveType.Sphere, "Globe", t, Vector3.zero, Vector3.one * 0.45f, mCristal, false);
            AddLight(t, new Vector3(0, -0.3f, 0), range, intensity);
        }

        static void AddLight(Transform parent, Vector3 pos, float range, float intensity)
        {
            var go = new GameObject("Lumiere");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = new Color(1f, 0.86f, 0.62f);
            l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ matériaux et textures procédurales

        static void BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var parquetTex = SaveTexture("T_Parquet_Versailles", 512, ParquetPixel);
            var marbreTex = SaveTexture("T_Marbre_Damier", 512, MarblePixel);

            mParquet = MakeMat("M_Parquet", lit, Color.white, 0.55f, 0f);
            mParquet.SetTexture("_BaseMap", parquetTex);
            mParquet.SetTextureScale("_BaseMap", new Vector2(GalerieX * 2f / 2f, (ZFront - GalerieZ0) / 2f)); // 1 panneau = 2 m
            mMarbreSol = MakeMat("M_Marbre_Dallage", lit, Color.white, 0.75f, 0f);
            mMarbreSol.SetTexture("_BaseMap", marbreTex);
            mMarbreSol.SetTextureScale("_BaseMap", new Vector2(19f, 5f)); // damier de 2 m
            mMur = MakeMat("M_Mur_Interieur", lit, new Color(0.93f, 0.89f, 0.80f), 0.2f, 0f);
            mMurEtage = MakeMat("M_Mur_Etage", lit, new Color(0.88f, 0.82f, 0.70f), 0.35f, 0f);
            mMiroir = MakeMat("M_Miroir", lit, new Color(0.88f, 0.86f, 0.80f), 0.97f, 1f);
            mCristal = MakeMat("M_Cristal", lit, new Color(1f, 0.97f, 0.9f), 0.95f, 0f, new Color(1f, 0.82f, 0.5f) * 1.6f);
            mPlafondPeint = MakeMat("M_Plafond_Peint", lit, new Color(0.62f, 0.50f, 0.36f), 0.15f, 0f, new Color(0.10f, 0.07f, 0.03f));
            mPierre = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stone.mat") ?? mMur;
            mOr = Lib("M_Bronze_Dore") ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Gold.mat") ?? MakeMat("M_Or_Interieur", lit, new Color(0.9f, 0.74f, 0.3f), 0.8f, 1f);
            mMarbreRouge = Lib("M_Marbre_Rouge") ?? MakeMat("M_Marbre_Rouge_Interieur", lit, new Color(0.55f, 0.18f, 0.16f), 0.8f, 0f);
            mPlomb = Lib("M_Plomb") ?? MakeMat("M_Plomb_Interieur", lit, new Color(0.36f, 0.40f, 0.46f), 0.35f, 0.3f);
        }

        static Material Lib(string name) // bibliothèque PBR d'Alex (S2)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Rendu/{name}.mat");
            return m ? m : null;
        }

        /// <summary>Parquet « de Versailles » : panneaux carrés (cadre + croisillons en diagonale), 1 texture = 1 panneau.</summary>
        static Color ParquetPixel(float u, float v)
        {
            Color a = new Color(0.55f, 0.34f, 0.17f), b = new Color(0.66f, 0.43f, 0.22f), joint = new Color(0.32f, 0.19f, 0.09f);
            float grain = 0.5f + 0.5f * Mathf.Sin((u * 3f + v * 0.4f) * 90f + Mathf.PerlinNoise(u * 8f, v * 40f) * 6f);
            bool frame = u < 0.08f || u > 0.92f || v < 0.08f || v > 0.92f;
            float d1 = Mathf.Abs(Mathf.Repeat(u + v, 0.25f) - 0.125f), d2 = Mathf.Abs(Mathf.Repeat(u - v, 0.25f) - 0.125f);
            bool lattice = Mathf.Min(d1, d2) < 0.018f;
            Color c = frame ? Color.Lerp(a, b, grain) : (lattice ? Color.Lerp(b, a, grain) : Color.Lerp(a * 0.95f, b * 0.95f, 1f - grain));
            bool line = Mathf.Abs(u - 0.08f) < 0.004f || Mathf.Abs(u - 0.92f) < 0.004f || Mathf.Abs(v - 0.08f) < 0.004f || Mathf.Abs(v - 0.92f) < 0.004f
                        || Mathf.Abs(Mathf.Min(d1, d2) - 0.018f) < 0.003f;
            return line ? joint : c;
        }

        /// <summary>Damier de marbre blanc veiné / marbre vert sombre (2 × 2 dalles par texture).</summary>
        static Color MarblePixel(float u, float v)
        {
            bool dark = (Mathf.FloorToInt(u * 2f) + Mathf.FloorToInt(v * 2f)) % 2 == 1;
            float n = Mathf.PerlinNoise(u * 6f, v * 6f) * 2f + Mathf.PerlinNoise(u * 18f, v * 18f) * 0.6f;
            float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 4f + v * 2.5f + n) * Mathf.PI)), 18f);
            Color baseC = dark ? new Color(0.13f, 0.20f, 0.17f) : new Color(0.93f, 0.92f, 0.89f);
            Color veinC = dark ? new Color(0.55f, 0.62f, 0.56f) : new Color(0.55f, 0.53f, 0.52f);
            float joint = (Mathf.Repeat(u * 2f, 1f) < 0.008f || Mathf.Repeat(v * 2f, 1f) < 0.008f) ? 0.7f : 1f;
            return Color.Lerp(baseC, veinC, vein * 0.8f) * joint;
        }

        static Texture2D SaveTexture(string name, int size, System.Func<float, float, Color> pixel)
        {
            string path = $"{TexDir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 512;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material MakeMat(string name, Shader shader, Color color, float smoothness, float metallic, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
            => Prim(PrimitiveType.Cube, name, parent, pos, size, mat, collider);

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
