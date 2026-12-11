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
| `data/courses/default/` | les 22 pistes de base : `course.dim`, `elev.png` (altitude), `terrain.png` (sols), `trees.png`, `items.lst`, `preview.png`, `courses.lst` | `data/courses/default/` |
| `data/terrains/` | textures des sols + `terrains.lst` | `data/terrains/` |
| `data/env/tuxracer/` | ciels (skybox) et `light.lst` (lumières, brouillard) des 4 ambiances | `data/env/tuxracer/` |
| `data/env/etr/` | idem, sans les versions haute résolution `*H.png` (trop lourdes pour le dépôt) | `data/env/etr/` |

Seuls les fichiers `Makefile.am` ont été retirés. Les autres données (Tux, objets,
sons, musique, polices, traductions) seront ajoutées aux étapes suivantes.

## Bibliothèques

- [Raylib-cs](https://github.com/ChrisDill/Raylib-cs) (licence zlib/libpng) et
  [raylib](https://www.raylib.com/) (licence zlib/libpng), compatibles avec la GPL.
