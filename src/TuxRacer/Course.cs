// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Équivalent du chargement de piste de CCourse (src/course.cpp de l'original).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

/// <summary>Une entrée de courses.lst + son course.dim.</summary>
public sealed class CourseInfo
{
    public required string Name;
    public required string Dir;      // chemin complet du dossier de la piste
    public float Width = 50, Length = 50;      // [width] [length] : taille en mètres
    public float PlayWidth = 50, PlayLength = 50;
    public float StartX = 25, StartY = 0;      // point de départ
    public float Angle = 20;                   // pente moyenne en degrés
    public float Scale = 10;                   // amplitude verticale de elev.png
    public string Env = "tuxracer";
    public string Author = "";

    public static List<CourseInfo> LoadList(string groupDir)
    {
        var list = new List<CourseInfo>();
        foreach (var rec in SpList.Load(Path.Combine(groupDir, "courses.lst")))
        {
            var dir = Path.Combine(groupDir, SpList.Str(rec, "dir", "nodir"));
            var dimPath = Path.Combine(dir, "course.dim");
            if (!File.Exists(dimPath)) continue;
            var c = new CourseInfo { Name = SpList.Str(rec, "name", "?"), Dir = dir };
            var dim = SpList.Load(dimPath)[0];
            c.Width = SpList.Float(dim, "width", 50);
            c.Length = SpList.Float(dim, "length", 50);
            c.PlayWidth = SpList.Float(dim, "play_width", c.Width);
            c.PlayLength = SpList.Float(dim, "play_length", c.Length);
            c.StartX = SpList.Float(dim, "startx", c.Width / 2);
            c.StartY = SpList.Float(dim, "starty", 0);
            c.Angle = SpList.Float(dim, "angle", 20);
            c.Scale = SpList.Float(dim, "scale", 10);
            c.Env = SpList.Str(dim, "env", "tuxracer");
            c.Author = SpList.Str(dim, "author", "");
            list.Add(c);
        }
        return list;
    }
}

/// <summary>Type de sol, lu dans data/terrains/terrains.lst.</summary>
public sealed class TerrainType
{
    public required string Name;
    public required string TextureFile;
    public Color MapColor;   // couleur correspondante dans terrain.png
    public float Friction;

    public static List<TerrainType> LoadList(string terrDir)
    {
        var list = new List<TerrainType>();
        foreach (var rec in SpList.Load(Path.Combine(terrDir, "terrains.lst")))
        {
            var col = SpList.Floats(rec, "col", 3, 0);
            list.Add(new TerrainType
            {
                Name = SpList.Str(rec, "name"),
                TextureFile = SpList.Str(rec, "texture"),
                MapColor = new Color((byte)col[0], (byte)col[1], (byte)col[2], (byte)255),
                Friction = SpList.Float(rec, "friction", 0.5f),
            });
        }
        return list;
    }
}

/// <summary>
/// Grille d'altitude et de sols d'une piste. Repère de l'original :
/// x = colonne / (nx-1) * largeur, y = altitude, z = -ligne / (ny-1) * longueur
/// (la piste descend vers les z négatifs).
/// </summary>
public sealed class CourseTerrain
{
    public const int BaseHeightValue = 127; // base_height_value de l'original

    public readonly CourseInfo Info;
    public int Nx, Ny;
    public float[] Elevation = [];
    public int[] Terrain = [];

    public CourseTerrain(CourseInfo info, List<TerrainType> types)
    {
        Info = info;
        LoadElevMap();
        LoadTerrainMap(types);
    }

    public float Elev(int x, int y) => Elevation[x + Nx * y];

    public Vector3 Vertex(int x, int y) => new(
        x / (Nx - 1f) * Info.Width,
        Elev(x, y),
        -y / (Ny - 1f) * Info.Length);

    // Lit les pixels d'une image en RGBA, ligne 0 = haut de l'image.
    static unsafe Color[] ReadPixels(string path, out int w, out int h)
    {
        var img = Raylib.LoadImage(path);
        if (img.Width == 0) throw new FileNotFoundException("Image introuvable", path);
        w = img.Width; h = img.Height;
        Color* px = Raylib.LoadImageColors(img);
        var result = new Color[w * h];
        for (int i = 0; i < result.Length; i++) result[i] = px[i];
        Raylib.UnloadImageColors(px);
        Raylib.UnloadImage(img);
        return result;
    }

    // CCourse::LoadElevMap : canal rouge de elev.png, colonnes inversées,
    // plus une pente constante "angle" sur toute la longueur.
    void LoadElevMap()
    {
        var px = ReadPixels(Path.Combine(Info.Dir, "elev.png"), out Nx, out Ny);
        Elevation = new float[Nx * Ny];
        double slope = Math.Tan(Info.Angle * Math.PI / 180.0);
        for (int row = 0; row < Ny; row++)
            for (int col = 0; col < Nx; col++)
            {
                int imgCol = Nx - 1 - col;
                byte v = px[imgCol + Nx * row].R;
                Elevation[col + Nx * row] = (float)(
                    (v - BaseHeightValue) / 255.0 * Info.Scale
                    - (double)row / Ny * Info.Length * slope);
            }
    }

    // CCourse::LoadTerrainMap + GetTerrain : premier type dont la couleur est à moins de 30 sur chaque canal.
    void LoadTerrainMap(List<TerrainType> types)
    {
        var px = ReadPixels(Path.Combine(Info.Dir, "terrain.png"), out int w, out int h);
        if (w != Nx || h != Ny) Console.WriteLine($"terrain.png : taille {w}x{h} différente de elev.png {Nx}x{Ny}");
        Terrain = new int[Nx * Ny];
        for (int row = 0; row < Ny; row++)
            for (int col = 0; col < Nx; col++)
            {
                int ix = Math.Min(Nx - 1 - col, w - 1), iy = Math.Min(row, h - 1);
                var p = px[ix + w * iy];
                int t = 0;
                for (int i = 0; i < types.Count; i++)
                {
                    var c = types[i].MapColor;
                    if (Math.Abs(p.R - c.R) < 30 && Math.Abs(p.G - c.G) < 30 && Math.Abs(p.B - c.B) < 30) { t = i; break; }
                }
                Terrain[col + Nx * row] = t;
            }
    }

    /// <summary>Normale lissée au sommet (différences centrées).</summary>
    public Vector3 Normal(int x, int y)
    {
        int x0 = Math.Max(x - 1, 0), x1 = Math.Min(x + 1, Nx - 1);
        int y0 = Math.Max(y - 1, 0), y1 = Math.Min(y + 1, Ny - 1);
        var dx = Vertex(x1, y) - Vertex(x0, y);
        var dz = Vertex(x, y1) - Vertex(x, y0);
        // dx va vers +X, dz vers -Z : dx × dz pointe vers le haut.
        return Vector3.Normalize(Vector3.Cross(dx, dz));
    }

    /// <summary>Altitude interpolée en (x, z) monde, pour poser la caméra.</summary>
    public float HeightAt(float wx, float wz)
    {
        float fx = Math.Clamp(wx / Info.Width * (Nx - 1), 0, Nx - 1);
        float fy = Math.Clamp(-wz / Info.Length * (Ny - 1), 0, Ny - 1);
        int x0 = (int)fx, y0 = (int)fy;
        int x1 = Math.Min(x0 + 1, Nx - 1), y1 = Math.Min(y0 + 1, Ny - 1);
        float tx = fx - x0, ty = fy - y0;
        float a = float.Lerp(Elev(x0, y0), Elev(x1, y0), tx);
        float b = float.Lerp(Elev(x0, y1), Elev(x1, y1), tx);
        return float.Lerp(a, b, ty);
    }
}
