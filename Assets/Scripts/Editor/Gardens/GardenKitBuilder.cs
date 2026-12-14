using UnityEditor;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Arthur : kit modulaire sol / margelles / balustrades / murs / escaliers sur grille de 2 m (URP Lit).
    /// Menu : Versailles UXUM/S1 Jardins/1. Construire le kit modulaire
    ///
    /// Conventions (partagées par tout le trio) :
    ///   1 unité = 1 m · +Z = ouest (vers le Grand Canal) · +X = nord · façade du Château sur z = 0
    ///   terrasse haute y = 0 · niveau de Latone y = -6
    ///   Pivot des pièces : centre de la face inférieure (sols : centre de la face supérieure).
    /// </summary>
    public static class GardenKitBuilder
    {
        public const string KitDir = "Assets/Prefabs/Kit";
        public const string MatDir = "Assets/Materials/Kit";
        public const float Grid = 2f;

        public static Material MatGravel, MatPaving, MatLawn, MatStone, MatStoneDark, MatWater, MatPoolBed, MatGold, MatFoliage, MatJet;

        [MenuItem("Versailles UXUM/S1 Jardins/1. Construire le kit modulaire")]
        public static void BuildKit()
        {
            EnsureFolder(KitDir);
            EnsureFolder(MatDir);
            BuildMaterials();

            // ---- Sols 10 x 10 m (5 x 5 cases de la grille)
            Floor("Floor_Paving_10x10", MatPaving);
            Floor("Floor_Gravel_10x10", MatGravel);
            Floor("Floor_Lawn_10x10", MatLawn);

            // ---- Eau : dalle 1 x 1 m à mettre à l'échelle du bassin (pas de collider)
            Save(Piece("Water_1x1", root =>
            {
                Part(PrimitiveType.Cube, "Bed", root, new Vector3(0, -0.28f, 0), new Vector3(1, 0.04f, 1), MatPoolBed, false);
                Part(PrimitiveType.Cube, "Surface", root, new Vector3(0, -0.02f, 0), new Vector3(1, 0.04f, 1), MatWater, false);
            }));

            // ---- Margelles de bassin (longueur 2 m sur X, intérieur du bassin vers +Z)
            Save(Piece("PoolRim_2m", root =>
            {
                Part(PrimitiveType.Cube, "Wall", root, new Vector3(0, 0.22f, 0), new Vector3(2f, 0.44f, 0.5f), MatStone);
                Part(PrimitiveType.Cube, "Coping", root, new Vector3(0, 0.48f, 0), new Vector3(2f, 0.08f, 0.66f), MatStoneDark, false);
            }));
            Save(Piece("PoolRim_Corner", root =>
            {
                Part(PrimitiveType.Cube, "Block", root, new Vector3(0, 0.25f, 0), new Vector3(0.66f, 0.5f, 0.66f), MatStone);
                Part(PrimitiveType.Cube, "Cap", root, new Vector3(0, 0.54f, 0), new Vector3(0.74f, 0.08f, 0.74f), MatStoneDark, false);
            }));

            // ---- Balustrade 2 m (le "mur à claire-voie" extérieur) + pilastre
            Save(Piece("Balustrade_2m", root =>
            {
                Part(PrimitiveType.Cube, "Plinth", root, new Vector3(0, 0.08f, 0), new Vector3(2f, 0.16f, 0.42f), MatStone, false);
                Part(PrimitiveType.Cube, "Rail", root, new Vector3(0, 0.98f, 0), new Vector3(2f, 0.12f, 0.46f), MatStone, false);
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.8f + i * 0.4f;
                    Part(PrimitiveType.Cylinder, "Baluster_" + i, root, new Vector3(x, 0.54f, 0), new Vector3(0.16f, 0.38f, 0.16f), MatStone, false);
                    Part(PrimitiveType.Sphere, "Baluster_Belly_" + i, root, new Vector3(x, 0.42f, 0), new Vector3(0.22f, 0.26f, 0.22f), MatStone, false);
                }
                AddBox(root, new Vector3(0, 0.52f, 0), new Vector3(2f, 1.04f, 0.46f));
            }));
            Save(Piece("Balustrade_Post", root =>
            {
                Part(PrimitiveType.Cube, "Post", root, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 1.1f, 0.5f), MatStone);
                Part(PrimitiveType.Cube, "Cap", root, new Vector3(0, 1.14f, 0), new Vector3(0.6f, 0.08f, 0.6f), MatStoneDark, false);
            }));

            // ---- Mur de soutènement 2 m (hauteur 6 m : terrasse -> Latone), parement vers +Z
            Save(Piece("Wall_Retaining_2m", root =>
            {
                Part(PrimitiveType.Cube, "Wall", root, new Vector3(0, 3f, 0), new Vector3(2f, 6f, 1f), MatStone);
                Part(PrimitiveType.Cube, "Band", root, new Vector3(0, 5.6f, 0.06f), new Vector3(2f, 0.2f, 1.04f), MatStoneDark, false);
                Part(PrimitiveType.Cube, "Base", root, new Vector3(0, 0.25f, 0.08f), new Vector3(2f, 0.5f, 1.12f), MatStoneDark, false);
            }));

            // ---- Volée d'escalier 2 m de large : 20 marches de 0,30 m, giron 0,90 m, de y = 0 (z = 0) à y = -6 (z = 18).
            //      Marches visuelles sans collider + rampe invisible pour une marche fluide du CharacterController.
            Save(Piece("Stair_Flight_2m", root =>
            {
                const int steps = 20; const float rise = 0.30f, tread = 0.90f;
                for (int i = 0; i < steps; i++)
                {
                    float top = -(i + 1) * rise;
                    float h = 6f + top; // marche pleine jusqu'au niveau bas
                    Part(PrimitiveType.Cube, "Step_" + i, root,
                         new Vector3(0, -6f + h * 0.5f, i * tread + tread * 0.5f), new Vector3(2f, Mathf.Max(h, 0.05f), tread),
                         i % 2 == 0 ? MatStone : MatStoneDark, false);
                }
                var ramp = new GameObject("Ramp_Collider");
                ramp.transform.SetParent(root.transform, false);
                float len = Mathf.Sqrt(18f * 18f + 6f * 6f);
                ramp.transform.localPosition = new Vector3(0, -3f - 0.12f, 9f);
                ramp.transform.localRotation = Quaternion.Euler(Mathf.Atan2(6f, 18f) * Mathf.Rad2Deg, 0, 0);
                ramp.AddComponent<BoxCollider>().size = new Vector3(2f, 0.2f, len);
            }));

            // ---- Vase Médicis (tête d'escalier)
            Save(Piece("Vase_Urn", root =>
            {
                Part(PrimitiveType.Cube, "Pedestal", root, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), MatStone);
                Part(PrimitiveType.Cylinder, "Foot", root, new Vector3(0, 1.0f, 0), new Vector3(0.28f, 0.1f, 0.28f), MatStoneDark, false);
                Part(PrimitiveType.Sphere, "Body", root, new Vector3(0, 1.35f, 0), new Vector3(0.62f, 0.55f, 0.62f), MatStone, false);
                Part(PrimitiveType.Cylinder, "Lip", root, new Vector3(0, 1.62f, 0), new Vector3(0.56f, 0.04f, 0.56f), MatStoneDark, false);
                Part(PrimitiveType.Sphere, "Flame", root, new Vector3(0, 1.74f, 0), new Vector3(0.16f, 0.22f, 0.16f), MatGold, false);
            }));

            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S1 Jardins] Kit modulaire construit dans " + KitDir);
        }

        // ------------------------------------------------------------------ matériaux

        public static void BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            // On réutilise les matériaux v0.1 (Assets/Materials) s'ils existent, sinon on les crée dans le dossier du kit.
            MatGravel = Existing("Assets/Materials/M_Gravel.mat") ?? MakeMat("M_Gravel_Kit", lit, new Color(0.76f, 0.70f, 0.56f), 0.12f);
            MatStone = Existing("Assets/Materials/M_Stone.mat") ?? MakeMat("M_Stone_Kit", lit, new Color(0.86f, 0.82f, 0.74f), 0.18f);
            MatWater = Existing("Assets/Materials/M_Water.mat") ?? MakeMat("M_Water_Kit", lit, new Color(0.24f, 0.56f, 0.70f), 0.92f);
            MatGold = Existing("Assets/Materials/M_Gold.mat") ?? MakeMat("M_Gold_Kit", lit, new Color(0.90f, 0.74f, 0.28f), 0.78f, 0.72f);
            MatFoliage = Existing("Assets/Materials/M_Foliage.mat") ?? MakeMat("M_Foliage_Kit", lit, new Color(0.22f, 0.44f, 0.22f), 0.10f);
            MatPaving = MakeMat("M_Paving", lit, new Color(0.81f, 0.78f, 0.71f), 0.22f);
            MatLawn = MakeMat("M_Lawn", lit, new Color(0.39f, 0.62f, 0.25f), 0.08f);
            MatStoneDark = MakeMat("M_StoneDark", lit, new Color(0.72f, 0.66f, 0.56f), 0.15f);
            MatPoolBed = MakeMat("M_PoolBed", lit, new Color(0.14f, 0.27f, 0.33f), 0.10f);
            // Gouttes des jets : shader particules URP (un ParticleSystem ajouté par script n'a pas de matériau URP par défaut).
            var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            MatJet = MakeMat("M_WaterJet", particles ? particles : lit, new Color(0.86f, 0.95f, 1f), 0.5f);
        }

        static Material Existing(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            return m ? m : null; // vrai null pour que l'opérateur ?? fonctionne
        }

        public static Material MakeMat(string name, Shader shader, Color color, float smoothness, float metallic = 0f)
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

        // ------------------------------------------------------------------ helpers de construction

        static void Floor(string name, Material mat)
        {
            Save(Piece(name, root =>
            {
                // face supérieure à y = 0, 0,5 m d'épaisseur, collider unique
                Part(PrimitiveType.Cube, "Slab", root, new Vector3(0, -0.25f, 0), new Vector3(10f, 0.5f, 10f), mat);
            }), staticBatching: true);
        }

        static GameObject Piece(string name, System.Action<GameObject> build)
        {
            var root = new GameObject(name);
            build(root);
            return root;
        }

        static void Save(GameObject root, bool staticBatching = true)
        {
            if (staticBatching)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            PrefabUtility.SaveAsPrefabAsset(root, $"{KitDir}/{root.name}.prefab");
            Object.DestroyImmediate(root);
        }

        public static GameObject Part(PrimitiveType type, string name, GameObject parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center; box.size = size;
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{KitDir}/{name}.prefab");

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
