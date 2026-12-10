# Roadmap & Calendrier collaboratif — Versailles_UXUM

**Équipe** : **Alexandre**, **Arthur**, **Enzo**  
**Période** : **10 décembre → 5 janvier** (4 sprints hebdomadaires, ~5 h/semaine/personne ≈ 60 h au total)

## Règles anti-conflits Unity + Git

- **Ne jamais travailler à deux sur le même fichier `.unity` en même temps.** Chacun construit ses éléments dans ses propres **Prefabs** (`Assets/Prefabs/<Zone>/`) et ses propres scripts C#, puis un intégrateur désigné assemble la scène en fin de semaine.
- **Convention de branches** : `feat/s<num>-<prenom>-<sujet>` (ex. `feat/s1-arthur-parterre-eau`).
- **Pull Requests** : 1 PR par personne chaque semaine, relue et validée par un autre membre avant merge dans `main`.

---

## Semaine 1 — 10 au 16 décembre : Architecture de base & Grand Axe (v0.2)

**Objectif** : Passer de la petite esplanade de test à l'axe principal Terrasse + Parterre d'Eau + façade extérieure du Château.

| Membre | Branche Git | Tâches concrètes (~5 h) | Relecteur PR |
|---|---|---|---|
| **Alexandre** | `feat/s1-alex-lighting-shaders` | Mettre en place la charte de matériaux URP (pierre, gravier, pelouse, or, bronze), un premier shader/matériau d'eau réfléchissante et le Volume global URP (ACES Tonemapping, Bloom léger, Vignette). | Arthur |
| **Arthur** | `feat/s1-arthur-parterre-deau` | Construire le kit modulaire sol/margelles/balustrades (grille 2 m) et assembler la **Terrasse** + les **2 bassins du Parterre d'Eau** + l'escalier des **Degrés de Latone**. | Enzo |
| **Enzo** | `feat/s1-enzo-facade-chateau` | Modéliser les travées modulaires de la **façade Ouest du Château** (corps central + ailes Nord/Sud en retrait) et le système d'interaction générique (réticule + touche `E` / clic). | Alexandre |

**Point d'étape (16 déc.)** : Merge des 3 PR → tag `v0.2-grand-axe`.

---

## Semaine 2 — 17 au 23 décembre : Fontaines interactives & Parterre de Latone (v0.3)

**Objectif** : Donner vie aux *Grandes Eaux* (vannes, jets, audio) et ouvrir le niveau bas de Latone.

| Membre | Branche Git | Tâches concrètes (~5 h) | Relecteur PR |
|---|---|---|---|
| **Alexandre** | `feat/s2-alex-fountains-vfx` | Créer les systèmes de jets verticaux et en arc (`FountainJet`), les effets d'eau/brume et le rendu amélioré des bassins (Fresnel + `ReflectionProbe`). | Enzo |
| **Arthur** | `feat/s2-arthur-latone-lezards` | Construire le **Parterre de Latone**, le **Bassin de Latone** (gradins + grenouilles) et les **2 Bassins des Lézards**, reliés aux vannes interactives (`FountainValve`). | Alexandre |
| **Enzo** | `feat/s2-enzo-hud-minimap` | Implémenter le HUD complet (nom de zone `AreaZone`, altitude, prompt d'action, compteur des *Grandes Eaux*), la **minimap** en temps réel et l'audio d'eau/cloches. | Arthur |

**Point d'étape (23 déc.)** : Merge des 3 PR → tag `v0.3-grandes-eaux`.

---

## Semaine 3 — 24 au 30 décembre : Jardins manquants & Intérieur du Château (v0.4)

**Objectif** : Étendre le domaine selon les plans historiques (Nord, Midi/Orangerie, Apollon) et ouvrir l'intérieur du château.

| Membre | Branche Git | Tâches concrètes (~5 h) | Relecteur PR |
|---|---|---|---|
| **Alexandre** | `feat/s3-alex-galerie-des-glaces` | Ouvrir le portail central du château → **Galerie Basse** + **Escalier d'Honneur** → **Galerie des Glaces** (17 fenêtres vitrées, 17 arcades miroirs + `ReflectionProbe`, lustres lumineux, parquet Versailles). | Arthur |
| **Arthur** | `feat/s3-arthur-nord-midi-orangerie` | Ouvrir les grilles latérales : **Parterre du Nord** (Pyramide + 2 Couronnes), **Parterre du Midi** (2 bassins) et descente des **Cent-Marches** vers le **Parterre de l'Orangerie** et son grand bassin. | Enzo |
| **Enzo** | `feat/s3-enzo-tapis-vert-apollon` | Ouvrir la grille Ouest : escalier vers le **Tapis Vert (Allée Royale)** visitable jusqu'au **Bassin d'Apollon** interactif (char d'Apollon + gerbes) face à la perspective du Grand Canal. | Alexandre |

**Point d'étape (30 déc.)** : Merge des 3 PR → tag `v0.4-domaine-complet`.

---

## Semaine 4 — 31 décembre au 5 janvier : Polissage, WebGL, Tests & Rendu (v1.0)

**Objectif** : Stabiliser, optimiser pour le navigateur, tester de bout en bout et livrer la documentation finale.

| Membre | Branche Git | Tâches concrètes (~5 h) | Relecteur PR |
|---|---|---|---|
| **Alexandre** | `feat/s4-alex-polish-lighting` | Passe finale rendu & éclairage (ombres, brouillard atmosphérique, vérification des miroirs et lumières intérieures, correction d'éventuels bugs visuels). | Enzo |
| **Arthur** | `feat/s4-arthur-tests-webgl` | Écrire les tests PlayMode (traversée château, escaliers, activation de toutes les fontaines), configurer le build **WebGL** (fichiers hashés `nameFilesAsHashes = true`) et déployer sur **GitHub Pages**. | Alexandre |
| **Enzo** | `feat/s4-enzo-docs-schema` | Adapter le HUD/minimap (masquage du toit sur la minimap pour voir la Galerie des Glaces), générer les captures finales, le plan PDF (`Schema_Versailles.pdf`) et le rapport/soutenance. | Arthur |

**Livraison finale (5 janvier)** : Merge final + tag `v1.0-rendu` + déploiement WebGL vérifié.
