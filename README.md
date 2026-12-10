# Versailles_UXUM

Projet collaboratif Unity 6 (URP) de modélisation et visite interactive du **Château et des Jardins de Versailles**, développé par **Alexandre**, **Arthur** et **Enzo** du **10 décembre au 5 janvier**.

## État actuel — Jalons v0.1 (Base de départ)

- Scène [`Assets/Scenes/StarterGarden.unity`](Assets/Scenes/StarterGarden.unity) générable depuis le menu **Versailles UXUM > Build Starter Map (v0.1)** :
  - Esplanade de départ `40 × 40 m` bordée de murets en pierre
  - 1 fontaine centrale simple avec jet d'eau animé (`ParticleSystem`)
  - 4 topiaires d'angle et 2 bancs en pierre
  - Contrôleur première personne (`SimpleFirstPersonController.cs`, compatible Input System : ZQSD/WASD + souris + Shift, Échap pour libérer le curseur)
- Pipeline : **Unity 6 (`6000.6.12f1`) — URP 3D**.

## Organisation Git du trio

Voir le calendrier détaillé semaine par semaine dans [`ROADMAP.md`](ROADMAP.md) :

1. `main` reste toujours compilable et jouable.
2. Chaque membre crée sa branche hebdomadaire depuis `main` (`feat/s1-alex-...`, `feat/s1-arthur-...`, `feat/s1-enzo-...`).
3. Chaque fin de semaine, ouverture d'une **Pull Request** relue par au moins un coéquipier avant merge.
4. Pour éviter les conflits sur les scènes YAML Unity, chaque zone majeure est isolée dans un **Prefab** ou un **script de construction modulaire** dédié.
