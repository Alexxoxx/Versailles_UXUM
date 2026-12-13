using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Alex : prefab du visiteur avec caméra 1re / 3e personne (V) et avatar low-poly.
    ///
    /// Menus :
    ///   Versailles UXUM/S1 Caméra/1. Créer le prefab Player_Visitor
    ///   Versailles UXUM/S1 Caméra/2. Remplacer le Player de la scène ouverte (test local, ne pas committer la scène)
    ///
    /// Hiérarchie générée :
    ///   Player_Visitor (CharacterController, SimpleFirstPersonController, PlayerCameraRig)
    ///   ├─ CameraPivot (y = 1.65 m, pitch piloté par le contrôleur)
    ///   ├─ Avatar (VisitorAvatar : jambes, justaucorps, bras, tête, tricorne)
    ///   └─ Main Camera (positionnée en coordonnées monde par le rig en LateUpdate)
    /// </summary>
    public static class PlayerVisitorBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/Player";
        public const string PrefabPath = PrefabDir + "/Player_Visitor.prefab";
        const string MatDir = "Assets/Materials/Avatar";

        [MenuItem("Versailles UXUM/S1 Caméra/1. Créer le prefab Player_Visitor")]
        public static GameObject BuildPrefab()
        {
            EnsureFolder(PrefabDir);
            EnsureFolder(MatDir);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var coat = MakeMat("M_Avatar_Coat", lit, new Color(0.18f, 0.24f, 0.46f), 0.25f);      // bleu de roi
            var trim = MakeMat("M_Avatar_Trim", lit, new Color(0.90f, 0.74f, 0.28f), 0.70f, 0.8f); // galons dorés
            var skin = MakeMat("M_Avatar_Skin", lit, new Color(0.93f, 0.78f, 0.66f), 0.30f);
            var dark = MakeMat("M_Avatar_Dark", lit, new Color(0.10f, 0.10f, 0.12f), 0.35f);
            var hose = MakeMat("M_Avatar_Hose", lit, new Color(0.92f, 0.90f, 0.86f), 0.20f);

            var root = new GameObject("Player_Visitor");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f; cc.slopeLimit = 50f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, 1.65f, 0);

            var ctrl = root.AddComponent<SimpleFirstPersonController>();
            ctrl.cameraPivot = pivot;

            // ---- Avatar low-poly (aucun collider : seul le CharacterController compte)
            var avatarGo = new GameObject("Avatar");
            avatarGo.transform.SetParent(root.transform, false);
            var avatar = avatarGo.AddComponent<VisitorAvatar>();
            var a = avatarGo.transform;

            avatar.leftLeg = Limb(a, "LeftLeg", new Vector3(-0.12f, 0.80f, 0), new Vector3(0.16f, 0.40f, 0.16f), hose, dark);
            avatar.rightLeg = Limb(a, "RightLeg", new Vector3(0.12f, 0.80f, 0), new Vector3(0.16f, 0.40f, 0.16f), hose, dark);
            Prim(PrimitiveType.Cube, "Coat", a, new Vector3(0, 1.12f, 0), new Vector3(0.52f, 0.70f, 0.30f), coat);
            Prim(PrimitiveType.Cube, "Coat_Skirt", a, new Vector3(0, 0.78f, 0), new Vector3(0.60f, 0.16f, 0.36f), coat);
            Prim(PrimitiveType.Cube, "Belt", a, new Vector3(0, 0.88f, 0), new Vector3(0.54f, 0.05f, 0.32f), trim);
            Prim(PrimitiveType.Cube, "Lapel", a, new Vector3(0, 1.20f, 0.155f), new Vector3(0.10f, 0.50f, 0.02f), trim);
            avatar.leftArm = Limb(a, "LeftArm", new Vector3(-0.33f, 1.42f, 0), new Vector3(0.13f, 0.32f, 0.13f), coat, skin);
            avatar.rightArm = Limb(a, "RightArm", new Vector3(0.33f, 1.42f, 0), new Vector3(0.13f, 0.32f, 0.13f), coat, skin);
            Prim(PrimitiveType.Sphere, "Head", a, new Vector3(0, 1.64f, 0), new Vector3(0.26f, 0.30f, 0.26f), skin);
            Prim(PrimitiveType.Cylinder, "Hat_Brim", a, new Vector3(0, 1.80f, 0), new Vector3(0.42f, 0.02f, 0.42f), dark);
            Prim(PrimitiveType.Cylinder, "Hat_Crown", a, new Vector3(0, 1.86f, 0), new Vector3(0.24f, 0.06f, 0.24f), dark);
            Prim(PrimitiveType.Cube, "Hat_Trim", a, new Vector3(0, 1.82f, 0.19f), new Vector3(0.20f, 0.03f, 0.03f), trim);

            // ---- Caméra
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = pivot.localPosition;
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            camGo.AddComponent<AudioListener>();

            var rig = root.AddComponent<PlayerCameraRig>();
            rig.cameraPivot = pivot;
            rig.viewCamera = cam;
            rig.avatar = avatar;
            rig.collisionMask = ~(1 << 2); // tout sauf "Ignore Raycast"

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S1 Caméra] Prefab créé : " + PrefabPath);
            return prefab;
        }

        [MenuItem("Versailles UXUM/S1 Caméra/2. Remplacer le Player de la scène ouverte")]
        public static void ReplaceScenePlayer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab = BuildPrefab();
            var old = GameObject.Find("Player");
            Vector3 pos = old ? old.transform.position : new Vector3(0, 0.1f, -14f);
            Quaternion rot = old ? old.transform.rotation : Quaternion.identity;
            if (old) Undo.DestroyObjectImmediate(old);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "Player";
            inst.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(inst, "Replace Player");
            EditorSceneManager.MarkSceneDirty(inst.scene);
            Selection.activeGameObject = inst;
            Debug.Log("[Versailles_UXUM][S1 Caméra] Player remplacé par Player_Visitor. " +
                      "Rappel : la scène est assemblée par l'intégrateur, ne la committez pas.");
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Membre articulé : pivot à l'épaule / hanche, segment + extrémité (main / chaussure).</summary>
        static Transform Limb(Transform parent, string name, Vector3 joint, Vector3 size, Material mat, Material tip)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = joint;
            float len = size.y * 2f;
            Prim(PrimitiveType.Capsule, name + "_Segment", pivot, new Vector3(0, -len * 0.5f, 0), size, mat);
            Prim(PrimitiveType.Cube, name + "_Tip", pivot, new Vector3(0, -len + 0.02f, 0.02f),
                 new Vector3(size.x * 1.05f, 0.09f, size.z * 1.4f), tip);
            return pivot;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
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

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
