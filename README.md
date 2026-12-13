# Château & Gardens of Versailles — `Versailles_UXUM`

Navigable, interactive low-poly virtual environment of the **Château and Gardens of Versailles**, developed for the **EIT HCID — Programming of User Interfaces** course (UPM).

| | |
|---|---|
| **Chosen space** | Château & Gardens of Versailles (Parterre d'Eau, Degrés & Bassin de Latone, Parterres du Nord & du Midi, Orangerie, Allée Royale / Bassin d'Apollon, and Galerie des Glaces) |
| **Authors** | Alexandre Chauvin ([@Alexxoxx](https://github.com/Alexxoxx)), Arthur Magnette ([@Arty-CPU](https://github.com/Arty-CPU)), Enzo Scandolera ([@KCDoctor](https://github.com/KCDoctor)) |
| **Unity version** | Unity 6 (`6000.6.12f1`), Universal Render Pipeline (URP 3D), target **WebGL** |
| **Repository** | https://github.com/Alexxoxx/Versailles_UXUM |
| **Interactive WebGL build** | *(to be added in Week 4 upon GitHub Pages deployment)* |
| **Schema (PDF)** | *(to be added in Week 4 — `Docs/Schema_Versailles.pdf`)* |

---

## Locomotion

**Technique: continuous walking (WASD / ZQSD + mouse look, Shift to walk faster) with a first-person / third-person toggle (`V`).**
Continuous walking lets visitors feel the real scale of Le Nôtre's perspectives (1 Unity unit = 1 m) and keeps the visit readable in a desktop browser, without the spatial jumps of teleportation; stairs use invisible ramp colliders and there is no head-bob, for comfort.
The third-person view (over-the-shoulder camera, smooth transition, collision against walls, hedges and balustrades) shows the visitor's low-poly avatar against the monuments, while the first-person view favours immersion and precise aiming at the fountain valves.

## Interaction verb: `ACTIVATE` *(to update as S2–S4 complete)*

The visit is built around the single verb **`ACTIVATE`**: aim at each of the **12 fountaineers' valves** and press **E** or **left click** to open the water supply. Visual and audio feedback confirm activation (turning valve wheel, rising water jets, 3D fountain audio, HUD progress update), culminating in a celebratory **Grandes Eaux finale animation** once all 12 fountains are running.

## Interface (HUD)

- **Where am I?**
  - **Top-left area panel**: current zone name, level/altitude, and short historical description.
  - **Top-right minimap**: live top-down view centred on the visitor showing orientation and dry/active fountain markers.
- **What can I do?**
  - **Central reticle & object highlight**: changes state when aiming at an interactive valve.
  - **Action prompt**: displays key (`[E]` / Click) and available action.
  - **Objective tracker (bottom-left)**: progress counter (`x / 12`) listing the 12 fountains.

## Controls

| Action | Key |
|---|---|
| Move | W A S D / Z Q S D / Arrow keys |
| Look | Mouse |
| Walk faster | Hold Shift |
| Toggle 1st / 3rd person view | V |
| Activate valve | E or Left click *(planned S2)* |
| Help | H *(planned S4)* |
| Release mouse / Pause | Esc |

## Project structure & Git workflow

- `Assets/Prefabs/` — modular structural & interactive prefabs (`2 × 2 m` base grid, authored by the group)
- `Assets/Scenes/` — `StarterGarden.unity` (v0.1 baseline) and main Versailles scene
- `Assets/Scripts/` — `Runtime/` (locomotion, interaction, fountains, HUD, finale) and `Editor/` (builder helpers)
- Weekly sprint plan & equal workload split across Alex, Arthur and Enzo: [`ROADMAP.md`](ROADMAP.md)

## Reference plans & Credits / Licences

- **Reference plans** (from course brief):
  - Plan of the Parc de Versailles (Wikimedia Commons): https://commons.wikimedia.org/wiki/File:Parc_de_Versailles.jpg
  - Official Château de Versailles visitor map (2026): https://www.chateauversailles-spectacles.fr/app/uploads/2026/04/PLAN-DE-VISITE-GEM-2026-FR.pdf
- **Structural 3D prefabs & scripts**: authored by the group.
- **Third-party assets**: *(list any third-party textures, sounds or models here with their exact licence as they are added).*

## Use of Generative AI

We used **Antigravity (Google DeepMind)** as an assistant to scaffold the initial v0.1 Unity project setup (`StarterMapBuilder.cs`, `SimpleFirstPersonController.cs`) and organize our weekly collaborative `ROADMAP.md` and `README.md`. All further iterations, architectural modelling, testing and integration are reviewed and adapted by the team.
The Week 1 kit (camera rig & avatar, modular garden kit, HUD & West façade builders, publishing scripts) was drafted with **Claude (Anthropic) via Claude Code**, inspired by our earlier `VersaillesGardens` prototype, then tested, reviewed and merged by the team.
