"""
Ébauche du plan coté de Versailles_UXUM (Phase 1 Moodle) — générée en SVG, sans dépendance (Python 3 standard).

    python Docs/Plan/make_plan.py

Produit dans Docs/Plan/ :
  - Plan_Versailles_ensemble.svg    : domaine visitable complet (zoning, routes, 12 fontaines, limites), mis à jour chaque semaine
  - Plan_Versailles_S1_detail.svg   : zone construite en S1 (Terrasse, Parterre d'Eau, Degrés de Latone) avec cotes

Repère (identique aux scripts Unity, 1 unité Unity = 1 m) :
  x -> nord (à droite sur le plan), z -> ouest (en haut, vers le Grand Canal), façade du Château sur z = 0.
Les éléments "S1" reprennent exactement les coordonnées de TerrasseParterreEauBuilder.cs / FacadeOuestBuilder.cs.
Les zones et fontaines des semaines suivantes sont PROVISOIRES (calées sur le plan officiel et le prototype
VersaillesGardens) : mettre à jour les listes ci-dessous à chaque semaine, version finale dans le PDF de la S4.

Sources : plan du Parc de Versailles (Wikimedia Commons, File:Parc_de_Versailles.jpg) et plan de visite officiel 2026.
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ETAT = "S3"  # dernière semaine intégrée : toutes les positions sont définitives (base du PDF Moodle en S4)
GOLD, INK, PAPER = "#b8892c", "#1d2330", "#fbf8f1"

# (code, nom, (x0, z0, x1, z1), couleur, construit_en_S1)
ZONES = [
    ("Z0", "Château — Galerie Basse / Galerie des Glaces (+6,4 m)", (-38, -20, 38, 0), "#c62828", True),
    ("Z1", "Terrasse du Château (y = 0)", (-50, 0, 50, 10), "#e6c34a", True),
    ("Z2", "Parterre d'Eau (y = 0)", (-50, 10, 50, 80), "#3c8dd6", True),
    ("Z3", "Degrés de Latone (0 → −6 m)", (-50, 80, 50, 110), "#d6553c", True),
    ("Z4", "Bassin & Parterre de Latone (−6 m)", (-50, 110, 50, 230), "#4caf50", True),
    ("Z5", "Parterre du Nord (0 m)", (50, -20, 150, 90), "#00897b", True),
    ("Z6", "Parterre du Midi (0 m)", (-140, -20, -50, 90), "#fb8c00", True),
    ("Z7", "Orangerie via Cent-Marches (−10 m)", (-230, -10, -140, 100), "#8e24aa", True),
    ("Z8", "Allée Royale / Tapis Vert (−10 m)", (-40, 230, 40, 390), "#2e7d32", True),
    ("Z9", "Bassin d'Apollon (−10 m)", (-60, 390, 60, 510), "#1565c0", True),
]

# (numéro, nom, (x, z), position définitive ?)
FOUNTAINS = [
    (1, "Bassin Nord du Parterre d'Eau", (24, 42), True),
    (2, "Bassin Sud du Parterre d'Eau", (-24, 42), True),
    (3, "Bassin de Latone", (0, 138), True),
    (4, "Bassin des Lézards Nord", (30, 197), True),
    (5, "Bassin des Lézards Sud", (-30, 197), True),
    (6, "Bassin de la Couronne Est", (95, 20), True),
    (7, "Bassin de la Couronne Ouest", (95, 70), True),
    (8, "Fontaine de la Pyramide", (128, 45), True),
    (9, "Bassin du Midi Est", (-95, 20), True),
    (10, "Bassin du Midi Ouest", (-95, 70), True),
    (11, "Bassin de l'Orangerie", (-190, 45), True),
    (12, "Bassin d'Apollon", (0, 450), True),
]

# Routes principales (polylignes en m)
def plan_final():
    """Vrai quand toutes les zones sont construites et toutes les fontaines à leur position définitive."""
    return all(z[4] for z in ZONES) and all(f[3] for f in FOUNTAINS)


ROUTES = [
    ("Grand axe Est–Ouest", [(0, 2), (0, 510)]),
    ("Traverse Nord–Sud (Terrasse → Nord / Midi)", [(-140, 45), (150, 45)]),
    ("Cent-Marches → Orangerie", [(-140, 4), (-165, 4), (-190, 45), (-165, 76), (-140, 76)]),
    ("Escaliers d'honneur (Château)", [(6, -17), (22, -17)]),
]

# Éléments construits en S1 (rectangles x0, z0, x1, z1)
S1_POOLS = [(8, 22, 40, 62), (-40, 22, -8, 62)]
S1_STAIRS = (-8, 80, 8, 98)
S1_FACADE = (-38, -1, 38, 0)
S1_TERRACE = (-50, 0, 50, 10)
EDGE_Z, HALF_WIDTH = 80, 50


class Plan:
    def __init__(self, view, scale, margin=(70, 150, 70, 250)):
        self.x0, self.z0, self.x1, self.z1 = view
        self.s = scale
        self.ml, self.mt, self.mr, self.mb = margin
        self.w = (self.x1 - self.x0) * scale + self.ml + self.mr
        self.h = (self.z1 - self.z0) * scale + self.mt + self.mb
        self.out = []

    def P(self, x, z):
        return self.ml + (x - self.x0) * self.s, self.mt + (self.z1 - z) * self.s

    def add(self, s):
        self.out.append(s)

    def rect(self, x0, z0, x1, z1, fill="none", stroke=INK, sw=1, dash=None, op=1.0):
        ax, ay = self.P(min(x0, x1), max(z0, z1))
        bx, by = self.P(max(x0, x1), min(z0, z1))
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<rect x="{ax:.1f}" y="{ay:.1f}" width="{bx - ax:.1f}" height="{by - ay:.1f}" fill="{fill}" '
                 f'fill-opacity="{op}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def line(self, x0, z0, x1, z1, stroke=INK, sw=1, dash=None):
        ax, ay = self.P(x0, z0); bx, by = self.P(x1, z1)
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<line x1="{ax:.1f}" y1="{ay:.1f}" x2="{bx:.1f}" y2="{by:.1f}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def text(self, x, z, t, size=11, fill=INK, anchor="middle", weight="normal", raw=False):
        px, py = (x, z) if raw else self.P(x, z)
        t = t.replace("&", "&amp;").replace("<", "&lt;")
        self.add(f'<text x="{px:.1f}" y="{py:.1f}" font-size="{size}" fill="{fill}" text-anchor="{anchor}" '
                 f'font-weight="{weight}" font-family="Georgia, serif">{t}</text>')

    def circle(self, x, z, r, fill, stroke=INK, dash=None):
        px, py = self.P(x, z)
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="1.2"{d}/>')

    def dim_h(self, x0, x1, z, label, off=0):
        """Cote horizontale (selon x) à l'altitude de plan z."""
        self.line(x0, z, x1, z, GOLD, 1.2)
        for x in (x0, x1):
            px, py = self.P(x, z)
            self.add(f'<line x1="{px:.1f}" y1="{py - 5:.1f}" x2="{px:.1f}" y2="{py + 5:.1f}" stroke="{GOLD}" stroke-width="1.2"/>')
        px, py = self.P((x0 + x1) / 2, z)
        self.text(px, py - 4 + off, label, 11, GOLD, weight="bold", raw=True)

    def dim_v(self, x, z0, z1, label):
        """Cote verticale (selon z) à l'abscisse x."""
        self.line(x, z0, x, z1, GOLD, 1.2)
        for z in (z0, z1):
            px, py = self.P(x, z)
            self.add(f'<line x1="{px - 5:.1f}" y1="{py:.1f}" x2="{px + 5:.1f}" y2="{py:.1f}" stroke="{GOLD}" stroke-width="1.2"/>')
        px, py = self.P(x, (z0 + z1) / 2)
        self.add(f'<text x="{px + 6:.1f}" y="{py + 4:.1f}" font-size="11" fill="{GOLD}" font-weight="bold" '
                 f'font-family="Georgia, serif">{label}</text>')

    def chrome(self, title, subtitle, bar_m):
        # titre
        self.text(self.w / 2, 40, title, 22, INK, weight="bold", raw=True)
        self.text(self.w / 2, 64, subtitle, 13, "#555", raw=True)
        etat = (f"Plan final ({ETAT}) — 1 unité Unity = 1 m — cotes en mètres" if plan_final()
                else f"Ébauche {ETAT} — 1 unité Unity = 1 m — sera finalisée dans le PDF Moodle (S4)")
        self.text(self.w / 2, 84, etat, 12, GOLD, raw=True)
        # orientation (ouest en haut, nord à droite)
        cx, cy = self.w - self.mr - 30, self.mt - 30
        self.add(f'<line x1="{cx}" y1="{cy + 18}" x2="{cx}" y2="{cy - 14}" stroke="{INK}" stroke-width="2" marker-end="url(#arrow)"/>')
        self.text(cx, cy - 20, "O (Grand Canal)", 11, raw=True)
        self.add(f'<line x1="{cx - 16}" y1="{cy + 26}" x2="{cx + 18}" y2="{cy + 26}" stroke="{INK}" stroke-width="2" marker-end="url(#arrow)"/>')
        self.text(cx + 30, cy + 30, "N", 11, raw=True)
        # échelle graphique
        bx, by = self.ml, self.h - self.mb + 40
        seg = bar_m * self.s / 2
        for i in range(2):
            self.add(f'<rect x="{bx + i * seg:.1f}" y="{by}" width="{seg:.1f}" height="8" fill="{INK if i == 0 else PAPER}" stroke="{INK}"/>')
        for i, lab in enumerate((0, bar_m // 2, bar_m)):
            self.text(bx + i * seg, by + 24, f"{lab} m", 11, raw=True)

    def svg(self):
        head = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w:.0f}" height="{self.h:.0f}" '
                f'viewBox="0 0 {self.w:.0f} {self.h:.0f}">'
                f'<defs><marker id="arrow" markerWidth="8" markerHeight="8" refX="6" refY="4" orient="auto">'
                f'<path d="M0,0 L8,4 L0,8 z" fill="{INK}"/></marker></defs>'
                f'<rect width="100%" height="100%" fill="{PAPER}"/>')
        return head + "\n".join(self.out) + "</svg>\n"


def legend(p, items, x, y):
    for i, (kind, color, label) in enumerate(items):
        yy = y + i * 20
        if kind == "zone":
            p.add(f'<rect x="{x}" y="{yy - 10}" width="18" height="12" fill="{color}" fill-opacity="0.35" stroke="{color}"/>')
        elif kind == "zone_prov":
            p.add(f'<rect x="{x}" y="{yy - 10}" width="18" height="12" fill="{color}" fill-opacity="0.12" stroke="{color}" stroke-dasharray="4 3"/>')
        elif kind == "fountain":
            p.add(f'<circle cx="{x + 9}" cy="{yy - 4}" r="6" fill="{color}" stroke="{INK}"/>')
        elif kind == "route":
            p.add(f'<line x1="{x}" y1="{yy - 4}" x2="{x + 18}" y2="{yy - 4}" stroke="{color}" stroke-width="2" stroke-dasharray="6 4"/>')
        p.text(x + 26, yy, label, 11, anchor="start", raw=True)


def draw_s1_built(p, detailed):
    p.rect(*S1_TERRACE, fill="#d8d2c4", stroke="#8a8170", sw=0.8)
    p.rect(*S1_FACADE, fill="#e9dcc0", stroke=INK, sw=2)
    for pool in S1_POOLS:
        p.rect(*pool, fill="#7fb3d5", stroke="#3c6e8f", sw=1.5)
    p.rect(*S1_STAIRS, fill="#cfc6b2", stroke=INK, sw=1)
    if detailed:
        for i in range(1, 20):  # nez de marche tous les 0,9 m
            z = S1_STAIRS[1] + i * 0.9
            p.line(S1_STAIRS[0], z, S1_STAIRS[2], z, "#8a8170", 0.6)
    # balustrade + mur de soutènement au bord de la terrasse (hors escalier)
    for xa, xb in ((-HALF_WIDTH, S1_STAIRS[0]), (S1_STAIRS[2], HALF_WIDTH)):
        p.line(xa, EDGE_Z, xb, EDGE_Z, INK, 3)
    for s in (-1, 1):
        p.line(s * HALF_WIDTH, 0, s * HALF_WIDTH, 110, INK, 2)


def draw_fountains(p, only=None, r=7):
    for n, name, (x, z), final in FOUNTAINS:
        if only and n not in only:
            continue
        p.circle(x, z, r, "#ff8c1a" if final else "#ffffff", dash=None if final else "3 2")
        px, py = p.P(x, z)
        p.text(px, py + 4, str(n), 9 if r < 9 else 11, weight="bold", raw=True)


def plan_ensemble():
    p = Plan((-240, -40, 170, 530), 1.6, margin=(60, 130, 60, 480))
    for code, name, (x0, z0, x1, z1), color, built in ZONES:
        p.rect(x0, z0, x1, z1, fill=color, stroke=color, sw=1.2, dash=None if built else "6 4", op=0.30 if built else 0.10)
        p.text((x0 + x1) / 2, z1 - 6 if z1 - z0 > 20 else (z0 + z1) / 2, code, 11, color, weight="bold")
    for name, pts in ROUTES:
        for (xa, za), (xb, zb) in zip(pts, pts[1:]):
            p.line(xa, za, xb, zb, "#6d4c41", 1.6, "6 4")
    draw_s1_built(p, detailed=False)
    draw_fountains(p, r=7)
    # limite visitable
    p.rect(-232, -22, 152, 512, stroke="#9e9e9e", sw=1, dash="2 4")
    p.text(-228, 505, "limite visitable (bosquets, balustrades, Grand Canal)", 10, "#777", anchor="start")
    p.chrome("Versailles_UXUM — plan d'ensemble", "Zoning, routes et 12 points d'interaction (fontaines)", 100)

    y = p.h - p.mb + 80
    items = [("zone", "#3c8dd6", f"Zone construite (jusqu'à {ETAT}, coordonnées définitives)"),
             ("zone_prov", "#4caf50", "Zone des semaines suivantes (provisoire)"),
             ("fountain", "#ff8c1a", "Fontaine — position définitive"),
             ("fountain", "#ffffff", "Fontaine — position provisoire (*)"),
             ("route", "#6d4c41", "Route principale de visite")]
    if plan_final():  # S3 : plus rien de provisoire
        items = [items[0], items[2], items[4]]
    legend(p, items, p.ml, y)
    y2 = y + 5 * 20 + 16
    p.text(p.ml, y2, "Zones", 12, anchor="start", weight="bold", raw=True)
    for i, (code, name, *_rest) in enumerate(ZONES):
        p.text(p.ml, y2 + 18 + i * 17, f"{code}  {name}", 10.5, anchor="start", raw=True)
    col2 = p.ml + 400
    p.text(col2, y2, "12 fontaines (verbe ACTIVATE)", 12, anchor="start", weight="bold", raw=True)
    for i, (n, name, _pos, final) in enumerate(FOUNTAINS):
        p.text(col2, y2 + 18 + i * 17, f"{n}. {name}{'' if final else ' *'}", 10.5, anchor="start", raw=True)
    return p


def plan_detail():
    p = Plan((-62, -30, 62, 118), 6.0, margin=(70, 130, 70, 230))
    p.rect(-50, 0, 50, 80, fill="#e7e0cf", stroke="none")          # gravier terrasse haute
    p.rect(-50, 80, 50, 110, fill="#ddd5c0", stroke="none")        # palier de Latone (−6 m)
    p.rect(-50, 10, -42, 80, fill="#a5c98a", stroke="none")        # bandes de gazon
    p.rect(42, 10, 50, 80, fill="#a5c98a", stroke="none")
    p.rect(-38, -20, 38, -1, fill="#efe6d2", stroke=INK, sw=1, dash="6 4")  # corps de logis
    p.text(0, -11, "Château — corps central (façade Ouest, 19 travées de 4 m)", 12)
    draw_s1_built(p, detailed=True)
    draw_fountains(p, only={1, 2}, r=11)
    for x, z in ((-10, 78), (10, 78), (-10, 100), (10, 100)):      # vases Médicis
        p.circle(x, z, 4, "#ffffff")

    p.text(0, 5, "TERRASSE (y = 0)", 13, weight="bold")
    p.text(24, 65, "Bassin Nord", 12, "#1f4e6b", weight="bold")
    p.text(-24, 65, "Bassin Sud", 12, "#1f4e6b", weight="bold")
    p.text(0, 45, "PARTERRE D'EAU", 13, weight="bold")
    p.text(0, 104, "PALIER DE LATONE (y = −6)", 13, weight="bold")
    p.text(0, 89, "Degrés de Latone", 11, weight="bold")
    p.text(0, 86.5, "20 marches × 0,30 m", 10)

    # cotes
    p.dim_h(-50, 50, -26, "100 m (x −50 … 50)")
    p.dim_h(8, 40, 19, "32 m")
    p.dim_h(-8, 8, 76, "16 m")
    p.dim_h(-40, -8, 19, "32 m")
    p.dim_v(56, 0, 10, "10 m")
    p.dim_v(56, 10, 80, "70 m")
    p.dim_v(56, 80, 110, "30 m")
    p.dim_v(45.5, 22, 62, "40 m")
    p.dim_v(13, 80, 98, "18 m (dénivelé −6 m)")
    p.text(-58, 80.6, "z = 80", 10, GOLD, anchor="start")
    p.text(-58, 0.6, "z = 0", 10, GOLD, anchor="start")
    p.text(-58, 110.6, "z = 110", 10, GOLD, anchor="start")
    p.chrome("Versailles_UXUM — Terrasse, Parterre d'Eau & Degrés de Latone",
             "Zone construite en Semaine 1 (prefab Terrasse_ParterreEau_Latone) — grille du kit : 2 × 2 m", 20)

    y = p.h - p.mb + 90
    legend(p, [("zone", "#7fb3d5", "Bassin (margelle 0,5 m, eau à +0,34 m)"),
               ("zone", "#cfc6b2", "Escalier + rampe invisible (CharacterController)"),
               ("zone", "#a5c98a", "Gazon"),
               ("fountain", "#ff8c1a", "Fontaines 1–2 (3 jets chacune, sèches au départ)")], p.ml, y)
    p.text(p.ml + 420, y, "Trait épais : balustrade + mur de soutènement de 6 m", 11, anchor="start", raw=True)
    p.text(p.ml + 420, y + 20, "Cercles blancs : vases Médicis", 11, anchor="start", raw=True)
    p.text(p.ml + 420, y + 40, "Coordonnées = TerrasseParterreEauBuilder.cs", 11, anchor="start", raw=True)
    return p


if __name__ == "__main__":
    ancien = os.path.join(HERE, "Plan_Versailles_S1_ensemble.svg")  # renommé en S2
    if os.path.exists(ancien):
        os.remove(ancien)
    for name, plan in (("Plan_Versailles_ensemble.svg", plan_ensemble()),
                       ("Plan_Versailles_S1_detail.svg", plan_detail())):
        path = os.path.join(HERE, name)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(plan.svg())
        print("écrit :", path)
