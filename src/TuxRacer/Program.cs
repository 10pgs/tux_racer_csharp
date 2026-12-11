// Tux Racer C# — portage d'Extreme Tux Racer en C# avec Raylib-cs.
// Copyright (C) 1999-2001 Jasmin F. Patry (Tuxracer)
// Copyright (C) 2010-2021 Extreme Tux Racer Team
// Copyright (C) 2026 contributeurs de tux_racer_csharp
//
// Ce programme est un logiciel libre : vous pouvez le redistribuer et/ou le modifier
// selon les termes de la GNU General Public License publiée par la Free Software
// Foundation, version 3 ou (à votre choix) toute version ultérieure.
// Il est distribué SANS AUCUNE GARANTIE. Voir le fichier LICENSE.
//
// Étape 1 du portage : ouvrir une fenêtre, charger une piste d'origine et
// afficher son terrain avec une caméra libre.
using System.Numerics;
using Raylib_cs;
using TuxRacer;

string dataDir = FindDataDir();
string groupDir = Path.Combine(dataDir, "courses", "default");
string terrDir = Path.Combine(dataDir, "terrains");
string[] lightModes = ["sunny", "cloudy", "evening", "night"];

var courses = CourseInfo.LoadList(groupDir);
var terrainTypes = TerrainType.LoadList(terrDir);

// Argument facultatif : nom du dossier de la piste (ex. "bunny_hill") ou numéro.
int courseIdx = 0;
string? screenshot = null;   // --screenshot fichier.png : capture puis quitte (tests)
float[]? camArg = null;        // --cam x,y,z,lacet,tangage : position de caméra initiale
bool noFogArg = false;         // --nofog
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--screenshot" && i + 1 < args.Length) { screenshot = args[++i]; continue; }
    if (args[i] == "--cam" && i + 1 < args.Length)
    {
        camArg = args[++i].Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        continue;
    }
    if (args[i] == "--nofog") { noFogArg = true; continue; }
    int found = courses.FindIndex(c => Path.GetFileName(c.Dir) == args[i]);
    if (found >= 0) courseIdx = found;
    else if (int.TryParse(args[i], out int n) && n >= 0 && n < courses.Count) courseIdx = n;
    else Console.WriteLine($"Piste inconnue : {args[i]}");
}

Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint);
Raylib.InitWindow(1280, 720, "Tux Racer C# — prototype terrain");
Raylib.SetTargetFPS(120);
Raylib.SetExitKey(KeyboardKey.Escape);

var shader = new TerrainShader();
var textureCache = new Dictionary<string, Texture2D>();
var camera = new FreeCamera();
int lightIdx = 0;
bool fogOn = true;
bool showHelp = true;

CourseTerrain course = null!;
TerrainRenderer renderer = null!;
Skybox skybox = null!;
Lighting lighting = null!;

void LoadEnv()
{
    skybox?.Dispose();
    var env = course.Info.Env;
    var envDir = Path.Combine(dataDir, "env", env, lightModes[lightIdx]);
    if (!Directory.Exists(envDir)) envDir = Path.Combine(dataDir, "env", "tuxracer", lightModes[lightIdx]);
    lighting = Lighting.Load(envDir);
    fogOn = lighting.FogOn;
    skybox = new Skybox(envDir);
    shader.SetLighting(lighting);
}

void LoadCourse(int idx)
{
    renderer?.Dispose();
    course = new CourseTerrain(courses[idx], terrainTypes);
    renderer = new TerrainRenderer(course, terrainTypes, terrDir, shader.Shader, textureCache);
    LoadEnv();
    ResetCamera();
    Console.WriteLine($"Piste « {course.Info.Name} » : grille {course.Nx}x{course.Ny}, " +
                      $"{course.Info.Width}x{course.Info.Length} m, {renderer.TriangleCount} triangles");
}

void ResetCamera()
{
    // Point de départ de l'original : (startx, -starty), un peu au-dessus et en arrière.
    float x = course.Info.StartX, z = -course.Info.StartY + 6;
    camera.Position = new Vector3(x, course.HeightAt(x, z) + 4, z);
    camera.Yaw = 0;
    camera.Pitch = -0.35f;
}

LoadCourse(courseIdx);
if (noFogArg) fogOn = false;
if (camArg is { Length: 5 })
{
    camera.Position = new Vector3(camArg[0], camArg[1], camArg[2]);
    camera.Yaw = camArg[3];
    camera.Pitch = camArg[4];
}
int frame = 0;

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();
    camera.Update(dt);

    if (Raylib.IsKeyPressed(KeyboardKey.N) || Raylib.IsKeyPressed(KeyboardKey.PageDown))
        LoadCourse(courseIdx = (courseIdx + 1) % courses.Count);
    if (Raylib.IsKeyPressed(KeyboardKey.P) || Raylib.IsKeyPressed(KeyboardKey.PageUp))
        LoadCourse(courseIdx = (courseIdx + courses.Count - 1) % courses.Count);
    if (Raylib.IsKeyPressed(KeyboardKey.L)) { lightIdx = (lightIdx + 1) % lightModes.Length; LoadEnv(); }
    if (Raylib.IsKeyPressed(KeyboardKey.F)) fogOn = !fogOn;
    if (Raylib.IsKeyPressed(KeyboardKey.R)) ResetCamera();
    if (Raylib.IsKeyPressed(KeyboardKey.H) || Raylib.IsKeyPressed(KeyboardKey.F1)) showHelp = !showHelp;

    var fog = lighting.FogColor;
    var clear = new Color((byte)(fog.X * 255), (byte)(fog.Y * 255), (byte)(fog.Z * 255), (byte)255);

    Raylib.BeginDrawing();
    Raylib.ClearBackground(clear);
    var cam = camera.ToCamera3D();
    Raylib.BeginMode3D(cam);
    skybox.Draw(camera.Position);
    shader.SetFrame(camera.Position, fogOn);
    renderer.Draw();
    Raylib.EndMode3D();

    // Interface
    Raylib.DrawRectangle(8, 8, 540, showHelp ? 222 : 52, new Color(0, 0, 0, 140));
    Raylib.DrawText($"{course.Info.Name}  ({courseIdx + 1}/{courses.Count})", 18, 16, 20, Color.White);
    Raylib.DrawText($"{Raylib.GetFPS()} FPS   env {course.Info.Env}/{lightModes[lightIdx]}   brouillard {(fogOn ? "oui" : "non")}",
                    18, 40, 10, Color.LightGray);
    if (showHelp)
    {
        string[] help =
        [
            "WASD (ZQSD en AZERTY) : avancer / reculer / côtés",
            "E ou Espace : monter    Q (A en AZERTY) ou Ctrl : descendre",
            "Maj : plus vite    clic droit + souris ou flèches : regarder",
            "N / P : piste suivante / précédente",
            "L : lumière (jour, nuageux, soir, nuit)    F : brouillard",
            "R : retour au départ    H : aide    Échap : quitter",
        ];
        for (int i = 0; i < help.Length; i++) Raylib.DrawText(help[i], 18, 66 + i * 24, 16, Color.White);
    }
    Raylib.EndDrawing();

    if (screenshot != null && ++frame == 3)
    {
        Raylib.TakeScreenshot(screenshot);
        break;
    }
}

renderer.Dispose();
skybox.Dispose();
foreach (var t in textureCache.Values) Raylib.UnloadTexture(t);
shader.Dispose();
Raylib.CloseWindow();

static string FindDataDir()
{
    // data/ est copié à côté de l'exécutable ; sinon on remonte jusqu'à la racine du dépôt.
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
    {
        var candidate = Path.Combine(dir.FullName, "data");
        if (Directory.Exists(Path.Combine(candidate, "courses"))) return candidate;
    }
    throw new DirectoryNotFoundException("Dossier data/ introuvable.");
}
