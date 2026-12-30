using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Enzo : travées modulaires de la façade Ouest (côté jardins) du Château, URP Lit.
    /// Menu : Versailles UXUM/S1 HUD & Façade/3. Construire les travées + la façade Ouest
    ///
    /// Une travée = 4 m de large, parement à z = 0 tourné vers +Z (les jardins), épaisseur 1 m vers -Z.
    ///   y  0.0 ..  6.0  rez-de-chaussée à refends (Galerie Basse), baie cintrée
    ///   y  6.0 ..  6.4  bandeau
    ///   y  6.4 .. 13.0  étage noble (Galerie des Glaces), haute fenêtre cintrée, pilastres
    ///   y 13.0 .. 13.8  entablement
    ///   y 13.8 .. 17.0  attique, petite fenêtre
    ///   y 17.0 .. 18.3  corniche + balustrade de toit avec pots-à-feu dorés
    ///
    /// Façade assemblée (prefab de zone) : corps central x -38 .. 38 (19 travées), 3 portes au centre.
    /// S3 (Alex) : portes ouvertes vers la Galerie Basse, vitrages transparents (avec collider), volume plein et toit
    /// retirés : l'intérieur est fourni par Assets/Prefabs/Interieur/Chateau_Interieur.prefab (InterieurChateauBuilder).
    /// </summary>
    public static class FacadeOuestBuilder
    {
        public const string KitDir = "Assets/Prefabs/Chateau";
        public const string MatDir = "Assets/Materials/Chateau";
        public const string FacadePath = KitDir + "/Facade_Ouest.prefab";

        public const float BayWidth = 4f;
        public const int Bays = 19;

        static Material matFacade, matFacadeDark, matGlass, matGold;

        [MenuItem("Versailles UXUM/S1 HUD & Façade/3. Construire les travées + la façade Ouest")]
        public static void BuildAll()
        {
            HudPrefabBuilder.EnsureFolder(KitDir);
            HudPrefabBuilder.EnsureFolder(MatDir);
            BuildMaterials();

            var window = SavePrefab(BuildBay("Facade_Bay_Window_4m", door: false));
            var doorBay = SavePrefab(BuildBay("Facade_Bay_Door_4m", door: true));
            var corner = SavePrefab(BuildCorner());

            var root = new GameObject("Facade_Ouest");
            float x0 = -(Bays - 1) * BayWidth * 0.5f;
            for (int i = 0; i < Bays; i++)
            {
                float x = x0 + i * BayWidth;
                bool isDoor = Mathf.Abs(x) < BayWidth * 1.5f; // 3 travées centrales
                Place(isDoor ? doorBay : window, new Vector3(x, 0, 0), root.transform).name = $"Travee_{i:00}{(isDoor ? "_Porte" : "")}";
            }
            float half = Bays * BayWidth * 0.5f;
            Place(corner, new Vector3(-half, 0, 0), root.transform);
            Place(corner, new Vector3(half, 0, 0), root.transform);

            // S3 : plus de volume plein derrière la façade — l'intérieur visitable (Chateau_Interieur) prend le relais.

            PrefabUtility.SaveAsPrefabAsset(root, FacadePath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S1 Façade] Travées + façade Ouest construites dans " + KitDir);
        }

        // ------------------------------------------------------------------ travées

        static GameObject BuildBay(string name, bool door)
        {
            var root = new GameObject(name);
            var t = root.transform;
            const float T = 1f;          // épaisseur du mur
            const float hw = BayWidth * 0.5f;

            // ---- Rez-de-chaussée à refends (0 .. 6)
            float ox = door ? 1.3f : 1.1f;        // demi-largeur de l'ouverture
            float sill = door ? 0f : 0.9f;
            const float lintel = 4.6f;
            Wall(t, -hw, -ox, 0, 6f, T);
            Wall(t, ox, hw, 0, 6f, T);
            if (sill > 0) Wall(t, -ox, ox, 0, sill, T);
            Wall(t, -ox, ox, lintel, 6f, T);
            for (float y = 0.6f; y < 6f; y += 0.6f) // refends (joints horizontaux en saillie)
            {
                Box(t, "Refend_L", new Vector3((-hw - ox) * 0.5f, y, 0.04f), new Vector3(hw - ox, 0.08f, 0.08f), matFacadeDark, false);
                Box(t, "Refend_R", new Vector3((hw + ox) * 0.5f, y, 0.04f), new Vector3(hw - ox, 0.08f, 0.08f), matFacadeDark, false);
            }
            Arch(t, ox, lintel, 0.04f);
            Box(t, "Agrafe_RdC", new Vector3(0, lintel + 0.35f, 0.08f), new Vector3(0.3f, 0.5f, 0.16f), matGold, false);
            if (door)
            {
                // S3 : portes ouvertes — deux vantaux vitrés rabattus contre l'embrasure, passage libre de 2,6 m.
                foreach (float s in new[] { -1f, 1f })
                    Glass(Box(t, "Vantail_ouvert", new Vector3(s * (ox - 0.06f), lintel * 0.5f, -0.35f - ox * 0.5f), new Vector3(0.08f, lintel, ox), matGlass, false));
            }
            else
                Glass(Box(t, "Vitrage_RdC", new Vector3(0, (sill + lintel) * 0.5f, -0.35f), new Vector3(ox * 2f, lintel - sill, 0.06f), matGlass, true));

            // ---- Bandeau (6 .. 6.4)
            Box(t, "Bandeau", new Vector3(0, 6.2f, -T * 0.5f + 0.08f), new Vector3(BayWidth, 0.4f, T + 0.16f), matFacadeDark, false);

            // ---- Étage noble (6.4 .. 13)
            const float wx = 1.0f, wy0 = 7.0f, wy1 = 12.0f;
            Wall(t, -hw, -wx, 6.4f, 13f, T);
            Wall(t, wx, hw, 6.4f, 13f, T);
            Wall(t, -wx, wx, 6.4f, wy0, T);
            Wall(t, -wx, wx, wy1, 13f, T);
            Arch(t, wx, wy1, 0.04f);
            Glass(Box(t, "Vitrage_Etage", new Vector3(0, (wy0 + wy1) * 0.5f, -0.35f), new Vector3(wx * 2f, wy1 - wy0, 0.06f), matGlass, true));
            Box(t, "Agrafe_Etage", new Vector3(0, wy1 + 0.35f, 0.08f), new Vector3(0.3f, 0.5f, 0.16f), matGold, false);
            Box(t, "Balconnet", new Vector3(0, wy0 + 0.45f, 0.12f), new Vector3(wx * 2f + 0.2f, 0.9f, 0.08f), matGold, false);
            foreach (float s in new[] { -1f, 1f }) // demi-pilastres (deux travées voisines forment un pilastre complet)
                Box(t, "Pilastre", new Vector3(s * (hw - 0.15f), 9.7f, 0.08f), new Vector3(0.3f, 6.6f, 0.16f), matFacade, false);

            // ---- Entablement (13 .. 13.8)
            Box(t, "Entablement", new Vector3(0, 13.4f, -T * 0.5f + 0.1f), new Vector3(BayWidth, 0.8f, T + 0.2f), matFacadeDark, false);

            // ---- Attique (13.8 .. 17)
            const float ax = 0.7f, ay0 = 14.4f, ay1 = 16.2f;
            Wall(t, -hw, -ax, 13.8f, 17f, T);
            Wall(t, ax, hw, 13.8f, 17f, T);
            Wall(t, -ax, ax, 13.8f, ay0, T);
            Wall(t, -ax, ax, ay1, 17f, T);
            Glass(Box(t, "Vitrage_Attique", new Vector3(0, (ay0 + ay1) * 0.5f, -0.35f), new Vector3(ax * 2f, ay1 - ay0, 0.06f), matGlass, true));

            // ---- Corniche + balustrade de toit + pot-à-feu
            Box(t, "Corniche", new Vector3(0, 17.15f, -T * 0.5f + 0.15f), new Vector3(BayWidth, 0.3f, T + 0.3f), matFacadeDark, false);
            Box(t, "Balustrade_Socle", new Vector3(0, 17.38f, -0.3f), new Vector3(BayWidth, 0.16f, 0.4f), matFacade, false);
            Box(t, "Balustrade_Main", new Vector3(0, 18.2f, -0.3f), new Vector3(BayWidth, 0.12f, 0.44f), matFacade, false);
            for (int i = 0; i < 8; i++)
                Prim(PrimitiveType.Cylinder, "Balustre", t, new Vector3(-hw + 0.25f + i * 0.5f, 17.8f, -0.3f), new Vector3(0.14f, 0.32f, 0.14f), matFacade, false);
            Prim(PrimitiveType.Sphere, "PotAFeu", t, new Vector3(0, 18.65f, -0.3f), new Vector3(0.5f, 0.6f, 0.5f), matFacade, false);
            Prim(PrimitiveType.Sphere, "Flamme", t, new Vector3(0, 19.05f, -0.3f), new Vector3(0.22f, 0.32f, 0.22f), matGold, false);

            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return root;
        }

        static GameObject BuildCorner()
        {
            var root = new GameObject("Facade_Corner");
            Box(root.transform, "Chaine_angle", new Vector3(0, 8.5f, -0.4f), new Vector3(0.8f, 17f, 1.2f), matFacade, true);
            Box(root.transform, "Chapiteau", new Vector3(0, 17.15f, -0.35f), new Vector3(1f, 0.3f, 1.4f), matFacadeDark, false);
            return root;
        }

        // ------------------------------------------------------------------ helpers géométrie

        /// <summary>Pan de mur plein entre x0..x1 et y0..y1, parement à z = 0, épaisseur vers -Z.</summary>
        static void Wall(Transform parent, float x0, float x1, float y0, float y1, float thickness)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
            Box(parent, "Mur", new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, -thickness * 0.5f),
                new Vector3(x1 - x0, y1 - y0, thickness), matFacade, true);
        }

        /// <summary>Archivolte low-poly : 5 voussoirs autour du haut de l'ouverture.</summary>
        static void Arch(Transform parent, float halfWidth, float springY, float z)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(160f, 20f, i / 4f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * halfWidth, springY - 0.35f + Mathf.Sin(a) * 0.45f, z);
                var v = Prim(PrimitiveType.Cube, "Voussoir", parent, p, new Vector3(0.5f, 0.22f, 0.1f), matFacadeDark, false);
                v.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f);
            }
        }

        /// <summary>S3 : un vitrage laisse passer la lumière du soleil dans la Galerie des Glaces (pas d'ombre portée).</summary>
        static void Glass(GameObject go) => go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
        {
            return Prim(PrimitiveType.Cube, name, parent, pos, size, mat, collider);
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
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

        static GameObject SavePrefab(GameObject root)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{KitDir}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Place(GameObject prefab, Vector3 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            return go;
        }

        // ------------------------------------------------------------------ matériaux

        static void BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            matFacade = MakeMat("M_Facade", lit, new Color(0.89f, 0.81f, 0.66f), 0.12f);
            matFacadeDark = MakeMat("M_FacadeDark", lit, new Color(0.80f, 0.72f, 0.58f), 0.10f);
            matGlass = MakeMat("M_Window", lit, new Color(0.20f, 0.28f, 0.38f), 0.92f, 0.2f);
            MakeTransparent(matGlass, 0.28f);
            MakeMat("M_RoofLead", lit, new Color(0.36f, 0.40f, 0.46f), 0.35f, 0.3f);
            var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Gold.mat");
            matGold = gold ? gold : MakeMat("M_Gold_Chateau", lit, new Color(0.90f, 0.74f, 0.28f), 0.78f, 0.72f);
        }

        /// <summary>S3 : URP Lit en mode Transparent (alpha) pour voir l'intérieur du Château à travers les fenêtres.</summary>
        static void MakeTransparent(Material mat, float alpha)
        {
            var c = mat.GetColor("_BaseColor"); c.a = alpha;
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
        }

        static Material MakeMat(string name, Shader shader, Color color, float smoothness, float metallic = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
