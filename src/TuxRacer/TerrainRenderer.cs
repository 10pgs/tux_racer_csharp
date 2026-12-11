// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Remplace le rendu par quadtree de l'original (src/quadtree.cpp, src/course_render.cpp)
// par des maillages Raylib : un maillage par type de sol, fondus par alpha aux frontières.
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class TerrainRenderer : IDisposable
{
    const float TexScale = 6f; // TEX_SCALE de course_render.cpp : une texture tous les 6 m

    readonly List<(Mesh mesh, Material material)> layers = new();
    readonly Dictionary<string, Texture2D> textures;

    public TerrainRenderer(CourseTerrain course, List<TerrainType> types, string terrDir, Shader shader,
                           Dictionary<string, Texture2D> textureCache)
    {
        textures = textureCache;
        int nx = course.Nx, ny = course.Ny;

        // Pré-calcul des sommets et normales.
        var pos = new Vector3[nx * ny];
        var nml = new Vector3[nx * ny];
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                pos[x + nx * y] = course.Vertex(x, y);
                nml[x + nx * y] = course.Normal(x, y);
            }

        // Pour chaque type de sol présent, on garde les cases dont au moins un coin
        // est de ce type. Alpha = 1 aux coins de ce type ; le type d'indice le plus
        // bas de la case sert de fond opaque, les autres se fondent par-dessus.
        var used = course.Terrain.Distinct().Order().ToList();
        foreach (int t in used)
        {
            var cells = new List<(int x, int y, int min)>();
            for (int y = 0; y < ny - 1; y++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int a = course.Terrain[x + nx * y], b = course.Terrain[x + 1 + nx * y];
                    int c = course.Terrain[x + nx * (y + 1)], d = course.Terrain[x + 1 + nx * (y + 1)];
                    if (a == t || b == t || c == t || d == t)
                        cells.Add((x, y, Math.Min(Math.Min(a, b), Math.Min(c, d))));
                }
            if (cells.Count == 0) continue;

            var mesh = new Mesh(cells.Count * 6, cells.Count * 2);
            mesh.AllocVertices(); mesh.AllocNormals(); mesh.AllocTexCoords(); mesh.AllocColors();
            var mv = mesh.VerticesAs<Vector3>();
            var mn = mesh.NormalsAs<Vector3>();
            var mt = mesh.TexCoordsAs<Vector2>();
            var mc = mesh.ColorsAs<Color>();
            int v = 0;
            foreach (var (x, y, min) in cells)
            {
                // Coins : bas-gauche, bas-droite, haut-droite, haut-gauche (vu de dessus, sens trigo).
                // La diagonale alterne selon (x + y) % 2, comme CCourse::FindBarycentricCoords.
                Span<int> corner = [x + nx * y, x + 1 + nx * y, x + 1 + nx * (y + 1), x + nx * (y + 1)];
                Span<int> order = (x + y) % 2 == 0 ? [0, 1, 2, 0, 2, 3] : [0, 1, 3, 1, 2, 3];
                foreach (int k in order)
                {
                    int i = corner[k];
                    mv[v] = pos[i];
                    mn[v] = nml[i];
                    mt[v] = new Vector2(pos[i].X / TexScale, pos[i].Z / TexScale);
                    byte alpha = (course.Terrain[i] == t || min == t) ? (byte)255 : (byte)0;
                    mc[v] = new Color((byte)255, (byte)255, (byte)255, alpha);
                    v++;
                }
            }
            Raylib.UploadMesh(ref mesh, false);

            var material = Raylib.LoadMaterialDefault();
            material.Shader = shader;
            unsafe { material.Maps[(int)MaterialMapIndex.Albedo].Texture = GetTexture(terrDir, types[t].TextureFile); }
            layers.Add((mesh, material));
        }
    }

    Texture2D GetTexture(string terrDir, string file)
    {
        var path = Path.Combine(terrDir, file);
        if (!File.Exists(path) && File.Exists(path + ".png")) path += ".png"; // ex. "snowy_ice02" sans extension
        if (textures.TryGetValue(path, out var tex)) return tex;
        tex = Raylib.LoadTexture(path);
        Raylib.GenTextureMipmaps(ref tex);
        Raylib.SetTextureFilter(tex, TextureFilter.Trilinear);
        Raylib.SetTextureWrap(tex, TextureWrap.Repeat);
        textures[path] = tex;
        return tex;
    }

    public int TriangleCount => layers.Sum(l => l.mesh.TriangleCount);

    public void Draw()
    {
        foreach (var (mesh, material) in layers)
            Raylib.DrawMesh(mesh, material, Matrix4x4.Identity);
    }

    public void Dispose()
    {
        foreach (var (mesh, material) in layers)
        {
            Raylib.UnloadMesh(mesh);
            // Shader et textures sont partagés (cache) : on ne libère que le tableau de maps.
            unsafe { Raylib.MemFree(material.Maps); }
        }
        layers.Clear();
    }
}
