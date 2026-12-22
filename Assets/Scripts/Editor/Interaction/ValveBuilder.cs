using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S2 — Enzo : verbe ACTIVATE — prefab de la vanne de fontainier et placement automatique.
    ///
    /// Menus :
    ///   Versailles UXUM/S2 Interaction/1. Créer le prefab Vanne_Fontainier
    ///   Versailles UXUM/S2 Interaction/2. Placer les vannes des fontaines de la scène ouverte
    ///   Versailles UXUM/S2 Interaction/3. Ouvrir une scène de test ACTIVATE (non sauvegardée)
    ///
    /// Vanne : regard en pierre, volant en fer forgé (tourne), marqueur doré flottant, icône de minimap
    /// (orange = sèche, bleue = active), collider pour la visée, surbrillance dorée quand elle est visée.
    /// </summary>
    public static class ValveBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/Interaction";
        public const string PrefabPath = PrefabDir + "/Vanne_Fontainier.prefab";
        const string MatDir = "Assets/Materials/Interaction";

        [MenuItem("Versailles UXUM/S2 Interaction/1. Créer le prefab Vanne_Fontainier")]
        public static GameObject BuildPrefab()
        {
            HudPrefabBuilder.EnsureFolder(PrefabDir);
            HudPrefabBuilder.EnsureFolder(MatDir);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var stone = Load("Assets/Materials/M_Stone.mat") ?? MakeMat("M_Vanne_Pierre", lit, new Color(0.8f, 0.76f, 0.68f), 0.25f, 0f);
            var iron = Load("Assets/Materials/Rendu/M_Fer_Forge.mat") ?? MakeMat("M_Vanne_Fer", lit, new Color(0.12f, 0.13f, 0.15f), 0.45f, 0.85f);
            var marker = MakeMat("M_Marqueur_Dore", lit, new Color(1f, 0.78f, 0.3f), 0.8f, 0.6f, emission: new Color(1f, 0.6f, 0.15f));
            var highlight = MakeMat("M_Surbrillance", lit, new Color(1f, 0.85f, 0.45f), 0.7f, 0.3f, emission: new Color(0.9f, 0.6f, 0.15f));
            var icon = MakeMat("M_Icone_Minimap", unlit, FountainValve.DryColor, 0f, 0f);

            var root = new GameObject("Vanne_Fontainier");
            var regard = Prim(PrimitiveType.Cube, "Regard", root.transform, new Vector3(0, 0.35f, 0), new Vector3(1.1f, 0.7f, 1.1f), stone);
            var cap = Prim(PrimitiveType.Cube, "Couvercle", root.transform, new Vector3(0, 0.74f, 0), new Vector3(1.2f, 0.08f, 1.2f), stone);
            var post = Prim(PrimitiveType.Cylinder, "Tige", root.transform, new Vector3(0, 1.0f, 0), new Vector3(0.12f, 0.25f, 0.12f), iron);

            var wheel = new GameObject("Volant").transform;
            wheel.SetParent(root.transform, false);
            wheel.localPosition = new Vector3(0, 1.28f, 0);
            var rim = Prim(PrimitiveType.Cylinder, "Jante", wheel, Vector3.zero, new Vector3(0.75f, 0.03f, 0.75f), iron);
            var hub = Prim(PrimitiveType.Cylinder, "Moyeu", wheel, Vector3.zero, new Vector3(0.16f, 0.06f, 0.16f), iron);
            var spokes = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var s = Prim(PrimitiveType.Cube, "Rayon_" + i, wheel, Vector3.zero, new Vector3(0.7f, 0.04f, 0.05f), iron);
                s.transform.localRotation = Quaternion.Euler(0, i * 45f, 0);
                spokes[i] = s;
            }

            var markerGo = new GameObject("Marqueur");
            markerGo.transform.SetParent(root.transform, false);
            markerGo.transform.localPosition = new Vector3(0, 2.4f, 0);
            markerGo.AddComponent<MarkerBob>();
            var diamond = Prim(PrimitiveType.Cube, "Losange", markerGo.transform, Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), marker);
            diamond.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            diamond.shadowCastingMode = ShadowCastingMode.Off;

            var iconGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            iconGo.name = "Icone_Minimap";
            Object.DestroyImmediate(iconGo.GetComponent<Collider>());
            iconGo.transform.SetParent(root.transform, false);
            iconGo.transform.localPosition = new Vector3(0, 30f, 0);
            iconGo.transform.localScale = new Vector3(3.2f, 0.05f, 3.2f);
            var iconR = iconGo.GetComponent<MeshRenderer>();
            iconR.sharedMaterial = icon;
            iconGo.AddComponent<MinimapIcon>();

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.75f, 0);
            col.size = new Vector3(1.3f, 1.5f, 1.3f);

            var valve = root.AddComponent<FountainValve>();
            valve.displayName = "Vanne";
            valve.wheel = wheel;
            valve.marker = diamond;
            valve.minimapIcon = iconR;
            valve.highlightMaterial = highlight;
            var hl = new System.Collections.Generic.List<Renderer> { regard, cap, post, rim, hub };
            hl.AddRange(spokes);
            valve.highlightRenderers = hl.ToArray();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S2 Interaction] Prefab créé : " + PrefabPath);
            return prefab;
        }

        [MenuItem("Versailles UXUM/S2 Interaction/3. Ouvrir une scène de test ACTIVATE (non sauvegardée)")]
        public static void OpenTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) BuildPrefab();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam) Object.DestroyImmediate(cam);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Sol";
            ground.transform.position = new Vector3(0, -0.25f, 10);
            ground.transform.localScale = new Vector3(40, 0.5f, 40);

            // Deux fontaines de test (jets simples) — dans le jeu, ce sont les FountainSlot des kits d'Arthur.
            for (int i = 0; i < 2; i++)
            {
                var f = new GameObject($"Fontaine test {i + 1}");
                f.transform.position = new Vector3(i == 0 ? -6 : 6, 0, 14);
                var jet = new GameObject("Jet").AddComponent<ParticleSystem>();
                jet.transform.SetParent(f.transform, false);
                jet.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var main = jet.main; main.startSpeed = 9f; main.gravityModifier = 1f; main.playOnAwake = false;
                var slot = f.AddComponent<FountainSlot>();
                slot.index = i + 1;
                slot.displayName = $"Fontaine test {i + 1}";
                slot.jets = new[] { jet };
                var anchor = new GameObject("ValveAnchor").transform;
                anchor.SetParent(f.transform, false);
                anchor.localPosition = new Vector3(0, 0, -4);
            }

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player_Visitor.prefab");
            if (playerPrefab)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                p.name = "Player";
                p.transform.position = new Vector3(0, 0.1f, 0);
            }
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabBuilder.PrefabPath);
            if (hud) PrefabUtility.InstantiatePrefab(hud);
            ValvePlacer.PlaceValvesInOpenScene();
            Debug.Log("[Versailles_UXUM][S2 Interaction] Scène de test prête : Play, visez une vanne (marqueur doré), E ou clic.");
        }

        // ------------------------------------------------------------------ helpers

        static Material Load(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            return m ? m : null;
        }

        static Material MakeMat(string name, Shader shader, Color color, float smoothness, float metallic, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Renderer Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }
    }

    /// <summary>Pose une vanne devant chaque FountainSlot de la scène ouverte (appelé aussi par l'intégration).</summary>
    public static class ValvePlacer
    {
        [MenuItem("Versailles UXUM/S2 Interaction/2. Placer les vannes des fontaines de la scène ouverte")]
        public static void PlaceValvesInOpenScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ValveBuilder.PrefabPath);
            if (!prefab) prefab = ValveBuilder.BuildPrefab();

            foreach (var old in Object.FindObjectsByType<FountainValve>())
                Undo.DestroyObjectImmediate(old.gameObject);

            var parent = GameObject.Find("Vannes des fontainiers") ?? new GameObject("Vannes des fontainiers");
            int n = 0;
            foreach (var slot in Object.FindObjectsByType<FountainSlot>())
            {
                var anchor = slot.transform.Find("ValveAnchor");
                Vector3 pos = anchor ? anchor.position : slot.transform.position + Vector3.back * 4f;
                Quaternion rot = anchor ? anchor.rotation : Quaternion.identity;

                var v = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.scene);
                v.transform.SetParent(parent.transform, true);
                v.transform.SetPositionAndRotation(pos, rot);
                v.name = $"Vanne {slot.index:00} - {slot.displayName}";
                var valve = v.GetComponent<FountainValve>();
                valve.fountain = slot;
                valve.displayName = "Vanne — " + slot.displayName;
                Undo.RegisterCreatedObjectUndo(v, "Place valve");
                n++;
            }
            if (parent.scene.IsValid()) EditorSceneManager.MarkSceneDirty(parent.scene);
            Debug.Log($"[Versailles_UXUM][S2 Interaction] {n} vanne(s) placée(s).");
        }
    }
}
