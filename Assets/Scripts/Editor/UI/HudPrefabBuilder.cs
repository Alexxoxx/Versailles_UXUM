using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Enzo : prefab du HUD (HudController + caméra de minimap).
    /// Menus :
    ///   Versailles UXUM/S1 HUD & Façade/1. Créer le prefab HUD
    ///   Versailles UXUM/S1 HUD & Façade/2. Ajouter HUD + zone d'exemple à la scène ouverte (test local, ne pas committer la scène)
    /// </summary>
    public static class HudPrefabBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/UI";
        public const string PrefabPath = PrefabDir + "/HUD.prefab";

        [MenuItem("Versailles UXUM/S1 HUD & Façade/1. Créer le prefab HUD")]
        public static GameObject BuildPrefab()
        {
            EnsureFolder(PrefabDir);
            var root = new GameObject("HUD");
            var hud = root.AddComponent<HudController>();

            var camGo = new GameObject("Minimap Camera");
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 45f;
            cam.depth = -10;
            hud.minimapCamera = camGo.AddComponent<MinimapCamera>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Versailles_UXUM][S1 HUD] Prefab créé : " + PrefabPath);
            return prefab;
        }

        [MenuItem("Versailles UXUM/S1 HUD & Façade/2. Ajouter HUD + zone d'exemple à la scène ouverte")]
        public static void AddToOpenScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab = BuildPrefab();

            if (!Object.FindAnyObjectByType<HudController>())
            {
                var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(hud, "Add HUD");
            }

            // Zone d'exemple couvrant l'esplanade v0.1 (40 x 40 m) — les vraies zones arrivent en S3.
            var zoneGo = new GameObject("Zone - Esplanade de départ");
            var box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, 3f, 0);
            box.size = new Vector3(40f, 10f, 40f);
            var zone = zoneGo.AddComponent<AreaZone>();
            zone.areaName = "Esplanade de départ";
            zone.description = "Point de rendez-vous des visiteurs. Avancez vers l'ouest pour rejoindre la Terrasse du Château et le Parterre d'Eau.";
            Undo.RegisterCreatedObjectUndo(zoneGo, "Add sample AreaZone");

            EditorSceneManager.MarkSceneDirty(zoneGo.scene);
            Debug.Log("[Versailles_UXUM][S1 HUD] HUD + zone d'exemple ajoutés. Rappel : ne committez pas la scène (assemblée par l'intégrateur).");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
