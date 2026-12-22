using UnityEngine;
using UnityEngine.UI;

namespace VersaillesUXUM
{
    /// <summary>
    /// HUD de base (S1 — Enzo), généré entièrement par code au démarrage (aucun asset UI tiers) :
    ///   - Haut gauche  : nom de la zone (AreaZone), altitude, description historique.
    ///   - Haut droite  : minimap temps réel centrée sur le visiteur (RenderTexture de MinimapCamera) + flèche d'orientation.
    ///   - Bas gauche   : objectif « Grandes Eaux (x / 12) ».
    ///   - Centre       : réticule (point ; anneau doré quand un objet ACTIVATE est visé) + prompt « [E] / Clic ».
    ///
    /// S2 : branché sur GrandesEauxManager (compteur x / 12, toasts, carillons) et PlayerInteractor (prompt, réticule).
    ///
    /// API stable pour les semaines suivantes :
    ///   HudController.Instance.SetObjective(running, total)   // S2 : appelé par GrandesEauxManager
    ///   HudController.Instance.Toast(message, seconds)        // messages courts (fontaine ouverte…)
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public static HudController Instance { get; private set; }

        [Header("Références (auto-détectées si vides)")]
        public Transform player;
        public MinimapCamera minimapCamera;

        [Header("Altitude")]
        [Tooltip("Altitude affichée = y du visiteur - referenceY (0 = niveau de la terrasse).")]
        public float referenceY = 0f;

        [Header("Objectif")]
        public int objectiveTotal = 12;

        [Header("Zone par défaut")]
        public string defaultAreaName = "Domaine de Versailles";
        [TextArea] public string defaultAreaDescription = "Explorez les jardins d'André Le Nôtre et rendez vie aux Grandes Eaux.";

        static readonly Color Gold = new Color(0.86f, 0.71f, 0.33f);
        static readonly Color Ink = new Color(0.06f, 0.08f, 0.12f, 0.72f);
        static readonly Color Paper = new Color(0.97f, 0.95f, 0.90f);
        static readonly Color WaterBlue = new Color(0.45f, 0.82f, 1f);

        Font font;
        Sprite dot, ring, arrow, square;
        Text areaTitle, areaAltitude, areaDesc, objectiveText, toastText, promptText;
        Image areaBar, objectiveFill, reticle;
        CanvasGroup areaGroup, toastGroup, promptGroup;
        AudioSource uiAudio;
        RectTransform mapArrow;
        RenderTexture minimapTexture;

        AreaZone[] zones = new AreaZone[0];
        AreaZone currentZone;
        bool zoneInitialised;
        int running;
        float areaFlash, toastTimer, zoneRefreshTimer;

        void Awake()
        {
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dot = MakeSprite(64, (x, y) => Disc(x, y, 30f));
            ring = MakeSprite(64, (x, y) => Disc(x, y, 30f) * Mathf.Clamp01(Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) - 23.5f));
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            arrow = MakeSprite(64, Arrow);
            square = MakeSprite(4, (x, y) => 1f);
            BuildCanvas();
        }

        void Start()
        {
            if (!player)
            {
                var cc = FindAnyObjectByType<CharacterController>();
                if (cc) player = cc.transform;
            }
            if (!minimapCamera) minimapCamera = GetComponentInChildren<MinimapCamera>(true);
            if (minimapCamera && !minimapCamera.target) minimapCamera.target = player;
            RefreshZones();
            GrandesEauxManager.Changed += OnFountainChanged;
            GrandesEauxManager.Completed += OnCompleted;
            SetObjective(GrandesEauxManager.Running, GrandesEauxManager.Target);
        }

        void OnDestroy()
        {
            GrandesEauxManager.Changed -= OnFountainChanged;
            GrandesEauxManager.Completed -= OnCompleted;
            if (Instance == this) Instance = null;
            if (minimapTexture) minimapTexture.Release();
        }

        void Update()
        {
            // Les zones peuvent être ajoutées par des prefabs instanciés plus tard : rafraîchissement léger.
            zoneRefreshTimer -= Time.unscaledDeltaTime;
            if (zoneRefreshTimer <= 0f) { RefreshZones(); zoneRefreshTimer = 2f; }

            UpdateArea();
            UpdatePrompt();
            if (player && mapArrow) mapArrow.localEulerAngles = new Vector3(0, 0, -player.eulerAngles.y);

            toastTimer -= Time.deltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastTimer);
            areaFlash = Mathf.MoveTowards(areaFlash, 0f, Time.deltaTime * 0.6f);
            areaBar.color = Color.Lerp(Gold, Color.white, areaFlash);
            areaGroup.alpha = Mathf.MoveTowards(areaGroup.alpha, 1f, Time.deltaTime * 2f);
        }

        // ------------------------------------------------------------------ API publique

        public void SetObjective(int runningCount, int total)
        {
            running = Mathf.Clamp(runningCount, 0, Mathf.Max(total, 0));
            objectiveTotal = total;
            bool done = total > 0 && running >= total;
            objectiveText.text = $"GRANDES EAUX   <color=#{(done ? "7fd4ff" : "dcb554")}>({running} / {total})</color>";
            var fr = objectiveFill.rectTransform;
            fr.anchorMax = new Vector2(total > 0 ? (float)running / total : 0f, 1f);
            objectiveFill.color = done ? WaterBlue : Gold;
        }

        public void Toast(string message, float seconds = 3f)
        {
            toastText.text = message;
            toastTimer = seconds;
        }

        public string CurrentAreaName => currentZone ? currentZone.areaName : defaultAreaName;

        // ------------------------------------------------------------------ S2 : ACTIVATE (réticule, prompt, objectif)

        void UpdatePrompt()
        {
            var it = PlayerInteractor.Instance;
            var target = it ? it.Current : null;
            bool show = target && it.InputActive;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, show ? 1f : 0f, Time.deltaTime * 8f);
            if (show)
            {
                string state = target is FountainValve v ? (v.IsOpen ? "  <color=#7fd4ff>(active)</color>" : "  <color=#ffb35c>(sèche)</color>") : "";
                promptText.text = target.CanInteract
                    ? $"<color=#dcb554><b>[E]</b> ou <b>Clic</b></color>   {target.ActionLabel}\n<size=20>{target.displayName}{state}</size>"
                    : $"<i>Le volant tourne…</i>\n<size=20>{target.displayName}{state}</size>";
            }
            reticle.sprite = target ? ring : dot;
            reticle.rectTransform.sizeDelta = Vector2.one * (target ? 34f : 8f);
            reticle.color = target ? Gold : new Color(1f, 1f, 1f, 0.85f);
        }

        void OnFountainChanged(FountainSlot slot)
        {
            SetObjective(GrandesEauxManager.Running, GrandesEauxManager.Target);
            if (!slot || GrandesEauxManager.IsCompleted) return;
            int n = GrandesEauxManager.Running, total = GrandesEauxManager.Target;
            if (slot.IsRunning)
            {
                Toast($"{slot.displayName} s'anime  ({n} / {total})", 3.5f);
                uiAudio.PlayOneShot(Sons.Carillon, 0.7f);
            }
            else Toast($"{slot.displayName} est à nouveau sèche  ({n} / {total})", 3f);
        }

        void OnCompleted()
        {
            SetObjective(GrandesEauxManager.Running, GrandesEauxManager.Target);
            Toast("<b>Les Grandes Eaux du Roi sont ouvertes !</b>\n<size=24>Les 12 fontaines jouent, comme pour les promenades de Louis XIV.</size>", 7f);
            uiAudio.PlayOneShot(Sons.GrandCarillon, 0.85f);
        }

        // ------------------------------------------------------------------ zone & altitude (haut gauche)

        void RefreshZones() => zones = FindObjectsByType<AreaZone>();

        void UpdateArea()
        {
            if (!player) return;
            Vector3 p = player.position;
            AreaZone best = null;
            foreach (var z in zones)
                if (z && z.isActiveAndEnabled && z.Contains(p) && (best == null || z.priority > best.priority)) best = z;

            if (best != currentZone || !zoneInitialised)
            {
                zoneInitialised = true;
                currentZone = best;
                areaTitle.text = best ? best.areaName : defaultAreaName;
                areaDesc.text = best ? best.description : defaultAreaDescription;
                areaFlash = 1f;
                areaGroup.alpha = 0.25f;
            }
            float alt = p.y - referenceY;
            areaAltitude.text = $"Altitude {alt:+0.0;-0.0;0.0} m  ·  {(Mathf.Abs(alt) < 0.8f ? "niveau de la terrasse" : alt < 0 ? "sous la terrasse" : "au-dessus de la terrasse")}";
        }

        // ------------------------------------------------------------------ construction du canvas

        void BuildCanvas()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.GetComponent<RectTransform>();

            // --- Haut gauche : où suis-je ?
            var area = Panel(root, "Zone", new Vector2(0, 1), new Vector2(30, -30), new Vector2(620, 160));
            areaGroup = area.gameObject.AddComponent<CanvasGroup>();
            areaBar = Img(area, "Barre", square, Gold, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 0));
            areaTitle = Label(area, "Nom", "", 34, Paper, new Vector2(24, -12), new Vector2(580, 44), FontStyle.Bold);
            areaAltitude = Label(area, "Altitude", "", 17, Gold, new Vector2(24, -56), new Vector2(580, 24));
            areaDesc = Label(area, "Description", "", 17, new Color(0.88f, 0.88f, 0.86f), new Vector2(24, -82), new Vector2(580, 72));

            // --- Haut droite : minimap
            var map = Panel(root, "Minimap", new Vector2(1, 1), new Vector2(-30, -30), new Vector2(300, 330));
            Label(map, "Orientation", "O  ·  vers le Grand Canal", 15, Gold, new Vector2(0, -6), new Vector2(300, 22)).alignment = TextAnchor.MiddleCenter;
            var raw = new GameObject("Carte", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(map, false);
            var rt = raw.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -32); rt.sizeDelta = new Vector2(270, 270);
            raw.raycastTarget = false;
            var mapCam = minimapCamera ? minimapCamera : GetComponentInChildren<MinimapCamera>(true);
            if (mapCam)
            {
                minimapTexture = new RenderTexture(512, 512, 16) { name = "Minimap RT", antiAliasing = 2 };
                mapCam.GetComponent<Camera>().targetTexture = minimapTexture;
                raw.texture = minimapTexture;
            }
            else raw.color = new Color(0.1f, 0.14f, 0.12f);
            mapArrow = Img(rt, "Visiteur", arrow, Gold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26)).rectTransform;
            Label(map, "Legende", "<color=#ff8c1a>orange</color> = vanne sèche    <color=#4dccff>bleu</color> = active", 14, Paper, new Vector2(0, -306), new Vector2(300, 20)).alignment = TextAnchor.MiddleCenter;

            // --- Bas gauche : objectif
            var obj = Panel(root, "Objectif", new Vector2(0, 0), new Vector2(30, 30), new Vector2(420, 86));
            objectiveText = Label(obj, "Texte", "", 22, Paper, new Vector2(20, -12), new Vector2(380, 30), FontStyle.Bold);
            Label(obj, "Consigne", "Ouvrez les vannes des fontainiers (marqueurs dorés)", 14, new Color(0.8f, 0.8f, 0.78f), new Vector2(20, -42), new Vector2(380, 20));
            var track = Img(obj, "Jauge", square, new Color(1, 1, 1, 0.12f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(-40, 6));
            objectiveFill = Img(track.rectTransform, "Remplissage", square, Gold, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);

            // --- Centre : réticule + prompt ACTIVATE (bas centre)
            reticle = Img(root, "Reticule", dot, new Color(1, 1, 1, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
            var prompt = Panel(root, "Prompt", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(660, 86));
            promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            promptGroup.alpha = 0;
            promptText = Label(prompt, "Texte", "", 26, Paper, Vector2.zero, new Vector2(660, 86));
            promptText.alignment = TextAnchor.MiddleCenter;

            // --- Messages courts
            var toast = new GameObject("Toast", typeof(RectTransform)).GetComponent<RectTransform>();
            toast.SetParent(root, false);
            toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1); toast.pivot = new Vector2(0.5f, 1);
            toast.anchoredPosition = new Vector2(0, -190); toast.sizeDelta = new Vector2(1100, 110);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0;
            toastText = Label(toast, "Texte", "", 30, Paper, Vector2.zero, new Vector2(1100, 110));
            toastText.alignment = TextAnchor.MiddleCenter;
            var sh = toastText.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(2, -2);
        }

        // ------------------------------------------------------------------ helpers UI

        RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = Ink; img.raycastTarget = false;
            return r;
        }

        Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return img;
        }

        Text Label(RectTransform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos;
            r.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.fontStyle = style;
            t.alignment = TextAnchor.UpperLeft;
            t.text = text; t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static float Disc(float x, float y, float r)
        {
            float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
            return Mathf.Clamp01(r - d + 0.5f);
        }

        static float Arrow(float x, float y)
        {
            float u = (x - 31.5f) / 31.5f, v = y / 63f;
            float half = (1 - v) * 0.85f;
            bool inside = Mathf.Abs(u) <= half && v >= 0.05f && !(v < 0.35f && Mathf.Abs(u) < (0.35f - v) * 1.2f);
            return inside ? 1f : 0f;
        }

        static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1, 1, 1, alpha(x, y));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }
    }
}
