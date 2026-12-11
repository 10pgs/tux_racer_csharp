// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Équivalent de CEnvironment::LoadSkybox / DrawSkybox (src/env.cpp de l'original).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class Skybox : IDisposable
{
    // Faces : nom du fichier et 4 coins (même ordre que l'original, coordonnées de texture
    // (0,1) (1,1) (1,0) (0,0)).
    static readonly (string name, Vector3[] quad)[] Faces =
    [
        ("front",  [new(-1, -1, -1), new(1, -1, -1), new(1, 1, -1), new(-1, 1, -1)]),
        ("left",   [new(-1, -1, 1), new(-1, -1, -1), new(-1, 1, -1), new(-1, 1, 1)]),
        ("right",  [new(1, -1, -1), new(1, -1, 1), new(1, 1, 1), new(1, 1, -1)]),
        ("top",    [new(-1, 1, -1), new(1, 1, -1), new(1, 1, 1), new(-1, 1, 1)]),
        ("bottom", [new(-1, -1, 1), new(1, -1, 1), new(1, -1, -1), new(-1, -1, -1)]),
        ("back",   [new(1, -1, 1), new(-1, -1, 1), new(-1, 1, 1), new(1, 1, 1)]),
    ];
    static readonly Vector2[] Uv = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)];

    readonly Texture2D?[] tex = new Texture2D?[Faces.Length];

    public Skybox(string envDir)
    {
        for (int i = 0; i < Faces.Length; i++)
        {
            var path = Path.Combine(envDir, Faces[i].name + ".png");
            if (!File.Exists(path)) continue; // face absente : on voit la couleur du brouillard
            var t = Raylib.LoadTexture(path);
            Raylib.SetTextureFilter(t, TextureFilter.Bilinear);
            Raylib.SetTextureWrap(t, TextureWrap.Clamp);
            tex[i] = t;
        }
    }

    /// <summary>À appeler dans BeginMode3D, avant le terrain.</summary>
    public void Draw(Vector3 cameraPos)
    {
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableDepthTest();
        Rlgl.DisableDepthMask();
        Rlgl.DisableBackfaceCulling();
        Rlgl.PushMatrix();
        Rlgl.Translatef(cameraPos.X, cameraPos.Y, cameraPos.Z);
        Rlgl.Scalef(10, 10, 10);
        for (int i = 0; i < Faces.Length; i++)
        {
            if (tex[i] is not Texture2D t) continue;
            Rlgl.SetTexture(t.Id);
            Rlgl.Begin(DrawMode.Quads);
            Rlgl.Color4ub(255, 255, 255, 255);
            for (int k = 0; k < 4; k++)
            {
                Rlgl.TexCoord2f(Uv[k].X, Uv[k].Y);
                var p = Faces[i].quad[k];
                Rlgl.Vertex3f(p.X, p.Y, p.Z);
            }
            Rlgl.End();
            Rlgl.SetTexture(0);
        }
        Rlgl.PopMatrix();
        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableBackfaceCulling();
        Rlgl.EnableDepthMask();
        Rlgl.EnableDepthTest();
    }

    public void Dispose()
    {
        foreach (var t in tex) if (t is Texture2D x) Raylib.UnloadTexture(x);
    }
}
