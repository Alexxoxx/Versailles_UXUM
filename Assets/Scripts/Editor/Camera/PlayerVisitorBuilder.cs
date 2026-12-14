using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S1 — Alex : prefab du visiteur avec caméra 1re / 3e personne (V) et avatar moderne articulé
    /// (sweat à capuche bleu ouvert à cordons blancs et manches retroussées, t-shirt beige à motif vague/poissons,
    /// micro-cravate, lunettes rectangulaires, bouc, cheveux courts bruns, jean foncé et baskets).
    ///
    /// Menus :
    ///   Versailles UXUM/S1 Caméra/1. Créer le prefab Player_Visitor
    ///   Versailles UXUM/S1 Caméra/2. Remplacer le Player de la scène ouverte (test local, ne pas committer la scène)
    /// </summary>
    public static class PlayerVisitorBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/Player";
        public const string MeshDir = PrefabDir + "/Meshes";
        public const string PrefabPath = PrefabDir + "/Player_Visitor.prefab";
        const string MatDir = "Assets/Materials/Avatar";

        [MenuItem("Versailles UXUM/S1 Caméra/1. Créer le prefab Player_Visitor")]
        public static GameObject BuildPrefab()
        {
            EnsureFolder(PrefabDir);
            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);

            var lit = Shader.Find("Universal Render Pipeline/Lit");

            // Palette fidèle au modèle de référence
            var hoodie = MakeMat("M_Avatar_Hoodie", lit, new Color(0.24f, 0.36f, 0.62f), 0.16f);     // sweat bleu délavé
            var hoodieIn = MakeMat("M_Avatar_HoodieDark", lit, new Color(0.17f, 0.27f, 0.49f), 0.14f);
            var shirt = MakeMat("M_Avatar_Shirt", lit, new Color(0.76f, 0.70f, 0.59f), 0.14f);      // t-shirt beige sable
            var shirtPrint = MakeShirtPrintMaterial(lit);                                           // motif vague + poissons rouges
            var white = MakeMat("M_Avatar_White", lit, new Color(0.93f, 0.93f, 0.91f), 0.22f);      // cordons, zip, semelles
            var skin = MakeMat("M_Avatar_Skin", lit, new Color(0.87f, 0.69f, 0.56f), 0.24f);        // carnation naturelle
            var hair = MakeMat("M_Avatar_Hair", lit, new Color(0.11f, 0.09f, 0.08f), 0.18f);        // cheveux & bouc brun très foncé
            var jeans = MakeMat("M_Avatar_Jeans", lit, new Color(0.16f, 0.20f, 0.28f), 0.18f);      // jean bleu nuit / anthracite
            var dark = MakeMat("M_Avatar_Dark", lit, new Color(0.09f, 0.09f, 0.11f), 0.45f);        // monture lunettes, micro, baskets
            var lens = MakeLensMaterial(lit);                                                        // verres transparents légèrement réfléchissants

            // ---- Meshes lissés anatomiques
            Mesh torsoMesh = SaveMesh(BuildTorsoMesh());
            Mesh shirtPrintMesh = SaveMesh(BuildShirtPrintMesh());
            Mesh hoodieShellMesh = SaveMesh(BuildOpenHoodieMesh());
            Mesh zipLeftMesh = SaveMesh(BuildZipTrimMesh(-1f));
            Mesh zipRightMesh = SaveMesh(BuildZipTrimMesh(1f));
            Mesh thighMesh = SaveMesh(BuildTaperedLimbMesh("Avatar_Thigh", 0.092f, 0.072f, 0.42f, 14));
            Mesh shinMesh = SaveMesh(BuildTaperedLimbMesh("Avatar_Shin", 0.070f, 0.056f, 0.40f, 14));
            Mesh upperArmMesh = SaveMesh(BuildTaperedLimbMesh("Avatar_UpperArm", 0.068f, 0.056f, 0.29f, 12));
            Mesh forearmMesh = SaveMesh(BuildTaperedLimbMesh("Avatar_Forearm", 0.048f, 0.036f, 0.26f, 12));
            Mesh headMesh = SaveMesh(BuildHeadMesh());
            Mesh sneakerMesh = SaveMesh(BuildSneakerMesh());

            var root = new GameObject("Player_Visitor");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.80f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.90f, 0);
            cc.stepOffset = 0.35f; cc.slopeLimit = 50f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, 1.66f, 0);

            var ctrl = root.AddComponent<SimpleFirstPersonController>();
            ctrl.cameraPivot = pivot;

            // ---- Avatar articulé (aucun collider : seul le CharacterController gère la physique)
            var avatarGo = new GameObject("Avatar");
            avatarGo.transform.SetParent(root.transform, false);
            var avatar = avatarGo.AddComponent<VisitorAvatar>();
            avatar.cameraPivot = pivot;
            var a = avatarGo.transform;

            // 1. Bassin (jean)
            Prim(PrimitiveType.Sphere, "Pelvis", a, new Vector3(0, 0.88f, 0), new Vector3(0.33f, 0.19f, 0.22f), jeans);

            // 2. Jambes articulées (jean + baskets à semelle blanche)
            BuildLeg(a, "LeftLeg", -0.105f, thighMesh, shinMesh, sneakerMesh, jeans, dark, white,
                out avatar.leftLeg, out avatar.leftShin);
            BuildLeg(a, "RightLeg", 0.105f, thighMesh, shinMesh, sneakerMesh, jeans, dark, white,
                out avatar.rightLeg, out avatar.rightShin);

            // 3. Buste (pivot taille y = 0.90)
            var torso = new GameObject("Torso").transform;
            torso.SetParent(a, false);
            torso.localPosition = new Vector3(0, 0.90f, 0);
            avatar.torso = torso;

            // T-shirt beige sous le sweat + motif courbé (vague + 2 poissons rouges) sans chevauchement
            MeshObj("TShirt_Body", torsoMesh, shirt, torso, Vector3.zero);
            MeshObj("TShirt_Graphic", shirtPrintMesh, shirtPrint, torso, Vector3.zero);

            // Sweat à capuche bleu porté OUVERT par-dessus le t-shirt + bordures zip blanches épousant l'ouverture
            MeshObj("Hoodie_Shell", hoodieShellMesh, hoodie, torso, Vector3.zero);
            MeshObj("Zip_L", zipLeftMesh, white, torso, Vector3.zero);
            MeshObj("Zip_R", zipRightMesh, white, torso, Vector3.zero);

            // Capuche repliée derrière le cou / épaules
            Prim(PrimitiveType.Sphere, "Hood_Back", torso, new Vector3(0, 0.49f, -0.095f), new Vector3(0.27f, 0.13f, 0.15f), hoodieIn)
                .transform.localRotation = Quaternion.Euler(18f, 0, 0);
            foreach (float s in new[] { -1f, 1f })
            {
                // Épaules du sweat
                Prim(PrimitiveType.Sphere, s < 0 ? "Hoodie_Shoulder_L" : "Hoodie_Shoulder_R", torso,
                    new Vector3(s * 0.21f, 0.46f, 0), new Vector3(0.145f, 0.125f, 0.145f), hoodie);
                // Revers / col du sweat autour du cou
                Prim(PrimitiveType.Capsule, s < 0 ? "Hood_Collar_L" : "Hood_Collar_R", torso,
                    new Vector3(s * 0.108f, 0.49f, 0.032f), new Vector3(0.06f, 0.08f, 0.06f), hoodie)
                    .transform.localRotation = Quaternion.Euler(35f, 0, s * -22f);
                // Cordons blancs plats pendant du col du sweat
                Prim(PrimitiveType.Cube, s < 0 ? "Drawstring_L" : "Drawstring_R", torso,
                    new Vector3(s * 0.126f, 0.36f, 0.138f), new Vector3(0.015f, 0.21f, 0.008f), white)
                    .transform.localRotation = Quaternion.Euler(-4f, 0, s * -4f);
            }

            // Petit micro-cravate noir + cordon fin autour du cou (clin d'œil conférence)
            foreach (float s in new[] { -1f, 1f })
                Prim(PrimitiveType.Cylinder, s < 0 ? "MicCord_L" : "MicCord_R", torso,
                    new Vector3(s * 0.044f, 0.455f, 0.118f), new Vector3(0.006f, 0.072f, 0.006f), dark)
                    .transform.localRotation = Quaternion.Euler(18f, 0, s * 28f);
            Prim(PrimitiveType.Sphere, "MicHead", torso, new Vector3(-0.014f, 0.408f, 0.134f), new Vector3(0.025f, 0.022f, 0.022f), dark);
            Prim(PrimitiveType.Cube, "MicClip", torso, new Vector3(0f, 0.376f, 0.136f), new Vector3(0.013f, 0.036f, 0.014f), dark);

            // 4. Bras articulés : manche bleue retroussée au coude + avant-bras nu + main
            BuildArm(torso, "LeftArm", -0.225f, upperArmMesh, forearmMesh, hoodie, hoodieIn, skin,
                out avatar.leftArm, out avatar.leftForearm);
            BuildArm(torso, "RightArm", 0.225f, upperArmMesh, forearmMesh, hoodie, hoodieIn, skin,
                out avatar.rightArm, out avatar.rightForearm);

            // 5. Cou, tête sculptée, cheveux courts bruns, lunettes rectangulaires & bouc
            Prim(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0, 0.56f, 0), new Vector3(0.112f, 0.075f, 0.112f), skin);

            var head = new GameObject("HeadPivot").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0, 0.61f, 0);
            avatar.head = head;

            MeshObj("Head_Sculpted", headMesh, skin, head, Vector3.zero);

            // Nez, yeux, sourcils, oreilles (positionnés devant la surface exacte du visage)
            Prim(PrimitiveType.Capsule, "Nose", head, new Vector3(0, 0.112f, 0.116f), new Vector3(0.026f, 0.028f, 0.030f), skin)
                .transform.localRotation = Quaternion.Euler(16f, 0, 0);
            foreach (float s in new[] { -1f, 1f })
            {
                Prim(PrimitiveType.Sphere, s < 0 ? "Sclera_L" : "Sclera_R", head, new Vector3(s * 0.036f, 0.136f, 0.102f), new Vector3(0.024f, 0.015f, 0.014f), white);
                Prim(PrimitiveType.Sphere, s < 0 ? "Eye_L" : "Eye_R", head, new Vector3(s * 0.036f, 0.136f, 0.107f), new Vector3(0.013f, 0.012f, 0.010f), dark);
                Prim(PrimitiveType.Cube, s < 0 ? "Brow_L" : "Brow_R", head, new Vector3(s * 0.036f, 0.156f, 0.106f), new Vector3(0.038f, 0.010f, 0.014f), hair);
                Prim(PrimitiveType.Sphere, s < 0 ? "Ear_L" : "Ear_R", head, new Vector3(s * 0.095f, 0.118f, 0.000f), new Vector3(0.025f, 0.048f, 0.030f), skin);
            }

            // Bouc / moustache (connecté autour de la bouche jusqu'au menton)
            Prim(PrimitiveType.Capsule, "Mustache", head, new Vector3(0, 0.083f, 0.109f), new Vector3(0.018f, 0.032f, 0.022f), hair)
                .transform.localRotation = Quaternion.Euler(0, 0, 90f);
            Prim(PrimitiveType.Cube, "Mouth", head, new Vector3(0, 0.068f, 0.112f), new Vector3(0.032f, 0.007f, 0.010f), dark);
            Prim(PrimitiveType.Sphere, "ChinBeard", head, new Vector3(0, 0.034f, 0.096f), new Vector3(0.066f, 0.048f, 0.046f), hair);
            foreach (float s in new[] { -1f, 1f })
                Prim(PrimitiveType.Capsule, s < 0 ? "GoateeSide_L" : "GoateeSide_R", head,
                    new Vector3(s * 0.026f, 0.060f, 0.106f), new Vector3(0.015f, 0.028f, 0.018f), hair)
                    .transform.localRotation = Quaternion.Euler(0, 0, s * 10f);

            // Lunettes rectangulaires à fine monture foncée + verres transparents + branches jusqu'aux oreilles
            var glasses = new GameObject("Glasses").transform;
            glasses.SetParent(head, false);
            glasses.localPosition = new Vector3(0, 0.138f, 0.123f);
            Prim(PrimitiveType.Cube, "Bridge", glasses, new Vector3(0, 0.004f, 0), new Vector3(0.024f, 0.006f, 0.006f), dark);
            foreach (float s in new[] { -1f, 1f })
            {
                float gx = s * 0.039f;
                // Verre rectangulaire fin transparent
                Prim(PrimitiveType.Cube, s < 0 ? "Lens_L" : "Lens_R", glasses, new Vector3(gx, 0, 0), new Vector3(0.052f, 0.032f, 0.003f), lens);
                // Fine monture supérieure & latérale
                Prim(PrimitiveType.Cube, s < 0 ? "RimTop_L" : "RimTop_R", glasses, new Vector3(gx, 0.017f, 0.001f), new Vector3(0.058f, 0.006f, 0.007f), dark);
                Prim(PrimitiveType.Cube, s < 0 ? "RimBot_L" : "RimBot_R", glasses, new Vector3(gx, -0.016f, 0.001f), new Vector3(0.054f, 0.004f, 0.006f), dark);
                Prim(PrimitiveType.Cube, s < 0 ? "RimOut_L" : "RimOut_R", glasses, new Vector3(gx + s * 0.027f, 0, 0.001f), new Vector3(0.005f, 0.036f, 0.007f), dark);
                Prim(PrimitiveType.Cube, s < 0 ? "RimIn_L" : "RimIn_R", glasses, new Vector3(gx - s * 0.026f, 0, 0.001f), new Vector3(0.005f, 0.034f, 0.007f), dark);
                // Branche vers l'oreille
                Prim(PrimitiveType.Cube, s < 0 ? "Temple_L" : "Temple_R", glasses, new Vector3(s * 0.083f, 0.000f, -0.062f), new Vector3(0.005f, 0.006f, 0.128f), dark)
                    .transform.localRotation = Quaternion.Euler(0, s * 10f, 0);
            }

            // Cheveux courts brun très foncé légèrement ébouriffés avec frange courte
            Prim(PrimitiveType.Sphere, "Hair_Top", head, new Vector3(0, 0.186f, -0.006f), new Vector3(0.205f, 0.135f, 0.222f), hair);
            Prim(PrimitiveType.Sphere, "Hair_Back", head, new Vector3(0, 0.125f, -0.068f), new Vector3(0.185f, 0.155f, 0.125f), hair);
            // Petites mèches frontales & épis sur le dessus
            Prim(PrimitiveType.Sphere, "Hair_Fringe_C", head, new Vector3(-0.012f, 0.188f, 0.074f), new Vector3(0.128f, 0.058f, 0.078f), hair);
            Prim(PrimitiveType.Sphere, "Hair_Fringe_R", head, new Vector3(0.052f, 0.184f, 0.064f), new Vector3(0.072f, 0.052f, 0.068f), hair);
            Prim(PrimitiveType.Sphere, "Hair_Tuft_L", head, new Vector3(-0.055f, 0.228f, 0.025f), new Vector3(0.085f, 0.052f, 0.085f), hair);
            Prim(PrimitiveType.Sphere, "Hair_Tuft_R", head, new Vector3(0.048f, 0.232f, 0.010f), new Vector3(0.088f, 0.055f, 0.088f), hair);
            foreach (float s in new[] { -1f, 1f })
                Prim(PrimitiveType.Sphere, s < 0 ? "Hair_Side_L" : "Hair_Side_R", head,
                    new Vector3(s * 0.088f, 0.145f, -0.005f), new Vector3(0.052f, 0.095f, 0.125f), hair);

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
            Debug.Log("[Versailles_UXUM][S1 Caméra] Prefab visiteur moderne créé : " + PrefabPath);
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

        // ------------------------------------------------------------------ articulated limbs

        static void BuildLeg(Transform parent, string name, float xOffset,
            Mesh thighMesh, Mesh shinMesh, Mesh sneakerMesh,
            Material jeansMat, Material shoeMat, Material soleMat,
            out Transform hipJoint, out Transform kneeJoint)
        {
            hipJoint = new GameObject(name).transform;
            hipJoint.SetParent(parent, false);
            hipJoint.localPosition = new Vector3(xOffset, 0.86f, 0f);

            MeshObj(name + "_Thigh", thighMesh, jeansMat, hipJoint, Vector3.zero);

            kneeJoint = new GameObject(name + "_Knee").transform;
            kneeJoint.SetParent(hipJoint, false);
            kneeJoint.localPosition = new Vector3(0, -0.41f, 0f);

            Prim(PrimitiveType.Sphere, name + "_KneeCap", kneeJoint, Vector3.zero, Vector3.one * 0.132f, jeansMat);
            MeshObj(name + "_Shin", shinMesh, jeansMat, kneeJoint, Vector3.zero);

            var foot = new GameObject(name + "_Foot").transform;
            foot.SetParent(kneeJoint, false);
            foot.localPosition = new Vector3(0, -0.40f, 0.02f);
            MeshObj(name + "_Sneaker", sneakerMesh, shoeMat, foot, Vector3.zero);
            Prim(PrimitiveType.Cube, name + "_Sole", foot, new Vector3(0, -0.036f, 0.026f), new Vector3(0.096f, 0.022f, 0.242f), soleMat);
        }

        static void BuildArm(Transform torso, string name, float xOffset,
            Mesh upperArmMesh, Mesh forearmMesh,
            Material hoodieMat, Material hoodieCuffMat, Material skinMat,
            out Transform shoulderJoint, out Transform elbowJoint)
        {
            shoulderJoint = new GameObject(name).transform;
            shoulderJoint.SetParent(torso, false);
            shoulderJoint.localPosition = new Vector3(xOffset, 0.45f, 0f);

            // Manche bleue du sweat jusqu'au coude (retroussée)
            MeshObj(name + "_Sleeve", upperArmMesh, hoodieMat, shoulderJoint, Vector3.zero);
            Prim(PrimitiveType.Cylinder, name + "_RolledCuff", shoulderJoint, new Vector3(0, -0.265f, 0), new Vector3(0.122f, 0.028f, 0.122f), hoodieCuffMat);

            elbowJoint = new GameObject(name + "_Elbow").transform;
            elbowJoint.SetParent(shoulderJoint, false);
            elbowJoint.localPosition = new Vector3(0, -0.28f, 0f);

            // Avant-bras nu + main
            Prim(PrimitiveType.Sphere, name + "_ElbowCap", elbowJoint, Vector3.zero, Vector3.one * 0.094f, skinMat);
            MeshObj(name + "_Forearm", forearmMesh, skinMat, elbowJoint, Vector3.zero);

            var hand = new GameObject(name + "_Hand").transform;
            hand.SetParent(elbowJoint, false);
            hand.localPosition = new Vector3(0, -0.29f, 0.01f);
            Prim(PrimitiveType.Sphere, name + "_Palm", hand, Vector3.zero, new Vector3(0.068f, 0.095f, 0.048f), skinMat);
            Prim(PrimitiveType.Capsule, name + "_Thumb", hand, new Vector3(xOffset < 0 ? 0.032f : -0.032f, -0.01f, 0.022f), new Vector3(0.024f, 0.032f, 0.024f), skinMat)
                .transform.localRotation = Quaternion.Euler(25f, 0, xOffset < 0 ? -25f : 25f);
        }

        // ------------------------------------------------------------------ procedural wave & fish T-shirt texture

        static Material MakeShirtPrintMaterial(Shader lit)
        {
            string texPath = $"{MatDir}/T_Avatar_ShirtPrint.png";
            const int W = 256, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Color bg = new Color(0.76f, 0.70f, 0.59f, 1f);
            Color teal = new Color(0.24f, 0.44f, 0.46f, 1f);
            Color foam = new Color(0.92f, 0.90f, 0.84f, 1f);
            Color fishRed = new Color(0.78f, 0.22f, 0.16f, 1f);
            Color finGold = new Color(0.92f, 0.76f, 0.28f, 1f);
            Color ink = new Color(0.16f, 0.18f, 0.20f, 1f);

            for (int y = 0; y < H; y++)
            {
                float ny = y / (float)(H - 1);
                for (int x = 0; x < W; x++)
                {
                    float nx = x / (float)(W - 1);
                    Color c = bg;

                    // Grande vague stylisée en arc (gauche -> centre)
                    float waveH = 0.22f + 0.36f * Mathf.Sin(nx * 3.8f + 0.4f) * Mathf.Exp(-Mathf.Pow((nx - 0.36f) / 0.34f, 2f));
                    float curl = Mathf.Sqrt(Mathf.Pow(nx - 0.46f, 2f) + Mathf.Pow(ny - 0.56f, 2f));
                    if (ny > 0.16f && (ny < waveH || (curl < 0.17f && nx < 0.56f && ny > 0.40f)))
                    {
                        c = (ny > waveH - 0.055f || curl > 0.125f) ? foam : teal;
                        if (Mathf.Abs(ny - waveH) < 0.015f) c = ink;
                    }
                    // Seconde vague basse
                    float w2 = 0.18f + 0.14f * Mathf.Sin(nx * 5.5f + 2.1f);
                    if (ny > 0.10f && ny < w2) c = (ny > w2 - 0.03f) ? foam : teal;

                    // Deux petits poissons rouges/dorés bondissant dans les vagues (droite)
                    DrawFish(nx, ny, 0.56f, 0.52f, 0.075f, ref c, fishRed, finGold, foam, ink);
                    DrawFish(nx, ny, 0.73f, 0.34f, 0.085f, ref c, fishRed, finGold, foam, ink);

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = MakeMat("M_Avatar_ShirtPrint", lit, Color.white, 0.14f);
            mat.SetTexture("_BaseMap", imported);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void DrawFish(float nx, float ny, float cx, float cy, float r, ref Color c, Color body, Color fin, Color eye, Color ink)
        {
            float dx = (nx - cx) / r, dy = (ny - cy) / (r * 0.72f);
            float d2 = dx * dx + dy * dy;
            if (d2 < 1f)
            {
                c = d2 > 0.78f ? ink : body;
                // Oeil blanc + pupille
                float ex = nx - (cx - r * 0.35f), ey = ny - (cy + r * 0.12f);
                if (ex * ex + ey * ey < (r * 0.24f) * (r * 0.24f)) c = eye;
                if (ex * ex + ey * ey < (r * 0.10f) * (r * 0.10f)) c = ink;
            }
            // Crête / nageoire dorée sur le dos et queue
            if (Mathf.Abs(nx - cx) < r * 0.35f && ny > cy + r * 0.55f && ny < cy + r * 1.05f) c = fin;
            if (nx > cx + r * 0.80f && nx < cx + r * 1.45f && Mathf.Abs(ny - cy) < (nx - cx - r * 0.7f) * 0.9f) c = fin;
        }

        // ------------------------------------------------------------------ procedural smooth meshes

        static Mesh BuildLoft(string name, (float y, float rx, float rz, float zOff)[] rings, int sides, bool capBottom = true, bool capTop = true)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int ringCount = rings.Length;

            for (int r = 0; r < ringCount; r++)
            {
                var (y, rx, rz, zOff) = rings[r];
                for (int s = 0; s < sides; s++)
                {
                    float a = 2f * Mathf.PI * s / sides;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz + zOff));
                }
            }
            for (int r = 0; r < ringCount - 1; r++)
            {
                int i0 = r * sides, i1 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    tris.Add(i0 + s); tris.Add(i1 + s); tris.Add(i1 + sn);
                    tris.Add(i0 + s); tris.Add(i1 + sn); tris.Add(i0 + sn);
                }
            }
            if (capBottom)
            {
                int c = verts.Count;
                verts.Add(new Vector3(0, rings[0].y, rings[0].zOff));
                for (int s = 0; s < sides; s++) { tris.Add(c); tris.Add(s); tris.Add((s + 1) % sides); }
            }
            if (capTop)
            {
                int c = verts.Count;
                int topStart = (ringCount - 1) * sides;
                verts.Add(new Vector3(0, rings[ringCount - 1].y, rings[ringCount - 1].zOff));
                for (int s = 0; s < sides; s++) { tris.Add(c); tris.Add(topStart + (s + 1) % sides); tris.Add(topStart + s); }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static readonly (float y, float rx, float rz, float zOff)[] TorsoRings =
        {
            (-0.04f, 0.168f, 0.118f, 0.000f), // bas t-shirt
            ( 0.12f, 0.175f, 0.122f, 0.004f),
            ( 0.28f, 0.195f, 0.130f, 0.006f), // poitrine
            ( 0.44f, 0.215f, 0.122f, 0.000f), // épaules
            ( 0.51f, 0.155f, 0.100f, -0.004f),
            ( 0.54f, 0.072f, 0.068f, 0.000f), // col rond
        };

        static readonly (float y, float rx, float rz, float zOff)[] HoodieRings =
        {
            (-0.08f, 0.192f, 0.142f, -0.004f),
            ( 0.12f, 0.198f, 0.146f, -0.002f),
            ( 0.30f, 0.218f, 0.152f,  0.000f),
            ( 0.46f, 0.232f, 0.144f, -0.004f),
            ( 0.52f, 0.165f, 0.115f, -0.008f),
        };

        static Mesh BuildTorsoMesh() => BuildLoft("Avatar_Torso", TorsoRings, 18);

        /// <summary>Patch courbé épousant le devant du t-shirt (+3 mm) avec UVs propres pour le motif vague/poissons.</summary>
        static Mesh BuildShirtPrintMesh()
        {
            var rings = new[]
            {
                ( 0.04f, 0.171f, 0.120f, 0.002f),
                ( 0.16f, 0.180f, 0.124f, 0.005f),
                ( 0.28f, 0.195f, 0.130f, 0.006f),
                ( 0.39f, 0.208f, 0.125f, 0.002f),
            };
            const int segs = 12;
            const float offset = 0.003f;
            float aStart = 58f * Mathf.Deg2Rad;  // côté droit du personnage (= gauche spectateur, u = 0)
            float aEnd = 122f * Mathf.Deg2Rad;   // côté gauche du personnage (= droite spectateur, u = 1)
            int cols = segs + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r < rings.Length; r++)
            {
                var (y, rx, rz, zOff) = rings[r];
                float v = r / (float)(rings.Length - 1);
                for (int s = 0; s < cols; s++)
                {
                    float u = s / (float)segs;
                    float a = Mathf.Lerp(aStart, aEnd, u);
                    verts.Add(new Vector3(Mathf.Cos(a) * (rx + offset), y, Mathf.Sin(a) * (rz + offset) + zOff));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings.Length - 1; r++)
            {
                int i0 = r * cols, i1 = (r + 1) * cols;
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(i0 + s); tris.Add(i1 + s); tris.Add(i1 + s + 1);
                    tris.Add(i0 + s); tris.Add(i1 + s + 1); tris.Add(i0 + s + 1);
                }
            }
            var m = new Mesh { name = "Avatar_ShirtPrint" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Sweat zippé ouvert sur le devant : coque double face ouverte sur l'arc avant (+Z) pour laisser voir le t-shirt.</summary>
        static Mesh BuildOpenHoodieMesh()
        {
            var rings = HoodieRings;
            const int segs = 18;
            // Arc de 122° à 418° (laisse une ouverture frontale autour de +Z = 90°)
            float aStart = 122f * Mathf.Deg2Rad;
            float aEnd = 418f * Mathf.Deg2Rad;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int cols = segs + 1;

            // Face extérieure puis face intérieure (épaisseur 1,4 cm)
            for (int layer = 0; layer < 2; layer++)
            {
                float inset = layer == 0 ? 0f : 0.014f;
                for (int r = 0; r < rings.Length; r++)
                {
                    var (y, rx, rz, zOff) = rings[r];
                    for (int s = 0; s < cols; s++)
                    {
                        float a = Mathf.Lerp(aStart, aEnd, s / (float)segs);
                        verts.Add(new Vector3(Mathf.Cos(a) * (rx - inset), y, Mathf.Sin(a) * (rz - inset) + zOff));
                    }
                }
            }

            int layerStride = rings.Length * cols;
            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    // Extérieur
                    int i0 = r * cols + s, i1 = (r + 1) * cols + s;
                    tris.Add(i0); tris.Add(i1); tris.Add(i1 + 1);
                    tris.Add(i0); tris.Add(i1 + 1); tris.Add(i0 + 1);
                    // Intérieur (sens inverse)
                    int j0 = layerStride + i0, j1 = layerStride + i1;
                    tris.Add(j0); tris.Add(j1 + 1); tris.Add(j1);
                    tris.Add(j0); tris.Add(j0 + 1); tris.Add(j1 + 1);
                }
                // Tranches verticales d'ouverture avant (s = 0 et s = segs)
                int l0 = r * cols, l1 = (r + 1) * cols;
                tris.Add(l0); tris.Add(layerStride + l0); tris.Add(layerStride + l1);
                tris.Add(l0); tris.Add(layerStride + l1); tris.Add(l1);

                int r0 = r * cols + segs, r1 = (r + 1) * cols + segs;
                tris.Add(r0); tris.Add(r1); tris.Add(layerStride + r1);
                tris.Add(r0); tris.Add(layerStride + r1); tris.Add(layerStride + r0);
            }
            // Fermeture ourlet bas (r = 0) et col haut (r = rings.Length - 1)
            int topRow = (rings.Length - 1) * cols;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(s); tris.Add(s + 1); tris.Add(layerStride + s + 1);
                tris.Add(s); tris.Add(layerStride + s + 1); tris.Add(layerStride + s);

                int t0 = topRow + s, t1 = topRow + s + 1;
                tris.Add(t0); tris.Add(layerStride + t1); tris.Add(t1);
                tris.Add(t0); tris.Add(layerStride + t0); tris.Add(layerStride + t1);
            }

            var m = new Mesh { name = "Avatar_OpenHoodie" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Bordure zip blanche courbée qui épouse exactement l'arête avant du sweat ouvert.</summary>
        static Mesh BuildZipTrimMesh(float side)
        {
            float a = (side < 0 ? 122f : 58f) * Mathf.Deg2Rad;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const float halfW = 0.006f;
            const float thick = 0.017f;

            for (int r = 0; r < HoodieRings.Length; r++)
            {
                var (y, rx, rz, zOff) = HoodieRings[r];
                Vector3 outer = new Vector3(ca * (rx + 0.002f), y, sa * (rz + 0.002f) + zOff);
                Vector3 inner = new Vector3(ca * (rx - thick), y, sa * (rz - thick) + zOff);
                Vector3 tang = new Vector3(-sa, 0, ca) * (side < 0 ? -halfW : halfW);
                verts.Add(outer - tang); // 0: outer-back
                verts.Add(outer + tang); // 1: outer-front
                verts.Add(inner + tang); // 2: inner-front
                verts.Add(inner - tang); // 3: inner-back
            }
            for (int r = 0; r < HoodieRings.Length - 1; r++)
            {
                int b0 = r * 4, b1 = (r + 1) * 4;
                for (int k = 0; k < 4; k++)
                {
                    int kn = (k + 1) % 4;
                    if (side > 0)
                    {
                        tris.Add(b0 + k); tris.Add(b1 + k); tris.Add(b1 + kn);
                        tris.Add(b0 + k); tris.Add(b1 + kn); tris.Add(b0 + kn);
                    }
                    else
                    {
                        tris.Add(b0 + k); tris.Add(b1 + kn); tris.Add(b1 + k);
                        tris.Add(b0 + k); tris.Add(b0 + kn); tris.Add(b1 + kn);
                    }
                }
            }
            var m = new Mesh { name = side < 0 ? "Avatar_Zip_L" : "Avatar_Zip_R" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildTaperedLimbMesh(string name, float rTop, float rBot, float len, int sides) => BuildLoft(name, new[]
        {
            (-len,         rBot,         rBot * 1.02f, 0.00f),
            (-len * 0.65f, Mathf.Lerp(rBot, rTop, 0.42f), Mathf.Lerp(rBot, rTop, 0.45f), -0.004f),
            (-len * 0.30f, Mathf.Lerp(rBot, rTop, 0.78f), Mathf.Lerp(rBot, rTop, 0.80f), 0.002f),
            (0.00f,        rTop,         rTop,         0.00f),
        }, sides);

        static Mesh BuildHeadMesh() => BuildLoft("Avatar_Head", new[]
        {
            (0.000f, 0.054f, 0.056f, 0.000f), // menton / cou
            (0.032f, 0.074f, 0.090f, 0.012f), // mâchoire
            (0.085f, 0.092f, 0.105f, 0.008f), // pommettes
            (0.145f, 0.095f, 0.109f, 0.002f), // front
            (0.200f, 0.086f, 0.100f, -0.006f),
            (0.232f, 0.050f, 0.056f, -0.008f), // sommet du crâne
        }, 18);

        static Mesh BuildSneakerMesh() => BuildLoft("Avatar_Sneaker", new[]
        {
            (-0.030f, 0.048f, 0.120f, 0.025f),
            (-0.004f, 0.050f, 0.124f, 0.028f),
            ( 0.026f, 0.045f, 0.092f, 0.010f),
            ( 0.052f, 0.044f, 0.058f, -0.014f),
        }, 12);

        // ------------------------------------------------------------------ helpers

        static Mesh SaveMesh(Mesh mesh)
        {
            string path = $"{MeshDir}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = mesh.name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static GameObject MeshObj(string name, Mesh mesh, Material mat, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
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

        static Material MakeLensMaterial(Shader shader)
        {
            var mat = MakeMat("M_Avatar_Lens", shader, new Color(0.75f, 0.86f, 0.95f, 0.30f), 0.96f, 0.15f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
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
