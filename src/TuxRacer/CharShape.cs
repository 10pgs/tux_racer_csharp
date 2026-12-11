// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Personnage fait de sphères déformées : équivalent de CCharShape (src/tux.cpp).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class CharNode
{
    public int Name;
    public CharNode? Parent;
    public readonly List<CharNode> Children = new();
    public string Joint = "";
    public bool Visible;
    public int MaterialIdx = -1;
    public M4 Trans = M4.Identity();
}

public sealed class CharShape : IDisposable
{
    // Angles de l'original (tux.h)
    const double MaxArmAngle2 = 30, MaxPaddlingAngle2 = 35, MaxExtPaddlingAngle2 = 30, MaxKickPaddlingAngle2 = 20;
    const double ToAirTime = 0.5, ToTime = 0.14;

    readonly Dictionary<int, CharNode> nodes = new();
    readonly Dictionary<string, int> jointIndex = new();
    readonly List<Material> materials = new();
    readonly Dictionary<string, int> materialIndex = new();
    Mesh sphere;
    Material defaultMat;

    public CharNode Root => nodes[0];

    public CharShape(string path, Shader shader)
    {
        nodes[0] = new CharNode { Name = 0, Joint = "root" };
        jointIndex["root"] = 0;
        sphere = Raylib.GenMeshSphere(1, 12, 24);
        defaultMat = MakeMaterial(shader, new Color(128, 128, 128, 255));

        foreach (var rec in SpList.Load(path))
        {
            if (SpList.Int(rec, "material", 0) > 0)
            {
                var d = SpList.Floats(rec, "diff", 3, 0);
                var name = SpList.Str(rec, "mat");
                materials.Add(MakeMaterial(shader, new Color((byte)(d[0] * 255), (byte)(d[1] * 255), (byte)(d[2] * 255), (byte)255)));
                materialIndex[name] = materials.Count - 1;
                continue;
            }
            int nodeName = SpList.Int(rec, "node", -1), parentName = SpList.Int(rec, "par", -1);
            if (!nodes.TryGetValue(parentName, out var parent)) continue;
            var node = new CharNode { Name = nodeName, Parent = parent, Joint = SpList.Str(rec, "joint") };
            nodes[nodeName] = node;
            parent.Children.Add(node);
            if (node.Joint != "") jointIndex[node.Joint] = nodeName;
            if (materialIndex.TryGetValue(SpList.Str(rec, "mat"), out int mi)) node.MaterialIdx = mi;

            var rot = SpList.Floats(rec, "rot", 3, 0);
            foreach (char ch in SpList.Str(rec, "order"))
            {
                switch (ch - '0')
                {
                    case 0:
                        var tr = SpList.Floats(rec, "trans", 3, 0);
                        node.Trans = node.Trans * M4.Translation(tr[0], tr[1], tr[2]);
                        break;
                    case 1: node.Trans = node.Trans * M4.Rotation(rot[0], 'x'); break;
                    case 2: node.Trans = node.Trans * M4.Rotation(rot[1], 'y'); break;
                    case 3: node.Trans = node.Trans * M4.Rotation(rot[2], 'z'); break;
                    case 4:
                        var sc = SpList.Floats(rec, "scale", 3, 1);
                        node.Trans = node.Trans * M4.Scaling(sc[0], sc[1], sc[2]);
                        break;
                    case 5: node.Visible = SpList.Float(rec, "vis", -1) > 0; break;
                    case 9: node.Trans = node.Trans * M4.Rotation(rot[2], 'y'); break;
                }
            }
        }
    }

    static Material MakeMaterial(Shader shader, Color diffuse)
    {
        var m = Raylib.LoadMaterialDefault();
        m.Shader = shader;
        unsafe { m.Maps[(int)MaterialMapIndex.Albedo].Color = diffuse; }
        return m;
    }

    void ResetNode(string joint) { if (jointIndex.TryGetValue(joint, out int n)) nodes[n].Trans = M4.Identity(); }
    void RotateNode(string joint, char axis, double angle)
    {
        if (jointIndex.TryGetValue(joint, out int n)) nodes[n].Trans = nodes[n].Trans * M4.Rotation(angle, axis);
    }

    /// <summary>Place le nœud racine (SetTuxPosition + AdjustOrientation).</summary>
    public void SetRoot(Vector3 pos, M4 orientation)
    {
        Root.Trans = M4.Translation(pos.X, pos.Y, pos.Z) * orientation;
    }

    /// <summary>Pose des articulations selon les commandes (CCharShape::AdjustJoints).</summary>
    public void AdjustJoints(double turnFact, bool isBraking, double paddlingFactor, double speed,
                             Vector3 netForce, double flapFactor)
    {
        double brakingAngle = isBraking ? MaxArmAngle2 : 0;
        double paddlingAngle = MaxPaddlingAngle2 * Math.Sin(paddlingFactor * Math.PI);
        double extPaddlingAngle = MaxExtPaddlingAngle2 * Math.Sin(paddlingFactor * Math.PI);
        double kickPaddlingAngle = MaxKickPaddlingAngle2 * Math.Sin(paddlingFactor * Math.PI * 2);
        double turn0 = Math.Max(-turnFact, 0) * MaxArmAngle2;
        double turn1 = Math.Max(turnFact, 0) * MaxArmAngle2;
        double flapAngle = MaxArmAngle2 * (0.5 + 0.5 * Math.Sin(Math.PI * flapFactor * 6 - Math.PI / 2));
        double forceAngle = Math.Clamp(-netForce.Z / 300.0, -20, 20);
        double turnLegAngle = turnFact * 10;

        foreach (var j in (string[])["left_shldr", "right_shldr", "left_hip", "right_hip", "left_knee", "right_knee",
                                      "left_ankle", "right_ankle", "neck", "head", "tail"])
            ResetNode(j);

        RotateNode("left_shldr", 'z', Math.Min(brakingAngle + paddlingAngle + turn0, MaxArmAngle2) + flapAngle);
        RotateNode("right_shldr", 'z', Math.Min(brakingAngle + paddlingAngle + turn1, MaxArmAngle2) + flapAngle);
        RotateNode("left_shldr", 'y', -extPaddlingAngle);
        RotateNode("right_shldr", 'y', extPaddlingAngle);
        RotateNode("left_hip", 'z', -20 + turnLegAngle + forceAngle);
        RotateNode("right_hip", 'z', -20 - turnLegAngle + forceAngle);
        RotateNode("left_knee", 'z', -10 + turnLegAngle - Math.Min(35, speed) + kickPaddlingAngle + forceAngle);
        RotateNode("right_knee", 'z', -10 - turnLegAngle - Math.Min(35, speed) - kickPaddlingAngle + forceAngle);
        RotateNode("left_ankle", 'z', -20 + Math.Min(50, speed));
        RotateNode("right_ankle", 'z', -20 + Math.Min(50, speed));
        RotateNode("tail", 'z', turnFact * 20);
        RotateNode("neck", 'z', -50);
        RotateNode("head", 'z', -30);
        RotateNode("head", 'y', -turnFact * 70);
    }

    public void Draw()
    {
        DrawNode(Root, M4.Identity());
    }

    void DrawNode(CharNode node, M4 parent)
    {
        var m = parent * node.Trans;
        if (node.Visible)
            Raylib.DrawMesh(sphere, node.MaterialIdx >= 0 ? materials[node.MaterialIdx] : defaultMat, m.ToRaylib());
        foreach (var c in node.Children) DrawNode(c, m);
    }

    public void Dispose()
    {
        Raylib.UnloadMesh(sphere);
        foreach (var m in materials) unsafe { Raylib.MemFree(m.Maps); }
        unsafe { Raylib.MemFree(defaultMat.Maps); }
    }
}
