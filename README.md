# Tux Racer C#

Portage d'[Extreme Tux Racer](https://sourceforge.net/projects/extremetuxracer/) (C++/SFML/OpenGL)
en C# avec [Raylib-cs](https://github.com/ChrisDill/Raylib-cs). Licence GPL v3 ou ultérieure,
voir [CREDITS.md](CREDITS.md) pour les auteurs d'origine et les données reprises.

![En course sur Bunny Hill](docs/screenshot-race.png)

## Ce qui marche

Une piste complète, **Bunny Hill**, jouable du départ à l'arrivée :

- Tux, avec le modèle en sphères de l'original et ses animations (pagayer, freiner, virer, sauter) ;
- la physique de la glisse transposée de `src/physics.cpp` (mêmes forces, frottements par type de sol,
  ressort de la neige, résistance de l'air, même solveur ODE23 à pas adaptatif) ;
- les 23 harengs à ramasser, les 769 arbres (on rebondit dessus), drapeaux et banderoles ;
- le chrono et les objectifs de l'original (bronze 20 harengs en 37 s, argent 22 en 34 s, or 23 en 30 s),
  le score, la ligne d'arrivée avec le freinage final et l'écran de résultats ;
- les figures en l'air (rotation, salto), deux caméras, la pause ;
- sons (harengs, arbres, glisse selon le sol) et musiques de course, de victoire et de défaite ;
- ciel, lumière et brouillard de l'ambiance « sunny ».

Pas encore là : menus, choix du personnage, autres pistes, traces dans la neige, particules,
ombre de Tux, animations de départ et d'arrivée.

## Lancer

### Avec Visual Studio

Ouvrez `TuxRacer.sln` à la racine du dépôt, puis lancez avec F5 (ou Ctrl+F5).
TuxRacer est le seul projet de la solution, c'est donc lui qui démarre. Le jeu
vise .NET 10, ce qui demande **Visual Studio 2026** avec la charge de travail
« Développement .NET Desktop » (ou Rider, ou VS Code avec C# Dev Kit).
Raylib est fourni par le paquet NuGet, que Visual Studio restaure tout seul.

### En ligne de commande

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download). Raylib est fourni par le
paquet NuGet (Windows x64/x86, Linux x64, macOS x64/arm64), rien d'autre à installer.

```sh
git clone https://github.com/10pgs/tux_racer_csharp
cd tux_racer_csharp
dotnet run --project src/TuxRacer -c Release
```

Sous Linux il faut un pilote OpenGL 3.3 (Mesa convient).

## Commandes (celles de l'original)

| Touche | Action |
|---|---|
| ← / → | tourner |
| ↑ | pagayer (accélérer à basse vitesse) |
| ↓ | freiner |
| Espace | sauter : maintenir pour charger, relâcher pour sauter |
| T + flèches en l'air | figures (rotation, salto avant / arrière) |
| 1 / 3 | caméra au-dessus / derrière |
| P | pause |
| R | recommencer |
| Échap | abandonner, puis quitter |
| F6 | brouillard on/off |
| F | images par seconde |
| C | caméra libre (WASD/ZQSD + clic droit) pour explorer |

WASD (ZQSD sur AZERTY) marche aussi pour diriger.

Options pour les tests : `--auto` (pilote automatique), `--fixed-dt` (pas de 1/60 s),
`--behind`, `--frames N --screenshot fichier.png` (capture la N-ième image puis quitte).

## Organisation

```
data/                données du jeu original (voir CREDITS.md)
src/TuxRacer/
  Program.cs           boucle de jeu, commandes, écrans    (src/racing.cpp, src/game_over.cpp)
  Physics.cs           physique de la glisse               (src/physics.cpp)
  CharShape.cs         modèle et animation de Tux          (src/tux.cpp)
  Objects.cs           arbres, harengs, drapeaux           (src/course.cpp, src/course_render.cpp)
  Course.cs            piste, altitude, types de sol       (src/course.cpp)
  RaceCamera.cs        caméras de course                   (src/view.cpp)
  Hud.cs               chrono, harengs, vitesse, objectifs (src/hud.cpp, src/score.cpp)
  Audio.cs             sons et musique                     (src/audio.cpp)
  MathLib.cs           matrices et quaternions             (src/matrices.cpp, src/mathlib.cpp)
  SpList.cs            lecteur des fichiers .lst / .dim    (src/spx.cpp)
  Lighting.cs, Skybox.cs, TerrainShader.cs, TerrainRenderer.cs : rendu du décor (src/env.cpp, quadtree)
  FreeCamera.cs        caméra libre
```
