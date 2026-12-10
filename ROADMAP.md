# Roadmap & Calendrier collaboratif — Versailles_UXUM

**Équipe** : **Alex**, **Arthur**, **Enzo**  
**Période** : **10 décembre → 5 janvier** (4 semaines, **5 h/semaine/personne**, soit **20 h chacun / 60 h au total** à charge égale)

## Cahier des charges cible (v1.0 — 5 janvier)

- **Jardins & Château** : Parterre d'Eau, Degrés & Bassin de Latone, Bassins des Lézards, Parterre du Nord (Pyramide + Couronnes), Parterre du Midi & Orangerie (Cent-Marches), Allée Royale (Tapis Vert) & Bassin d'Apollon, plus façade Ouest et salle intérieure (Galerie Basse → Galerie des Glaces).
- **12 fontaines interactives** : vannes activables à la touche `E` ou au clic gauche (objectif principal : allumer les 12 fontaines).
- **Caméra 1re / 3e personne** : bascule fluide (`V`), avatar low-poly visible en 3e personne et gestion des collisions caméra contre les murs/haies.
- **Interface (HUD)** :
  - **Haut gauche** : nom de la zone, altitude et description historique.
  - **Haut droite** : minimap temps réel centrée sur le visiteur (avec état sec/actif des vannes).
  - **Bas gauche** : suivi de l'objectif `Grandes Eaux (x / 12)`.
- **Animation finale (12/12)** : déclenchée dès que la 12e fontaine est ouverte — crescendo synchronisé de tous les jets, feu d'artifice doré royal au-dessus du domaine, fanfare sonore et survol panoramique de caméra (passable à tout moment).

## Règles anti-conflits Unity + Git

- **Ne jamais éditer la même scène `.unity` en parallèle** : chacun crée ses **Prefabs** (`Assets/Prefabs/<Zone>/`) et ses scripts dans ses dossiers dédiés ; un seul intégrateur par semaine assemble la scène au moment du merge.
- **Branches** : `feat/s<num>-<prenom>-<sujet>` créée depuis `main`.
- **Revue** : chaque PR hebdomadaire est relue et testée par un coéquipier avant merge.

---

## Semaine 1 — 10 au 16 décembre : Base architecturale, rendu & caméras (`v0.2`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s1-alex-camera-fp-tp` | Implémenter la **bascule 1re / 3e personne** (`V`) avec transition lissée, **avatar low-poly** du visiteur (masqué en 1re personne) et raycast anti-traversée de mur pour la caméra 3e personne. | Arthur |
| **Arthur** *(5 h)* | `feat/s1-arthur-terrasse-parterre-eau` | Créer le kit modulaire sol/margelles/balustrades (grille 2 m) et assembler la **Terrasse**, les **2 bassins du Parterre d'Eau** (fontaines 1–2) et les **Degrés de Latone**. | Enzo |
| **Enzo** *(5 h)* | `feat/s1-enzo-hud-base-facade` | Mettre en place le **HUD** de base (**description de zone en haut à gauche**, **minimap en haut à droite**, compteur d'objectifs) et les travées modulaires de la **façade Ouest du Château**. | Alex |

**Jalon (16 déc.)** : Merge des 3 PR → tag `v0.2-socle`.

---

## Semaine 2 — 17 au 23 décembre : Grandes Eaux, Latone & shaders (`v0.3`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s2-alex-shaders-eau-eclairage` | Améliorer le rendu URP : matériaux PBR métalliques (or/bronze/fer), shader d'**eau réfléchissante Fresnel**, Volume global (ACES Tonemapping, Bloom doux, Vignette) et éclairage directionnel + brouillard atmosphérique. | Enzo |
| **Arthur** *(5 h)* | `feat/s2-arthur-latone-lezards` | Construire le **Parterre de Latone**, le **Bassin de Latone** et les **2 Bassins des Lézards** (fontaines 3–5) avec leurs vannes interactives et jets (verticaux + arcs). | Alex |
| **Enzo** *(5 h)* | `feat/s2-enzo-interaction-vannes-audio` | Finaliser le système d'interaction (`Interactable`, `FountainValve`, marqueurs dorés flottants, gestionnaire central `GrandesEauxManager` sur 12 fontaines) et l'audio 3D (eau, cliquetis de vanne, carillon). | Arthur |

**Jalon (23 déc.)** : Merge des 3 PR → tag `v0.3-grandes-eaux`.

---

## Semaine 3 — 24 au 30 décembre : Extension des 12 fontaines & Intérieur du Château (`v0.4`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s3-alex-galerie-des-glaces` | Ouvrir le portail central du château : **Galerie Basse**, **Escalier d'Honneur** et **Galerie des Glaces** (fenêtres vitrées sur le Parterre d'Eau, arcades à miroirs + `ReflectionProbe`, lustres lumineux, parquet Versailles). | Arthur |
| **Arthur** *(5 h)* | `feat/s3-arthur-nord-midi-orangerie` | Construire le **Parterre du Nord** (**Pyramide** + **2 Couronnes**, fontaines 6–8), le **Parterre du Midi** (2 bassins, fontaines 9–10) et les **Cent-Marches** descendant vers le **Bassin de l'Orangerie** (fontaine 11). | Enzo |
| **Enzo** *(5 h)* | `feat/s3-enzo-tapis-vert-apollon-zones` | Construire le **Tapis Vert (Allée Royale)** visitable, le **Bassin d'Apollon** interactif (fontaine 12) face au Grand Canal, et configurer toutes les **`AreaZone`** (descriptions haut gauche) + masquage du toit sur la minimap. | Alex |

**Jalon (30 déc.)** : Merge des 3 PR → tag `v0.4-12-fontaines`.

---

## Semaine 4 — 31 décembre au 5 janvier : Animation finale, tests, WebGL & rendu (`v1.0`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s4-alex-animation-finale` | Implémenter l'**animation de fin (12/12)** : crescendo synchronisé des 12 fontaines, feux d'artifice dorés royaux au-dessus du domaine, fanfare finale et séquence de survol panoramique (avec touche pour reprendre la main). | Enzo |
| **Arthur** *(5 h)* | `feat/s4-arthur-tests-webgl-deploy` | Écrire les tests PlayMode (12 fontaines, bascule 1re/3e personne, traversée château & escaliers, déclenchement final), optimiser et déployer le build **WebGL** (`nameFilesAsHashes = true`) sur GitHub Pages. | Alex |
| **Enzo** *(5 h)* | `feat/s4-enzo-polish-hud-docs` | Polissage final du HUD (écran titre/pause, panneau d'aide avec touche `V`, liste compacte des 12 fontaines), captures finales, génération du plan `Schema_Versailles.pdf` et préparation de la soutenance. | Arthur |

**Livraison finale (5 janvier)** : Merge final → tag `v1.0-rendu` + lien WebGL vérifié.

---

## Synthèse de la répartition (égalité stricte)

| Membre | Total heures | Domaines principaux |
|---|---|---|
| **Alex** | **20 h** (4 × 5 h) | Caméra 1re/3e personne & avatar · Shaders/eau/éclairage · Intérieur Galerie des Glaces · Animation finale 12/12 |
| **Arthur** | **20 h** (4 × 5 h) | Kit modulaire · Parterre d'Eau · Latone & Lézards · Parterres Nord, Midi & Orangerie · Tests PlayMode & déploiement WebGL |
| **Enzo** | **20 h** (4 × 5 h) | Façade du Château · HUD (haut gauche / haut droite) · Système d'interaction & audio · Tapis Vert, Apollon & `AreaZone` · Polish final & documentation |
