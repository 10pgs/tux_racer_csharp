// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Équivalent de CEnvironment::LoadLight (src/env.cpp de l'original).
using System.Numerics;

namespace TuxRacer;

/// <summary>Brouillard + deux lumières directionnelles, lus dans data/env/&lt;lieu&gt;/&lt;heure&gt;/light.lst.</summary>
public sealed class Lighting
{
    public bool FogOn = true;
    public float FogStart = 20, FogEnd = 100;
    public Vector4 FogColor = new(1, 1, 1, 1);
    public Vector3[] LightDir = [Vector3.UnitY, Vector3.UnitY];
    public Vector4[] Diffuse = [Vector4.One, Vector4.Zero];
    public Vector4[] Ambient = [new(0.4f, 0.4f, 0.4f, 1), Vector4.Zero];

    public static Lighting Load(string envDir)
    {
        var l = new Lighting();
        foreach (var rec in SpList.Load(Path.Combine(envDir, "light.lst")))
        {
            var which = SpList.Item(rec, "light");
            if (which == null)
            {
                l.FogOn = SpList.Int(rec, "fog", 1) != 0;
                l.FogStart = SpList.Float(rec, "fogstart", 20);
                l.FogEnd = SpList.Float(rec, "fogend", 100);
                var c = SpList.Floats(rec, "fogcol", 4, 1);
                l.FogColor = new Vector4(c[0], c[1], c[2], c[3]);
            }
            else if (int.TryParse(which, out int i) && i is 0 or 1)
            {
                var p = SpList.Floats(rec, "pos", 4, 0);
                var d = SpList.Floats(rec, "diff", 4, 0);
                var a = SpList.Floats(rec, "amb", 4, 0);
                var dir = new Vector3(p[0], p[1], p[2]);
                l.LightDir[i] = dir == Vector3.Zero ? Vector3.UnitY : Vector3.Normalize(dir);
                l.Diffuse[i] = new Vector4(d[0], d[1], d[2], d[3]);
                l.Ambient[i] = new Vector4(a[0], a[1], a[2], a[3]);
            }
        }
        return l;
    }
}
