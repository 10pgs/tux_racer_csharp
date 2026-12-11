// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Objets de la piste : CCourse::LoadObjectTypes / LoadItemList (src/course.cpp)
// et DrawTrees (src/course_render.cpp).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class ObjectType
{
    public required string Name;
    public string TextureFile = "";
    public bool Drawable = true;
    public bool Collectable;   // [snap] : ramassable (harengs)
    public bool Collidable;    // [coll] : obstacle (arbres)
    public bool UseNormal;     // orientation fixe (banderoles départ / arrivée)
    public Vector3 Normal = Vector3.UnitZ;
}

public sealed class CourseItem
{
    public required ObjectType Type;
    public Vector3 Pos;
    public float Height, Diam;
    public bool Collected;
}

public sealed class CourseObjects : IDisposable
{
    public readonly List<CourseItem> Trees = new();   // CollArr
    public readonly List<CourseItem> Items = new();   // NocollArr
    readonly Dictionary<string, Texture2D> textures = new();
    readonly List<(Mesh mesh, Material mat)> treeMeshes = new();
    Mesh quad;
    readonly Dictionary<ObjectType, Material> itemMaterials = new();

    public int HerringTotal => Items.Count(i => i.Type.Collectable);

    public CourseObjects(CourseTerrain course, string objDir, Shader shader)
    {
        var types = new Dictionary<string, ObjectType>();
        foreach (var rec in SpList.Load(Path.Combine(objDir, "object_types.lst")))
        {
            var t = new ObjectType { Name = SpList.Str(rec, "name") };
            t.Drawable = SpList.Int(rec, "draw", 1) != 0;
            if (t.Drawable) t.TextureFile = SpList.Str(rec, "texture");
            t.Collectable = SpList.Int(rec, "snap", 1) != 0;
            t.Collidable = SpList.Int(rec, "coll", 0) != 0;
            t.UseNormal = SpList.Int(rec, "usenorm", 0) != 0;
            if (t.UseNormal)
            {
                var n = SpList.Floats(rec, "norm", 3, 0);
                t.Normal = VecUtil.SafeNormalize(new Vector3(n[0], n[1], n[2]));
            }
            types.TryAdd(t.Name, t);
        }

        int nx = course.Nx, ny = course.Ny;
        foreach (var rec in SpList.Load(Path.Combine(course.Info.Dir, "items.lst")))
        {
            if (!types.TryGetValue(SpList.Str(rec, "name"), out var type)) continue;
            int x = SpList.Int(rec, "x"), z = SpList.Int(rec, "z");
            // Même conversion que l'original (coordonnées de l'image retournée).
            float xx = (float)((nx - x) / (nx - 1.0) * course.Info.Width);
            float zz = (float)(-(ny - z) / (ny - 1.0) * course.Info.Length);
            var item = new CourseItem
            {
                Type = type,
                Pos = new Vector3(xx, course.FindY(xx, zz), zz),
                Height = SpList.Float(rec, "height", 1),
                Diam = SpList.Float(rec, "diam", 1),
                // Un objet non ramassable reste affiché tant que Collected = false.
            };
            (type.Collidable ? Trees : Items).Add(item);
        }

        BuildTreeMeshes(objDir, shader);
        quad = BuildQuad();
        foreach (var t in Items.Select(i => i.Type).Distinct().Where(t => t.Drawable))
        {
            var mat = Raylib.LoadMaterialDefault();
            mat.Shader = shader;
            unsafe { mat.Maps[(int)MaterialMapIndex.Albedo].Texture = Texture(objDir, t.TextureFile); }
            itemMaterials[t] = mat;
        }
    }

    Texture2D Texture(string dir, string file)
    {
        var path = Path.Combine(dir, file);
        if (textures.TryGetValue(path, out var tex)) return tex;
        tex = Raylib.LoadTexture(path);
        Raylib.GenTextureMipmaps(ref tex);
        Raylib.SetTextureFilter(tex, TextureFilter.Trilinear);
        Raylib.SetTextureWrap(tex, TextureWrap.Clamp);
        textures[path] = tex;
        return tex;
    }

    // Les arbres ne bougent pas : un maillage par texture, deux quads croisés par arbre.
    void BuildTreeMeshes(string objDir, Shader shader)
    {
        foreach (var group in Trees.Where(t => t.Type.Drawable).GroupBy(t => t.Type.TextureFile))
        {
            var trees = group.ToList();
            var mesh = new Mesh(trees.Count * 12, trees.Count * 4);
            mesh.AllocVertices(); mesh.AllocNormals(); mesh.AllocTexCoords();
            var mv = mesh.VerticesAs<Vector3>();
            var mn = mesh.NormalsAs<Vector3>();
            var mt = mesh.TexCoordsAs<Vector2>();
            int v = 0;
            foreach (var t in trees)
            {
                float r = t.Diam / 2, h = t.Height;
                Vector3[][] quads =
                [
                    [new(-r, 0, 0), new(r, 0, 0), new(r, h, 0), new(-r, h, 0)],
                    [new(0, 0, -r), new(0, 0, r), new(0, h, r), new(0, h, -r)],
                ];
                Vector2[] uv = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)];
                foreach (var q in quads)
                    foreach (int k in (int[])[0, 1, 2, 0, 2, 3])
                    {
                        mv[v] = t.Pos + q[k];
                        mn[v] = Vector3.UnitY;
                        mt[v] = uv[k];
                        v++;
                    }
            }
            Raylib.UploadMesh(ref mesh, false);
            var mat = Raylib.LoadMaterialDefault();
            mat.Shader = shader;
            unsafe { mat.Maps[(int)MaterialMapIndex.Albedo].Texture = Texture(objDir, group.Key); }
            treeMeshes.Add((mesh, mat));
        }
    }

    static Mesh BuildQuad()
    {
        var mesh = new Mesh(6, 2);
        mesh.AllocVertices(); mesh.AllocNormals(); mesh.AllocTexCoords();
        var mv = mesh.VerticesAs<Vector3>();
        var mn = mesh.NormalsAs<Vector3>();
        var mt = mesh.TexCoordsAs<Vector2>();
        Vector3[] p = [new(-0.5f, 0, 0), new(0.5f, 0, 0), new(0.5f, 1, 0), new(-0.5f, 1, 0)];
        Vector2[] uv = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)];
        int v = 0;
        foreach (int k in (int[])[0, 1, 2, 0, 2, 3]) { mv[v] = p[k]; mn[v] = Vector3.UnitZ; mt[v] = uv[k]; v++; }
        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    public void Draw(Vector3 viewPos)
    {
        Rlgl.DisableBackfaceCulling();
        foreach (var (mesh, mat) in treeMeshes)
            Raylib.DrawMesh(mesh, mat, Matrix4x4.Identity);

        foreach (var item in Items)
        {
            if (item.Collected || !item.Type.Drawable) continue;
            // Les harengs et drapeaux font face à la caméra ; départ / arrivée ont une normale fixe.
            var n = item.Type.UseNormal ? item.Type.Normal : viewPos - item.Pos;
            n.Y = 0;
            n = VecUtil.SafeNormalize(n);
            if (n == Vector3.Zero) n = Vector3.UnitZ;
            var right = new Vector3(n.Z, 0, -n.X);
            var m = M4.FromAxes(right * item.Diam, Vector3.UnitY * item.Height, n);
            m[3, 0] = item.Pos.X; m[3, 1] = item.Pos.Y; m[3, 2] = item.Pos.Z;
            Raylib.DrawMesh(quad, itemMaterials[item.Type], m.ToRaylib());
        }
        Rlgl.EnableBackfaceCulling();
    }

    public void Reset()
    {
        foreach (var i in Items) i.Collected = false;
    }

    public void Dispose()
    {
        foreach (var (mesh, mat) in treeMeshes) { Raylib.UnloadMesh(mesh); unsafe { Raylib.MemFree(mat.Maps); } }
        foreach (var mat in itemMaterials.Values) unsafe { Raylib.MemFree(mat.Maps); }
        Raylib.UnloadMesh(quad);
        foreach (var t in textures.Values) Raylib.UnloadTexture(t);
    }
}
