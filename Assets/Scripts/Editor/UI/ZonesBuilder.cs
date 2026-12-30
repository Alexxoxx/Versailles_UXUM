using UnityEditor;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S3 — Enzo : toutes les AreaZone du domaine (nom + description historique affichés en haut à gauche du HUD).
    /// Menu : Versailles UXUM/S3 Tapis Vert &amp; Zones/2. Construire le prefab Zones_Domaine
    ///
    /// Boîtes en coordonnées monde (repère commun, prefab posé à l'origine). Priorité : intérieur &gt; détail &gt; jardin.
    /// </summary>
    public static class ZonesBuilder
    {
        public const string PrefabDir = "Assets/Prefabs/Zones";
        public const string PrefabPath = PrefabDir + "/Zones_Domaine.prefab";

        struct Z
        {
            public string name, desc; public Vector3 min, max; public int prio;
            public Z(string n, float x0, float y0, float z0, float x1, float y1, float z1, int p, string d)
            { name = n; min = new Vector3(x0, y0, z0); max = new Vector3(x1, y1, z1); prio = p; desc = d; }
        }

        static readonly Z[] Zones =
        {
            // ---- Château (S3 Alex)
            new Z("Galerie Basse", -38, -1, -20, 38, 6.1f, 0, 10,
                  "Rez-de-chaussée du corps central, sous la Galerie des Glaces. On y entre depuis la Terrasse par les portes du jardin."),
            new Z("Escalier d'honneur nord", 6, -1, -19, 22, 6.5f, -15, 20,
                  "Évoque l'Escalier des Ambassadeurs, chef-d'œuvre de marbres polychromes détruit en 1752. Il mène au Salon de la Guerre."),
            new Z("Escalier de la Reine", -22, -1, -19, -6, 6.5f, -15, 20,
                  "Escalier de marbre qui conduisait aux appartements de la Reine. Il mène au Salon de la Paix."),
            new Z("Grands Appartements", -38, 6.1f, -20, 38, 13.5f, -11, 15,
                  "Enfilade des salons d'apparat où le Roi recevait la Cour, reliée aux deux escaliers d'honneur."),
            new Z("Salon de la Guerre", 34, 6.1f, -11, 38, 13.5f, -1, 20,
                  "Célèbre les victoires de Louis XIV : le grand médaillon de Coysevox montre le Roi à cheval foulant ses ennemis."),
            new Z("Salon de la Paix", -38, 6.1f, -11, -34, 13.5f, -1, 20,
                  "Pendant pacifique du Salon de la Guerre, à l'autre extrémité de la Galerie des Glaces, côté appartements de la Reine."),
            new Z("Galerie des Glaces", -34, 6.1f, -11, 34, 13.5f, -1, 25,
                  "Construite par Hardouin-Mansart de 1678 à 1684 : 357 miroirs en 17 arcades face aux 17 fenêtres sur les jardins. " +
                  "Le Brun en a peint la voûte. Le traité de Versailles y fut signé le 28 juin 1919."),
            // ---- Terrasse et Parterre d'Eau (S1 Arthur)
            new Z("Terrasse du Château", -50, -1, 0, 50, 10, 10, 1,
                  "Point de départ de la grande perspective d'André Le Nôtre, qui file vers l'ouest jusqu'au Grand Canal."),
            new Z("Parterre d'Eau", -50, -1, 10, 50, 10, 80, 1,
                  "Deux vastes miroirs d'eau reflètent la façade. Les bronzes des fleuves et rivières de France bordent les bassins."),
            new Z("Degrés de Latone", -50, -7, 80, 50, 10, 110, 2,
                  "Grand escalier qui descend de la Terrasse vers le Parterre de Latone, en plein dans l'axe du Château."),
            // ---- Latone (S2 Arthur)
            new Z("Bassin de Latone", -50, -7, 110, 50, 6, 230, 1,
                  "D'après les Métamorphoses d'Ovide (frères Marsy, 1668-1670) : Latone, mère d'Apollon et Diane, " +
                  "change en grenouilles et lézards les paysans de Lycie qui l'insultaient."),
            // ---- Parterres du Nord et du Midi, Orangerie (S3 Arthur)
            new Z("Parterre du Nord", 38, -1, -20, 152, 10, 92, 1,
                  "Parterre de broderies sur le côté nord. Les Bassins des Couronnes et la Fontaine de la Pyramide " +
                  "(Girardon, d'après Le Brun) y forment une composition de jets et de nappes."),
            new Z("Parterre du Midi", -142, -1, -20, -38, 10, 92, 1,
                  "Parterre ensoleillé qui domine l'Orangerie et la Pièce d'eau des Suisses ; deux bassins ronds à jet unique."),
            new Z("Cent-Marches", -166, -11, -10, -140, 2, 100, 5,
                  "Deux escaliers monumentaux (103 marches en réalité) qui descendent du Parterre du Midi vers l'Orangerie."),
            new Z("Orangerie", -232, -11, -12, -140, -2, 102, 1,
                  "Bâtie par Hardouin-Mansart (1684-1686). Plus d'un millier d'arbres en caisse y passent l'hiver et sortent " +
                  "au parterre de mai à octobre."),
            // ---- Tapis Vert et Apollon (S3 Enzo)
            new Z("Allée Royale - Tapis Vert", -42, -11, 230, 42, -3, 390, 1,
                  "Large pelouse d'environ 335 m sur 40 m, bordée de statues et de vases, qui relie Latone au Bassin d'Apollon."),
            new Z("Bassin d'Apollon", -62, -11, 390, 62, -3, 512, 1,
                  "Apollon sur son char surgit des eaux pour éclairer le monde (Tuby, d'après Le Brun, 1668-1671). " +
                  "Au-delà s'étend le Grand Canal, long de 1 670 m."),
        };

        [MenuItem("Versailles UXUM/S3 Tapis Vert & Zones/2. Construire le prefab Zones_Domaine")]
        public static GameObject BuildPrefab()
        {
            HudPrefabBuilder.EnsureFolder(PrefabDir);
            var root = new GameObject("Zones_Domaine");
            foreach (var z in Zones)
            {
                var go = new GameObject("Zone - " + z.name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = (z.min + z.max) * 0.5f;
                go.layer = 2; // Ignore Raycast : les triggers ne gênent ni la visée ACTIVATE ni la caméra 3e personne
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = z.max - z.min;
                var area = go.AddComponent<AreaZone>();
                area.areaName = z.name;
                area.description = z.desc;
                area.priority = z.prio;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Versailles_UXUM][S3 Zones] {Zones.Length} zones créées : {PrefabPath}");
            return prefab;
        }
    }
}
