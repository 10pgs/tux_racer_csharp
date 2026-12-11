// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Interface de course (src/hud.cpp) : chrono et harengs colorés selon le palier visé
// (or, argent, bronze), compteur de vitesse et jauge de saut.
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

/// <summary>Objectifs de la course (events.lst : [herring] x y z [time] x y z).</summary>
public sealed record RaceGoals(int[] Herrings, double[] Times)
{
    public static readonly Color Bronze = new(205, 127, 50, 255);
    public static readonly Color Silver = new(192, 192, 192, 255);
    public static readonly Color Gold = new(255, 215, 0, 255);
    public static readonly Color DarkRed = new(200, 30, 30, 255);
    public static readonly string[] Names = ["bronze", "argent", "or"];
    public static readonly Color[] Colors = [Bronze, Silver, Gold];

    /// <summary>CScore::CalcRaceResult : -1 = raté, 0 = bronze, 1 = argent, 2 = or.</summary>
    public int Result(int herring, double time)
    {
        int r = -1;
        for (int i = 0; i < 3; i++) if (time <= Times[i] && herring >= Herrings[i]) r = i;
        return r;
    }

    /// <summary>Score de l'original : 10 points par hareng + (longueur - 10 x temps).</summary>
    public static int Score(int herring, double time, float courseLength) =>
        Math.Max(0, (int)(herring * 10 + courseLength - time * 10));
}

public sealed class Hud : IDisposable
{
    readonly Font font;
    readonly Texture2D herringIcon, timeIcon;

    public Hud(string fontPath, string texDir)
    {
        // Latin-1 complet pour les accents.
        int[] cps = Enumerable.Range(32, 224).ToArray();
        font = Raylib.LoadFontEx(fontPath, 64, cps, cps.Length);
        Raylib.SetTextureFilter(font.Texture, TextureFilter.Bilinear);
        herringIcon = Raylib.LoadTexture(Path.Combine(texDir, "herringicon.png"));
        timeIcon = Raylib.LoadTexture(Path.Combine(texDir, "timeicon.png"));
    }

    public void Text(string s, float x, float y, float size, Color c) =>
        Raylib.DrawTextEx(font, s, new Vector2(x, y), size, 1, c);

    public Vector2 Measure(string s, float size) => Raylib.MeasureTextEx(font, s, size, 1);

    public void TextCentered(string s, float y, float size, Color c)
    {
        var m = Measure(s, size);
        Text(s, (Raylib.GetScreenWidth() - m.X) / 2, y, size, c);
    }

    void Shadowed(string s, float x, float y, float size, Color c)
    {
        Text(s, x + 2, y + 2, size, new Color(0, 0, 0, 120));
        Text(s, x, y, size, c);
    }

    public static string FormatTime(double t)
    {
        t = Math.Max(0, t);
        int min = (int)(t / 60), sec = (int)t % 60, hundr = (int)(t * 100) % 100;
        return $"{min:00}:{sec:00}.{hundr:00}";
    }

    public void Draw(Physics p, RaceGoals goals)
    {
        float s = Raylib.GetScreenHeight() / 600f;   // l'original est dessiné pour 800x600
        int w = Raylib.GetScreenWidth(), h = Raylib.GetScreenHeight();

        // Chrono : temps restant pour le meilleur palier encore possible, sinon temps écoulé en rouge.
        double time = p.Time;
        string ts; Color tc;
        if (time < goals.Times[2]) { ts = FormatTime(goals.Times[2] - time); tc = RaceGoals.Gold; }
        else if (time < goals.Times[1]) { ts = FormatTime(goals.Times[1] - time); tc = RaceGoals.Silver; }
        else if (time < goals.Times[0]) { ts = FormatTime(goals.Times[0] - time); tc = RaceGoals.Bronze; }
        else { ts = FormatTime(time); tc = RaceGoals.DarkRed; }
        Raylib.DrawTextureEx(timeIcon, new Vector2(10 * s, 10 * s), 0, s, Color.White);
        Shadowed(ts, 55 * s, 8 * s, 42 * s, tc);

        // Harengs : nombre qui manque pour le palier suivant.
        int hr = p.Herring;
        string hs; Color hc;
        if (hr < goals.Herrings[0]) { hs = (goals.Herrings[0] - hr).ToString(); hc = RaceGoals.Bronze; }
        else if (hr < goals.Herrings[1]) { hs = (goals.Herrings[1] - hr).ToString(); hc = RaceGoals.Silver; }
        else if (hr < goals.Herrings[2]) { hs = (goals.Herrings[2] - hr).ToString(); hc = RaceGoals.Gold; }
        else { hs = hr.ToString(); hc = Color.White; }
        Raylib.DrawTextureEx(herringIcon, new Vector2(w - 59 * s, 12 * s), 0, s, Color.White);
        var hm = Measure(hs, 42 * s);
        Shadowed(hs, w - 66 * s - hm.X, 8 * s, 42 * s, hc);

        // Compteur de vitesse (arc) et jauge de saut, en bas à droite.
        double kmh = p.Vel.Length() * 3.6;
        var center = new Vector2(w - 90 * s, h - 20 * s);
        float rOut = 80 * s, rIn = 62 * s;
        Raylib.DrawRing(center, rIn, rOut, 180, 360, 48, new Color(0, 0, 0, 110));
        float frac = (float)Math.Clamp(kmh / 120.0, 0, 1);
        var speedCol = kmh < 60 ? new Color(80, 160, 255, 230) : kmh < 90 ? new Color(255, 200, 40, 230) : new Color(255, 80, 40, 230);
        Raylib.DrawRing(center, rIn, rOut, 180, 180 + 180 * frac, 48, speedCol);
        if (p.JumpAmt > 0)
            Raylib.DrawRing(center, rIn - 14 * s, rIn - 4 * s, 180, 180 + 180 * (float)Math.Clamp(p.JumpAmt, 0, 1), 32,
                            new Color(120, 255, 120, 230));
        string ks = ((int)kmh).ToString();
        var km = Measure(ks, 40 * s);
        Shadowed(ks, center.X - km.X / 2, center.Y - 52 * s, 40 * s, Color.White);
        var um = Measure("km/h", 16 * s);
        Shadowed("km/h", center.X - um.X / 2, center.Y - 16 * s, 16 * s, Color.White);
    }

    public void Dispose()
    {
        Raylib.UnloadFont(font);
        Raylib.UnloadTexture(herringIcon);
        Raylib.UnloadTexture(timeIcon);
    }
}
