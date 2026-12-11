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
// Une piste jouable de bout en bout : Bunny Hill.
using System.Numerics;
using Raylib_cs;
using TuxRacer;

string dataDir = FindDataDir();
string terrDir = Path.Combine(dataDir, "terrains");

// ---------------------------------------------------------------- options (tests)
string? screenshot = null;   // --screenshot f.png : capture à la fin puis quitte
int maxFrames = 0;           // --frames N : nombre d'images avant la capture
bool autopilot = false;      // --auto : pilote automatique (vise les harengs), course lancée directement
bool fixedDt = false;        // --fixed-dt : pas de 1/60 s, indépendant de la machine
bool behindView = false;     // --behind : caméra derrière Tux (touche 3)
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--screenshot" when i + 1 < args.Length: screenshot = args[++i]; break;
        case "--frames" when i + 1 < args.Length: maxFrames = int.Parse(args[++i]); break;
        case "--auto": autopilot = true; break;
        case "--fixed-dt": fixedDt = true; break;
        case "--behind": behindView = true; break;
    }
}
if (screenshot != null && maxFrames == 0) maxFrames = 3;

// ---------------------------------------------------------------- chargement
var courseInfo = CourseInfo.LoadList(Path.Combine(dataDir, "courses", "default"))[0];
var terrainTypes = TerrainType.LoadList(terrDir);
// events.lst de l'original, course « race_bunnyhill » : [herring] 20 22 23 [time] 37 34 30
var goals = new RaceGoals([20, 22, 23], [37, 34, 30]);

Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint);
Raylib.InitWindow(1280, 720, "Tux Racer C# — Bunny Hill");
Raylib.SetTargetFPS(120);
Raylib.SetExitKey(KeyboardKey.Null);

var shader = new TerrainShader();
var textureCache = new Dictionary<string, Texture2D>();
var course = new CourseTerrain(courseInfo, terrainTypes);
var terrain = new TerrainRenderer(course, terrainTypes, terrDir, shader.Shader, textureCache);
var objects = new CourseObjects(course, Path.Combine(dataDir, "objects"), shader.Shader);
var envDir = Path.Combine(dataDir, "env", "tuxracer", "sunny");
var lighting = Lighting.Load(envDir);
var skybox = new Skybox(envDir);
shader.SetLighting(lighting);
var tux = new CharShape(Path.Combine(dataDir, "char", "tux", "shape.lst"), shader.Shader);
var physics = new Physics(course, terrainTypes, objects);
var raceCam = new RaceCamera();
if (behindView) raceCam.ViewMode = RaceCamera.Mode.Behind;
var freeCam = new FreeCamera();
var hud = new Hud(Path.Combine(dataDir, "fonts", "pc_20.ttf"), Path.Combine(dataDir, "textures"));
var audio = new Audio(Path.Combine(dataDir, "sounds"), Path.Combine(dataDir, "music"));
physics.HerringCollected += () => { audio.Play("pickup1"); audio.Play("pickup2"); audio.Play("pickup3"); };
physics.TreeHit += () => audio.Play("tree_hit");

var startPos = new Vector3(courseInfo.StartX, 0, -courseInfo.StartY);
Console.WriteLine($"{courseInfo.Name} : {objects.Trees.Count} arbres, {objects.HerringTotal} harengs, " +
                  $"{terrain.TriangleCount} triangles");

// ---------------------------------------------------------------- état du jeu
var state = GameState.Intro;
bool fogOn = lighting.FogOn, freeView = false, showFps = false;
double chargeStartTime = 0;
int result = -1, score = 0, frame = 0;

void StartRace()
{
    objects.Reset();
    physics.Init(startPos);
    raceCam.Reset();
    physics.Update(0, tux);
    raceCam.Update(physics, course, 0);
    state = GameState.Racing;
    audio.PlayMusic("calmrace-ks", true);
}

void EndRace(bool aborted)
{
    result = aborted ? -1 : goals.Result(physics.Herring, physics.Time);
    score = RaceGoals.Score(physics.Herring, physics.Time, courseInfo.Length);
    state = GameState.GameOver;
    audio.SetLoop(null);
    audio.PlayMusic(result >= 0 ? "wonrace1-jt" : "lostrace-ks", false);
    Console.WriteLine($"Fin : {physics.Herring} harengs, {physics.Time:0.00} s, score {score}, résultat {result}");
}

// Pose initiale de Tux pour l'écran d'accueil.
physics.Init(startPos);
physics.Update(0, tux);
raceCam.Update(physics, course, 0);
audio.PlayMusic("raceintro-ks", true);
if (autopilot) StartRace();

// ---------------------------------------------------------------- boucle
while (!Raylib.WindowShouldClose())
{
    float dt = fixedDt ? 1 / 60f : Math.Min(Raylib.GetFrameTime(), 0.1f);
    audio.Update();

    // Touches générales
    if (Raylib.IsKeyPressed(KeyboardKey.F6)) fogOn = !fogOn;
    if (Raylib.IsKeyPressed(KeyboardKey.F)) showFps = !showFps;
    if (Raylib.IsKeyPressed(KeyboardKey.C))
    {
        freeView = !freeView;
        if (freeView) { freeCam.Position = raceCam.Position; freeCam.Yaw = MathF.Atan2(raceCam.Dir.X, -raceCam.Dir.Z); freeCam.Pitch = MathF.Asin(raceCam.Dir.Y); }
    }
    if (Raylib.IsKeyPressed(KeyboardKey.One)) raceCam.ViewMode = RaceCamera.Mode.Above;
    if (Raylib.IsKeyPressed(KeyboardKey.Three)) raceCam.ViewMode = RaceCamera.Mode.Behind;

    switch (state)
    {
        case GameState.Intro:
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space)) StartRace();
            if (Raylib.IsKeyPressed(KeyboardKey.Escape)) goto quit;
            break;

        case GameState.Paused:
            if (Raylib.IsKeyPressed(KeyboardKey.P) || Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.Enter))
                state = GameState.Racing;
            break;

        case GameState.GameOver:
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.R))
                StartRace();
            if (Raylib.IsKeyPressed(KeyboardKey.Escape)) goto quit;
            break;

        case GameState.Racing:
            if (Raylib.IsKeyPressed(KeyboardKey.P)) { state = GameState.Paused; audio.SetLoop(null); break; }
            if (Raylib.IsKeyPressed(KeyboardKey.R)) { StartRace(); break; }
            if (Raylib.IsKeyPressed(KeyboardKey.Escape)) { EndRace(true); break; }
            RaceStep(dt);
            break;
    }

    if (freeView) freeCam.Update(dt);

    // ------------------------------------------------------------ rendu
    var fog = lighting.FogColor;
    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color((byte)(fog.X * 255), (byte)(fog.Y * 255), (byte)(fog.Z * 255), (byte)255));
    var cam = freeView ? freeCam.ToCamera3D() : raceCam.ToCamera3D();
    Raylib.BeginMode3D(cam);
    skybox.Draw(cam.Position);
    shader.SetFrame(cam.Position, fogOn);
    shader.SetAlphaCut(0);
    terrain.Draw();
    shader.SetAlphaCut(0.5f);
    objects.Draw(cam.Position);
    shader.SetAlphaCut(0);
    tux.Draw();
    Raylib.EndMode3D();

    DrawOverlay();
    Raylib.EndDrawing();

    if (maxFrames > 0 && ++frame >= maxFrames)
    {
        if (screenshot != null) Raylib.TakeScreenshot(screenshot);
        Console.WriteLine($"Image {frame} : état {state}, pos ({physics.Pos.X:0.0}, {physics.Pos.Y:0.0}, {physics.Pos.Z:0.0}), " +
                          $"{physics.Vel.Length() * 3.6:0} km/h, {physics.Herring} harengs, {physics.Time:0.00} s");
        break;
    }
}
quit:

terrain.Dispose();
objects.Dispose();
tux.Dispose();
skybox.Dispose();
hud.Dispose();
audio.Dispose();
foreach (var t in textureCache.Values) Raylib.UnloadTexture(t);
shader.Dispose();
Raylib.CloseWindow();

// ---------------------------------------------------------------- un pas de course (CRacing::Loop)
void RaceStep(float dt)
{
    const double MaxJumpAmt = 1.0, RollDecay = 0.2, JumpMaxStartHeight = 0.30;
    var p = physics;
    bool airborne = p.Pos.Y > course.FindY(p.Pos.X, p.Pos.Z) + JumpMaxStartHeight;

    bool left = Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A);
    bool right = Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D);
    bool paddle = Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W);
    bool brake = Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S);
    bool charge = Raylib.IsKeyDown(KeyboardKey.Space);
    bool trick = Raylib.IsKeyDown(KeyboardKey.T);
    if (autopilot) Autopilot(out left, out right, out paddle, out brake, out charge);

    // CalcTrickControls
    if (airborne && trick)
    {
        if (left) p.RollLeft = true;
        if (right) p.RollRight = true;
        if (paddle) p.FrontFlip = true;
        if (p.IsBraking) p.BackFlip = true;
    }
    if (p.RollLeft || p.RollRight)
    {
        p.RollFactor += (p.RollLeft ? -1 : 1) * 0.15 * dt / 0.05;
        if (p.RollFactor > 1 || p.RollFactor < -1) { p.RollFactor = 0; p.RollLeft = p.RollRight = false; }
    }
    if (p.FrontFlip || p.BackFlip)
    {
        p.FlipFactor += (p.BackFlip ? -1 : 1) * 0.15 * dt / 0.05;
        if (p.FlipFactor > 1 || p.FlipFactor < -1) { p.FlipFactor = 0; p.FrontFlip = p.BackFlip = false; }
    }

    if (!p.Finish)
    {
        // CalcSteeringControls
        if (left ^ right)
        {
            p.TurnFact = left ? -1 : 1;
            p.TurnAnimation = Math.Clamp(p.TurnAnimation + p.TurnFact * 2 * dt, -1, 1);
        }
        else
        {
            p.TurnFact = 0;
            p.TurnAnimation = dt < RollDecay ? p.TurnAnimation * (1 - dt / RollDecay) : 0;
        }
        if (paddle && !p.IsPaddling) { p.IsPaddling = true; p.PaddleTime = p.Time; }
        p.IsBraking = brake;

        // CalcJumpEnergy
        if (p.JumpCharging) p.JumpAmt = Math.Min(MaxJumpAmt, p.Time - chargeStartTime);
        else if (p.Jumping) p.JumpAmt *= 1 - (p.Time - p.JumpStartTime) / 0.20;
        else p.JumpAmt = 0;
        if (charge && !p.JumpCharging && !p.Jumping) { p.JumpCharging = true; chargeStartTime = p.Time; }
        if (!charge && p.JumpCharging) { p.JumpCharging = false; p.BeginJump = true; }
    }
    else
    {
        // CalcFinishControls : Tux se redresse tout seul après la ligne
        double speed = p.Vel.Length();
        double dirAngle = Math.Atan(p.Vel.X / p.Vel.Z) * 180 / Math.PI;
        if (Math.Abs(dirAngle) > 5 && speed > 5)
        {
            p.TurnFact = Math.Clamp(dirAngle / 20, -1, 1);
            p.TurnAnimation += p.TurnFact * 2 * dt;
        }
        else
        {
            p.TurnFact = 0;
            p.TurnAnimation = dt < RollDecay ? p.TurnAnimation * (1 - dt / RollDecay) : 0;
        }
        raceCam.Distance += dt * 2;   // IncCameraDistance
    }

    // PlayTerrainSound
    if (!airborne)
    {
        var w = new double[terrainTypes.Count];
        course.SurfaceWeights(p.Pos.X, p.Pos.Z, w);
        int idx = Array.FindIndex(w, x => x > 0.5);
        string snd = idx >= 0 ? terrainTypes[idx].Sound : "";
        audio.SetLoop(snd == "" ? null : snd, (float)Math.Min(1, p.Vel.Length() / 10));
    }
    else audio.SetLoop(null);

    bool over = p.Update(dt, tux);
    raceCam.Update(p, course, dt);
    if (!p.Finish) p.Time += dt;
    if (over) EndRace(false);
}

// Pilote automatique pour les tests : vise le hareng le plus proche devant, pagaie en dessous de 40 km/h.
void Autopilot(out bool left, out bool right, out bool paddle, out bool brake, out bool charge)
{
    var p = physics.Pos;
    var target = objects.Items.Where(i => i.Type.Collectable && !i.Collected && i.Pos.Z < p.Z - 2)
                              .OrderBy(i => p.Z - i.Pos.Z).FirstOrDefault();
    float tx = target?.Pos.X ?? courseInfo.Width / 2;
    float dx = tx - p.X;
    float vx = physics.Vel.X;
    float want = Math.Clamp(dx * 0.6f, -6, 6);
    left = vx > want + 0.5f;
    right = vx < want - 0.5f;
    paddle = physics.Vel.Length() < 11;
    brake = false;
    charge = false;
}

// ---------------------------------------------------------------- textes à l'écran
void DrawOverlay()
{
    int w = Raylib.GetScreenWidth(), h = Raylib.GetScreenHeight();
    float s = h / 600f;
    var white = Color.White;
    var shade = new Color(0, 0, 0, 150);

    if (state is GameState.Racing or GameState.Paused) hud.Draw(physics, goals);

    if (state == GameState.Intro)
    {
        Raylib.DrawRectangle(0, (int)(120 * s), w, (int)(360 * s), shade);
        hud.TextCentered(courseInfo.Name, 140 * s, 64 * s, white);
        hud.TextCentered($"par {courseInfo.Author}", 205 * s, 22 * s, new Color(200, 200, 200, 255));
        hud.TextCentered("Ramasse les harengs et descends avant la fin du chrono", 245 * s, 24 * s, white);
        for (int i = 0; i < 3; i++)
            hud.TextCentered($"{RaceGoals.Names[i]} : {goals.Herrings[i]} harengs en {goals.Times[i]} s",
                             (280 + i * 28) * s, 24 * s, RaceGoals.Colors[i]);
        hud.TextCentered("Flèches : diriger, pagayer (haut), freiner (bas)    Espace : sauter (maintenir pour charger)",
                         380 * s, 18 * s, white);
        hud.TextCentered("T + flèches en l'air : figures    1 / 3 : caméra    P : pause    R : recommencer    Échap : abandonner",
                         405 * s, 18 * s, white);
        hud.TextCentered("Appuie sur Entrée pour partir !", 440 * s, 30 * s, RaceGoals.Gold);
    }
    else if (state == GameState.Paused)
    {
        Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 100));
        hud.TextCentered("Pause", h / 2f - 40 * s, 64 * s, white);
        hud.TextCentered("P ou Entrée pour reprendre", h / 2f + 30 * s, 24 * s, white);
    }
    else if (state == GameState.GameOver)
    {
        Raylib.DrawRectangle(0, (int)(130 * s), w, (int)(330 * s), shade);
        string title = result switch
        {
            2 => "Médaille d'or !",
            1 => "Médaille d'argent !",
            0 => "Médaille de bronze !",
            _ => physics.Finish ? "Objectif raté" : "Course abandonnée",
        };
        hud.TextCentered(title, 150 * s, 56 * s, result >= 0 ? RaceGoals.Colors[result] : RaceGoals.DarkRed);
        hud.TextCentered($"Score : {score}", 225 * s, 32 * s, white);
        hud.TextCentered($"Harengs : {physics.Herring} / {objects.HerringTotal}", 270 * s, 28 * s, white);
        hud.TextCentered($"Temps : {Hud.FormatTime(physics.Time)}", 305 * s, 28 * s, white);
        double avg = physics.Time > 0 ? physics.Way / physics.Time * 3.6 : 0;
        hud.TextCentered($"Vitesse moyenne : {avg:0} km/h", 340 * s, 28 * s, white);
        hud.TextCentered("Entrée : rejouer    Échap : quitter", 405 * s, 24 * s, RaceGoals.Gold);
    }

    if (showFps) Raylib.DrawFPS(10, h - 24);
    if (freeView) hud.Text("Caméra libre (C pour revenir)", 10, h - 50, 20, white);
}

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

enum GameState { Intro, Racing, Paused, GameOver }
