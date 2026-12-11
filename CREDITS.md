# Crédits et licences

## Code

Ce projet est un portage en C# d'**Extreme Tux Racer** (<https://sourceforge.net/projects/extremetuxracer/>),
lui-même dérivé de **Tux Racer** de Sunspire Studios.

- Copyright (C) 1999-2001 Jasmin F. Patry (Tuxracer)
- Copyright (C) 2010-2021 The Extreme Tux Racer Team (voir `docs/ORIGINAL_AUTHORS.txt`)
- Copyright (C) 2026 les contributeurs de tux_racer_csharp

Le code d'origine est sous GNU GPL version 2 **ou (au choix) toute version ultérieure**.
Ce portage est distribué sous **GNU GPL version 3 ou ultérieure** (fichier `LICENSE`).
Chaque fichier C# indique la partie de l'original qu'il transpose (ex. `src/course.cpp`).

## Données reprises du jeu original (dossier `data/`)

Copiées sans modification depuis `extremetuxracer-master/data/`, distribuées avec
le jeu original sous GPL (voir `data/credits.lst` de l'original) :

| Dossier | Contenu | Origine |
|---|---|---|
| `data/courses/default/bunny_hill/` | la piste Bunny Hill (Jasmin Patry) : `course.dim`, `elev.png`, `terrain.png`, `trees.png`, `items.lst`, `preview.png` | `data/courses/default/` |
| `data/terrains/` | textures des sols + `terrains.lst` | `data/terrains/` |
| `data/env/tuxracer/` | ciels (skybox) et `light.lst` des 4 ambiances | `data/env/tuxracer/` |
| `data/objects/` | arbres, harengs, drapeaux, banderoles + `object_types.lst` | `data/objects/` |
| `data/char/tux/shape.lst` | le modèle de Tux (sphères) | `data/char/tux/` |
| `data/sounds/` | ramassage, choc contre un arbre, glisse (neige, glace, rocher) + `sounds.lst` | `data/sounds/` |
| `data/music/` | calmrace et raceintro (K. Schroeder), wonrace1 (Joseph Toscano), lostrace (K. Schroeder) ; voir `data/music/readme` | `data/music/` |
| `data/fonts/` | `pc_20.ttf` (cpicon92, d'après Paper Cuts, GPL), `std.ttf` / `stdbold.ttf` (FreeSans, GNU FreeFont, GPL) | `data/fonts/` |
| `data/textures/` | icônes de l'interface (hareng, chrono, jauges) | `data/textures/` |

Seuls les fichiers `Makefile.am` ont été retirés, et `courses.lst` ne liste plus que Bunny Hill.
Les objectifs de course (harengs et temps) viennent de `data/courses/events.lst`, course `race_bunnyhill`.

## Bibliothèques

- [Raylib-cs](https://github.com/ChrisDill/Raylib-cs) (licence zlib/libpng) et
  [raylib](https://www.raylib.com/) (licence zlib/libpng), compatibles avec la GPL.
