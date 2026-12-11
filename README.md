# Tux Racer C#

Portage d'[Extreme Tux Racer](https://sourceforge.net/projects/extremetuxracer/) (C++/SFML/OpenGL)
en C# avec [Raylib-cs](https://github.com/ChrisDill/Raylib-cs). Licence GPL v3 ou ultérieure,
voir [CREDITS.md](CREDITS.md) pour les auteurs d'origine et les données reprises.

![The Chinese Wall](docs/screenshot-chinese-wall.png)

## État : étape 1, prototype du terrain

- ouvre une fenêtre Raylib ;
- lit les pistes d'origine (`courses.lst`, `course.dim`, `elev.png`, `terrain.png`) avec les
  mêmes formules que `CCourse::LoadElevMap` / `LoadTerrainMap` ;
- affiche le terrain texturé (un maillage par type de sol, fondu aux frontières),
  le ciel et l'éclairage/brouillard de `light.lst` ;
- caméra libre pour se promener sur les 22 pistes de base.

Pas encore de Tux, de physique, d'objets (arbres, harengs) ni de menus.

## Lancer

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download). Raylib est fourni par le
paquet NuGet (Windows x64/x86, Linux x64, macOS x64/arm64), rien d'autre à installer.

```sh
git clone https://github.com/10pgs/tux_racer_csharp
cd tux_racer_csharp
dotnet run --project src/TuxRacer -c Release
```

Pour ouvrir directement une piste, donnez son dossier ou son numéro :

```sh
dotnet run --project src/TuxRacer -c Release -- chinese_wall
```

Sous Linux il faut un pilote OpenGL 3.3 (Mesa convient).

## Commandes

| Touche | Action |
|---|---|
| WASD (ZQSD sur AZERTY) | avancer, reculer, aller sur les côtés |
| E ou Espace / Q (A sur AZERTY) ou Ctrl | monter / descendre |
| Maj | aller plus vite |
| clic droit + souris, ou flèches | regarder |
| N / P (ou Page suivante / précédente) | piste suivante / précédente |
| L | ambiance : jour, nuageux, soir, nuit |
| F | brouillard on/off |
| R | revenir au départ |
| H | afficher / masquer l'aide |
| Échap | quitter |

Options pour les tests : `--nofog`, `--cam x,y,z,lacet,tangage`, `--screenshot fichier.png`
(capture la 3e image puis quitte).

## Organisation

```
data/              données du jeu original (pistes, sols, ciels)
src/TuxRacer/
  Program.cs         boucle principale, interface
  SpList.cs          lecteur des fichiers .lst / .dim   (src/spx.cpp)
  Course.cs          pistes, altitude, types de sol     (src/course.cpp)
  Lighting.cs        lumières et brouillard             (src/env.cpp)
  Skybox.cs          ciel                               (src/env.cpp)
  TerrainRenderer.cs maillages du terrain               (remplace src/quadtree.cpp)
  TerrainShader.cs   éclairage + brouillard en GLSL     (remplace le pipeline fixe OpenGL)
  FreeCamera.cs      caméra libre du prototype
```
