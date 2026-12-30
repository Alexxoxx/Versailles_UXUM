using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// Intégration de fin de semaine (jalons v0.2 → v1.0) : reconstruit tous les prefabs disponibles puis assemble
    /// la scène principale Assets/Scenes/Versailles_Domaine.unity (seule scène modifiée, par l'intégrateur uniquement).
    ///
    /// Menu : Versailles UXUM/Intégration/1. Assembler la scène Versailles_Domaine (2. pour tout reconstruire avant)
    /// Batch : -executeMethod VersaillesUXUM.EditorTools.DomaineAssembler.AssembleBatch
    ///
    /// Le même fichier sert pour toutes les semaines : les générateurs des semaines suivantes sont appelés par réflexion
    /// (aucune dépendance de compilation) et les prefabs absents sont simplement ignorés.
    /// </summary>
    public static class DomaineAssembler
    {
        public const string ScenePath = "Assets/Scenes/Versailles_Domaine.unity";
        public static readonly Vector3 Spawn = new Vector3(0f, 0.1f, 4f);

        /// <summary>Générateurs, dans l'ordre (matériaux de rendu d'abord, joueur / HUD / finale à la fin).</summary>
        static readonly (string type, string method)[] Builders =
        {
            ("RenduBuilder", "BuildAll"),                  // S2 Alex
            ("GardenKitBuilder", "BuildKit"),              // S1 Arthur
            ("TerrasseParterreEauBuilder", "BuildZonePrefab"),
            ("LatoneLezardsBuilder", "BuildAll"),          // S2 Arthur
            ("NordMidiOrangerieBuilder", "BuildAll"),      // S3 Arthur
            ("FacadeOuestBuilder", "BuildAll"),            // S1 Enzo (portail ouvert en S3 par Alex)
            ("InterieurChateauBuilder", "BuildAll"),       // S3 Alex
            ("TapisVertApollonBuilder", "BuildAll"),       // S3 Enzo
            ("ZonesBuilder", "BuildPrefab"),               // S3 Enzo
            ("PlayerVisitorBuilder", "BuildPrefab"),       // S1 Alex
            ("HudPrefabBuilder", "BuildPrefab"),           // S1 Enzo
            ("ValveBuilder", "BuildPrefab"),               // S2 Enzo
            ("FinaleBuilder", "BuildPrefab"),              // S4 Alex
        };

        /// <summary>Prefabs posés à l'origine (même repère pour tous : +Z = ouest, façade à z = 0).</summary>
        static readonly string[] WorldPrefabs =
        {
            "Assets/Prefabs/Rendu/Ambiance_Versailles.prefab",
            "Assets/Prefabs/Chateau/Facade_Ouest.prefab",
            "Assets/Prefabs/Interieur/Chateau_Interieur.prefab",
            "Assets/Prefabs/Terrasse/Terrasse_ParterreEau_Latone.prefab",
            "Assets/Prefabs/Latone/Latone_Lezards.prefab",
            "Assets/Prefabs/Parterres/Nord_Midi_Orangerie.prefab",
            "Assets/Prefabs/TapisVert/TapisVert_Apollon.prefab",
            "Assets/Prefabs/Zones/Zones_Domaine.prefab",
            "Assets/Prefabs/UI/HUD.prefab",
            "Assets/Prefabs/Finale/Finale_GrandesEaux.prefab",
        };

        const string PlayerPrefab = "Assets/Prefabs/Player/Player_Visitor.prefab";

        /// <summary>Usage normal au jalon : chaque membre a déjà committé ses prefabs, on assemble seulement la scène.</summary>
        [MenuItem("Versailles UXUM/Intégration/1. Assembler la scène Versailles_Domaine")]
        public static void AssembleMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Assemble(rebuildPrefabs: false);
        }

        /// <summary>Si un prefab manque ou est obsolète : relance tous les générateurs (modifie les prefabs de chacun).</summary>
        [MenuItem("Versailles UXUM/Intégration/2. Tout reconstruire puis assembler")]
        public static void RebuildAndAssembleMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Assemble(rebuildPrefabs: true);
        }

        public static void AssembleBatch() => Assemble(rebuildPrefabs: true);

        public static void Assemble(bool rebuildPrefabs)
        {
            if (rebuildPrefabs)
                foreach (var (type, method) in Builders) Invoke(type, method);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int placed = 0;
            foreach (var path in WorldPrefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) continue;
                PrefabUtility.InstantiatePrefab(prefab, scene);
                placed++;
            }

            // Pas encore d'ambiance (avant S2) : soleil + lumière ambiante par défaut.
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefabs[0])) DefaultLighting();

            PlacePlayer();

            // S2+ : une vanne de fontainier devant chaque FountainSlot (ancre "ValveAnchor").
            Invoke("ValvePlacer", "PlaceValvesInOpenScene");

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Versailles_UXUM][Intégration] {ScenePath} assemblée : {placed} prefabs de zone + visiteur. " +
                      "Vérifiez en Play puis committez la scène et EditorBuildSettings.");
        }

        static void PlacePlayer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (prefab)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                p.name = "Player";
                p.transform.SetPositionAndRotation(Spawn, Quaternion.identity);
                return;
            }
            var player = new GameObject("Player");
            player.transform.position = Spawn;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f;
            var ctrl = player.AddComponent<SimpleFirstPersonController>();
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0, 1.65f, 0);
            cam.AddComponent<Camera>().fieldOfView = 70f;
            cam.AddComponent<AudioListener>();
            ctrl.cameraPivot = cam.transform;
        }

        static void DefaultLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, 200f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.54f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);
        }

        /// <summary>Appelle VersaillesUXUM.EditorTools.&lt;type&gt;.&lt;method&gt;() s'il existe (générateur d'une autre semaine).</summary>
        static void Invoke(string typeName, string method)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("VersaillesUXUM.EditorTools." + typeName, false))
                .FirstOrDefault(t => t != null);
            var m = type?.GetMethod(method, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (m == null) return;
            Debug.Log($"[Versailles_UXUM][Intégration] {typeName}.{method}()");
            m.Invoke(null, null);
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
