// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Sons et musique : équivalent simplifié de src/audio.cpp (sounds.lst, racing_themes.lst).
using Raylib_cs;

namespace TuxRacer;

public sealed class Audio : IDisposable
{
    readonly Dictionary<string, Sound> sounds = new();
    readonly Dictionary<string, float> volumes = new();
    readonly Dictionary<string, Music> music = new();
    Music? current;
    string? loopName;
    public bool Enabled { get; }

    public Audio(string soundDir, string musicDir)
    {
        Raylib.InitAudioDevice();
        Enabled = Raylib.IsAudioDeviceReady();
        if (!Enabled) { Console.WriteLine("Audio indisponible : le jeu continue sans son."); return; }

        foreach (var rec in SpList.Load(Path.Combine(soundDir, "sounds.lst")))
        {
            var path = Path.Combine(soundDir, SpList.Str(rec, "file"));
            if (!File.Exists(path)) continue;
            var s = Raylib.LoadSound(path);
            var name = SpList.Str(rec, "name");
            volumes[name] = SpList.Float(rec, "vol", 1);
            Raylib.SetSoundVolume(s, volumes[name]);
            sounds[name] = s;
        }
        foreach (var f in Directory.GetFiles(musicDir, "*.ogg"))
        {
            var m = Raylib.LoadMusicStream(f);
            music[Path.GetFileNameWithoutExtension(f)] = m;
        }
    }

    public void Play(string name)
    {
        if (Enabled && sounds.TryGetValue(name, out var s)) Raylib.PlaySound(s);
    }

    /// <summary>Son de glisse en boucle selon le sol (PlayTerrainSound) ; null pour couper.</summary>
    public void SetLoop(string? name, float volumeFactor = 1)
    {
        if (!Enabled) return;
        if (name != loopName && loopName != null && sounds.TryGetValue(loopName, out var old)) Raylib.StopSound(old);
        loopName = name;
        if (name == null || !sounds.TryGetValue(name, out var s)) return;
        Raylib.SetSoundVolume(s, Math.Min(1, volumes[name] * volumeFactor));
        if (!Raylib.IsSoundPlaying(s)) Raylib.PlaySound(s);
    }

    public void PlayMusic(string name, bool loop)
    {
        if (!Enabled) return;
        if (current is Music c) Raylib.StopMusicStream(c);
        current = null;
        if (!music.TryGetValue(name, out var m)) return;
        m.Looping = loop;
        Raylib.PlayMusicStream(m);
        current = m;
    }

    public void Update()
    {
        if (Enabled && current is Music m) Raylib.UpdateMusicStream(m);
    }

    public void Dispose()
    {
        if (!Enabled) { Raylib.CloseAudioDevice(); return; }
        foreach (var s in sounds.Values) Raylib.UnloadSound(s);
        foreach (var m in music.Values) Raylib.UnloadMusicStream(m);
        Raylib.CloseAudioDevice();
    }
}
