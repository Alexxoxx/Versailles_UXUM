using UnityEditor;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S2 — Arthur : briques réutilisables pour toutes les fontaines (S2 Latone / Lézards, S3 Nord / Midi / Orangerie,
    /// et Apollon pour Enzo) : jets verticaux, jets en arc balistiques, bassins circulaires ou elliptiques, ancre de vanne.
    ///
    /// Convention partagée avec la vanne (Enzo, S2) : chaque fontaine porte un enfant nommé "ValveAnchor"
    /// (position + orientation où poser la vanne de fontainier, hors de l'eau, côté allée).
    /// </summary>
    public static class FountainFactory
    {
        public const string ValveAnchorName = "ValveAnchor";

        /// <summary>Jet vertical de hauteur <paramref name="height"/> (m).</summary>
        public static ParticleSystem VerticalJet(Transform parent, Vector3 localPos, float height, float radius = 0.15f, float rate = 70f)
        {
            float speed = Mathf.Sqrt(2f * 9.81f * Mathf.Max(height, 0.2f));
            var ps = NewJet(parent, "Jet_Vertical", localPos, Quaternion.Euler(-90f, 0f, 0f), speed, speed / 9.81f * 2f, radius, rate, 2.5f);
            return ps;
        }

        /// <summary>
        /// Jet en arc de <paramref name="fromLocal"/> vers <paramref name="toLocal"/> (repère du parent), culminant
        /// <paramref name="apex"/> m au-dessus du départ : vitesse et direction calculées par balistique (g = 9,81).
        /// </summary>
        public static ParticleSystem ArcJet(Transform parent, Vector3 fromLocal, Vector3 toLocal, float apex, float rate = 35f)
        {
            const float g = 9.81f;
            Vector3 d = toLocal - fromLocal;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            apex = Mathf.Max(apex, d.y + 0.2f, 0.2f);
            float vy = Mathf.Sqrt(2f * g * apex);
            float tUp = vy / g;
            float tDown = Mathf.Sqrt(2f * (apex - d.y) / g);
            float T = tUp + tDown;
            Vector3 vFlat = flat / T;
            Vector3 v = vFlat + Vector3.up * vy;
            var rot = Quaternion.LookRotation(v.normalized, Vector3.up);
            return NewJet(parent, "Jet_Arc", fromLocal, rot, v.magnitude, T * 1.05f, 0.05f, rate, 1.2f);
        }

        static ParticleSystem NewJet(Transform parent, string name, Vector3 localPos, Quaternion localRot, float speed, float lifetime,
                                     float radius, float rate, float coneAngle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startSpeed = speed;
            main.startLifetime = lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new Color(0.86f, 0.95f, 1f, 0.85f);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.CeilToInt(rate * lifetime * 1.3f) + 10;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = coneAngle; sh.radius = radius;
            if (!GardenKitBuilder.MatJet) GardenKitBuilder.BuildMaterials();
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = GardenKitBuilder.MatJet;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        /// <summary>
        /// Bassin circulaire ou elliptique : margelle pleine (collider maillé, le visiteur ne marche pas dans l'eau)
        /// + surface d'eau légèrement plus haute à l'intérieur. Diamètres en m, hauteur de margelle 0,6 m.
        /// </summary>
        public static void Basin(Transform parent, string name, Vector3 localCenter, float diameterX, float diameterZ, float rimWidth = 0.7f)
        {
            if (!GardenKitBuilder.MatStone) GardenKitBuilder.BuildMaterials();
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localCenter;
            var rim = GardenKitBuilder.Part(PrimitiveType.Cylinder, "Margelle", root.gameObject, new Vector3(0, 0.3f, 0),
                                            new Vector3(diameterX, 0.3f, diameterZ), GardenKitBuilder.MatStone, false);
            var mc = rim.AddComponent<MeshCollider>();
            mc.sharedMesh = rim.GetComponent<MeshFilter>().sharedMesh;
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Couronnement", root.gameObject, new Vector3(0, 0.6f, 0),
                                  new Vector3(diameterX + 0.25f, 0.04f, diameterZ + 0.25f), GardenKitBuilder.MatStoneDark, false);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Eau", root.gameObject, new Vector3(0, 0.62f, 0),
                                  new Vector3(diameterX - rimWidth * 2f, 0.02f, diameterZ - rimWidth * 2f), GardenKitBuilder.MatWater, false);
        }

        /// <summary>Ancre de vanne : posée sur l'allée, orientée vers la fontaine.</summary>
        public static Transform ValveAnchor(Transform fountainRoot, Vector3 localPos, Vector3 lookAtLocal)
        {
            var a = new GameObject(ValveAnchorName).transform;
            a.SetParent(fountainRoot, false);
            a.localPosition = localPos;
            Vector3 dir = lookAtLocal - localPos; dir.y = 0f;
            a.localRotation = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
            return a;
        }

        /// <summary>Petit animal sculpté (grenouille / lézard / tortue) low-poly, tourné vers <paramref name="lookAtLocal"/>.</summary>
        public static Transform Creature(Transform parent, string name, Vector3 localPos, Vector3 lookAtLocal, Material mat, float scale = 1f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            Vector3 dir = lookAtLocal - localPos; dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) t.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Corps", t.gameObject, new Vector3(0, 0.22f, 0) * scale, new Vector3(0.55f, 0.34f, 0.75f) * scale, mat, false);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Tete", t.gameObject, new Vector3(0, 0.36f, 0.38f) * scale, new Vector3(0.36f, 0.28f, 0.34f) * scale, mat, false);
            return t;
        }

        /// <summary>Statue stylisée (socle + drapé + tête), pour Latone, Apollon et les groupes sculptés.</summary>
        public static Transform Statue(Transform parent, string name, Vector3 localPos, float height, Material body, Material pedestal)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            float h = height;
            GardenKitBuilder.Part(PrimitiveType.Cube, "Socle", t.gameObject, new Vector3(0, h * 0.12f, 0), new Vector3(h * 0.38f, h * 0.24f, h * 0.38f), pedestal, false);
            GardenKitBuilder.Part(PrimitiveType.Cylinder, "Drape", t.gameObject, new Vector3(0, h * 0.50f, 0), new Vector3(h * 0.26f, h * 0.26f, h * 0.22f), body, false);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Buste", t.gameObject, new Vector3(0, h * 0.80f, 0), new Vector3(h * 0.22f, h * 0.16f, h * 0.18f), body, false);
            GardenKitBuilder.Part(PrimitiveType.Sphere, "Tete", t.gameObject, new Vector3(0, h * 0.93f, 0), new Vector3(h * 0.11f, h * 0.13f, h * 0.11f), body, false);
            GardenKitBuilder.Part(PrimitiveType.Cube, "Bras_Leve", t.gameObject, new Vector3(h * 0.12f, h * 0.95f, 0), new Vector3(h * 0.05f, h * 0.30f, h * 0.05f), body, false)
                .transform.localRotation = Quaternion.Euler(0, 0, -25f);
            return t;
        }

        /// <summary>Matériau PBR de la bibliothèque d'Alex (S2) s'il existe, sinon repli.</summary>
        public static Material RenduOr(string name, Material fallback)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Rendu/{name}.mat");
            return m ? m : fallback;
        }
    }
}
