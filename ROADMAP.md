# Roadmap & Calendrier collaboratif — Versailles_UXUM

**Cours** : EIT HCID — *Programming of User Interfaces* (UPM)  
**Équipe** : **Alex**, **Arthur**, **Enzo**  
**Période** : **10 décembre → 4 janvier à 22h00** *(fermeture Moodle : **mardi 5 janvier 2027 à 00h00**)*  
**Budget** : **5 h/semaine/personne** sur 4 semaines (**20 h chacun / 60 h au total**, charge strictement égale)

---

## Alignement avec les 7 phases & livrables Moodle UPM

| Phase Moodle | Où elle est réalisée | Livrable attendu |
|---|---|---|
| **1. Choix de l'espace & schéma PDF** | Ébauche S1 → finalisation S4 | Plan à l'échelle (`1 Unity unit = 1 m`), zoning, routes, 12 points d'interaction, liste des prefabs + **2 liens en dernière page** |
| **2. Kit de prefabs modulaires** | S1 → S3 (`Assets/Prefabs/`) | Sols, murs, coins, ouvertures, portes, fenêtres, escaliers/rampes, mobilier — grille **2 × 2 m**, créés par le groupe |
| **3. Construction de la scène** | S1 → S3 (`Assets/Scenes/`) | Assemblage fidèle au schéma PDF, éclairage, matériaux, colliders |
| **4. Locomotion** | S1 (`feat/s1-alex-camera-fp-tp`) | Marche continue + bascule **1re / 3e personne (`V`)**, justifiée en 2–3 lignes dans `README.md` |
| **5. Interaction (1 verbe)** | S2 + S4 | Verbe unique **`ACTIVATE`** (12 vannes de fontaines + feedback visuel/sonore + **animation finale au 12/12**) |
| **6. Interface (HUD)** | S1 + S3 + S4 | Répond à **« Where am I? »** (description haut gauche, minimap haut droite) et **« What can I do? »** (réticule, highlight, prompt, `x / 12`) |
| **7. Publication WebGL & Git** | S4 (avant le 4 janv. 22h) | Build **WebGL** (GitHub Pages) + dépôt Git propre avec commits progressifs des 3 membres + **PDF unique sur Moodle** |

## Règles anti-conflits Unity + Git

- **Hygiène Moodle** : ne jamais committer `Library/`, `Temp/`, `Obj/`, `Logs/` ou `Build/`. Utiliser Git LFS uniquement si vous ajoutez de gros modèles/textures.
- **Organisation stricte** : prefabs dans `Assets/Prefabs/`, scènes dans `Assets/Scenes/`, scripts dans `Assets/Scripts/`.
- **Pas d'édition simultanée de la même scène `.unity`** : chacun travaille dans ses prefabs/scripts sur sa branche `feat/s<num>-<prenom>-<sujet>`, puis ouvre une Pull Request relue avant merge.

---

## Semaine 1 — 10 au 16 décembre : Phase 1 (plan), socle modulaire, caméras & HUD (`v0.2`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s1-alex-camera-fp-tp` | Implémenter la locomotion continue + **bascule 1re / 3e personne (`V`)** avec avatar low-poly simple et collision caméra anti-mur ; rédiger la justification (2–3 lignes) dans `README.md`. | Arthur |
| **Arthur** *(5 h)* | `feat/s1-arthur-plan-kit-parterre-eau` | **Phase 1 & 2** : dresser l'ébauche du plan coté (`1 u = 1 m`, limites visitables) d'après le plan officiel de Versailles, créer `Assets/Prefabs/` (grille 2 m : sols, murets, balustrades, escaliers) et assembler **Terrasse + Parterre d'Eau** (fontaines 1–2) + **Degrés de Latone**. | Enzo |
| **Enzo** *(5 h)* | `feat/s1-enzo-hud-base-facade` | Créer les prefabs modulaires de la **façade Ouest du Château** (fenêtres/portes) et le **HUD** de base (**description de zone en haut à gauche**, **minimap en haut à droite**, compteur `0 / 12`). | Alex |

**Jalon (16 déc.)** : Merge des 3 PR → tag `v0.2-socle`.

---

## Semaine 2 — 17 au 23 décembre : Grandes Eaux, Latone & rendu (`v0.3`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s2-alex-shaders-eau-eclairage` | Améliorer le rendu URP : matériaux PBR (pierre, marbre, or/bronze/fer), shader d'**eau réfléchissante Fresnel**, Volume global URP (ACES Tonemapping, Bloom léger, Vignette), éclairage directionnel & brouillard. | Enzo |
| **Arthur** *(5 h)* | `feat/s2-arthur-latone-lezards` | Construire le **Parterre de Latone**, le **Bassin de Latone** et les **2 Bassins des Lézards** (fontaines 3–5) en prefabs réutilisables avec jets verticaux et en arc. | Alex |
| **Enzo** *(5 h)* | `feat/s2-enzo-interaction-vannes-audio` | Implémenter le verbe **`ACTIVATE`** (`Interactable`, `FountainValve`, réticule réactif, highlight, prompt, `GrandesEauxManager` sur 12 fontaines) + audio 3D (eau, vanne, carillon). | Arthur |

**Jalon (23 déc.)** : Merge des 3 PR → tag `v0.3-grandes-eaux`.

---

## Semaine 3 — 24 au 30 décembre : 12 fontaines complètes & Intérieur du Château (`v0.4`)

**Charge** : 5 h chacun (15 h total)

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s3-alex-galerie-des-glaces` | Ouvrir le portail central du Château : **Galerie Basse**, **Escalier d'Honneur** et **Galerie des Glaces** (fenêtres vitrées sur le Parterre d'Eau, arcades miroirs + `ReflectionProbe`, lustres lumineux, parquet Versailles). | Arthur |
| **Arthur** *(5 h)* | `feat/s3-arthur-nord-midi-orangerie` | Construire le **Parterre du Nord** (**Pyramide** + **2 Couronnes**, fontaines 6–8), le **Parterre du Midi** (fontaines 9–10) et les **Cent-Marches** descendant vers le **Bassin de l'Orangerie** (fontaine 11). | Enzo |
| **Enzo** *(5 h)* | `feat/s3-enzo-tapis-vert-apollon-zones` | Construire le **Tapis Vert (Allée Royale)** visitable et le **Bassin d'Apollon** interactif (fontaine 12) face au Grand Canal ; configurer toutes les **`AreaZone`** (haut gauche) et masquer le toit du château sur la minimap (haut droite). | Alex |

**Jalon (30 déc.)** : Merge des 3 PR → tag `v0.4-12-fontaines`.

---

## Semaine 4 — 31 décembre au 4 janvier (22h00) : Animation finale, WebGL & PDF Moodle (`v1.0`)

**Charge** : 5 h chacun (15 h total) — **Dépôt Moodle impératif avant le 5 janvier à 00h00**

| Membre | Branche Git | Livrables (~5 h) | Relecteur |
|---|---|---|---|
| **Alex** *(5 h)* | `feat/s4-alex-animation-finale` | Implémenter l'**animation finale au 12/12** : crescendo synchronisé des 12 fontaines, feux d'artifice dorés royaux, fanfare et survol panoramique de caméra (passable à tout moment). | Enzo |
| **Arthur** *(5 h)* | `feat/s4-arthur-tests-webgl-deploy` | Écrire les tests PlayMode (12 fontaines, 1re/3e personne, château/escaliers, animation finale), builder en **WebGL** (`nameFilesAsHashes = true`), publier sur **GitHub Pages** et vérifier dans Chrome/Safari. | Alex |
| **Enzo** *(5 h)* | `feat/s4-enzo-pdf-readme-polish` | Finaliser le HUD (aide `H`, contrôles), compléter toutes les rubriques obligatoires du `README.md` (crédits, licences, déclaration IA) et générer le **PDF unique Moodle** (`Schema_Versailles.pdf`) avec plan coté, liste des prefabs et **les 2 liens (WebGL + GitHub) en dernière page**. | Arthur |

**Checklist finale avant dépôt Moodle (4 janv. 22h00)** :
- [ ] Commits progressifs visibles de **Alex**, **Arthur** et **Enzo** sur `main`
- [ ] Aucun dossier `Library/`, `Temp/`, `Obj/`, `Logs/`, `Build/` dans `main`
- [ ] Lien WebGL testé en navigation privée (chargement complet, 12 fontaines + vue 1re/3e personne + animation finale)
- [ ] PDF unique déposé sur Moodle avec schéma à l'échelle, zoning, routes, prefabs et **les 2 liens actifs en dernière page**
