// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Équivalent de src/matrices.cpp et src/mathlib.cpp : matrices 4x4 (convention OpenGL,
// vecteurs colonnes, stockage m[colonne, ligne] comme l'original) et quaternions.
using System.Numerics;

namespace TuxRacer;

public struct M4
{
    // m[c, r] : colonne c, ligne r (identique à TMatrix<4,4>::_data de l'original).
    public double[,] m;

    public static M4 Identity()
    {
        var r = new M4 { m = new double[4, 4] };
        for (int i = 0; i < 4; i++) r.m[i, i] = 1;
        return r;
    }

    public double this[int c, int r] { get => m[c, r]; set => m[c, r] = value; }

    /// <summary>Rotation de angle degrés autour de l'axe 'x', 'y' ou 'z'.</summary>
    public static M4 Rotation(double angle, char axis)
    {
        var r = Identity();
        double s = Math.Sin(angle * Math.PI / 180), c = Math.Cos(angle * Math.PI / 180);
        switch (axis)
        {
            case 'x': r.m[1, 1] = c; r.m[2, 1] = -s; r.m[1, 2] = s; r.m[2, 2] = c; break;
            case 'y': r.m[0, 0] = c; r.m[2, 0] = s; r.m[0, 2] = -s; r.m[2, 2] = c; break;
            case 'z': r.m[0, 0] = c; r.m[1, 0] = -s; r.m[0, 1] = s; r.m[1, 1] = c; break;
        }
        return r;
    }

    public static M4 Translation(double x, double y, double z)
    {
        var r = Identity();
        r.m[3, 0] = x; r.m[3, 1] = y; r.m[3, 2] = z;
        return r;
    }

    public static M4 Scaling(double x, double y, double z)
    {
        var r = Identity();
        r.m[0, 0] = x; r.m[1, 1] = y; r.m[2, 2] = z;
        return r;
    }

    /// <summary>Matrice dont les colonnes sont les trois axes donnés.</summary>
    public static M4 FromAxes(Vector3 w1, Vector3 w2, Vector3 w3)
    {
        var r = Identity();
        r.m[0, 0] = w1.X; r.m[0, 1] = w1.Y; r.m[0, 2] = w1.Z;
        r.m[1, 0] = w2.X; r.m[1, 1] = w2.Y; r.m[1, 2] = w2.Z;
        r.m[2, 0] = w3.X; r.m[2, 1] = w3.Y; r.m[2, 2] = w3.Z;
        return r;
    }

    public static M4 operator *(M4 l, M4 r)
    {
        var ret = new M4 { m = new double[4, 4] };
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
                ret.m[j, i] = l.m[0, i] * r.m[j, 0] + l.m[1, i] * r.m[j, 1] + l.m[2, i] * r.m[j, 2] + l.m[3, i] * r.m[j, 3];
        return ret;
    }

    public Vector3 TransformVector(Vector3 v) => new(
        (float)(v.X * m[0, 0] + v.Y * m[1, 0] + v.Z * m[2, 0]),
        (float)(v.X * m[0, 1] + v.Y * m[1, 1] + v.Z * m[2, 1]),
        (float)(v.X * m[0, 2] + v.Y * m[1, 2] + v.Z * m[2, 2]));

    public Vector3 TransformPoint(Vector3 p) => TransformVector(p) + new Vector3((float)m[3, 0], (float)m[3, 1], (float)m[3, 2]);

    /// <summary>Conversion vers la convention de Raylib-cs (Mij = ligne i, colonne j).</summary>
    public Matrix4x4 ToRaylib() => new(
        (float)m[0, 0], (float)m[1, 0], (float)m[2, 0], (float)m[3, 0],
        (float)m[0, 1], (float)m[1, 1], (float)m[2, 1], (float)m[3, 1],
        (float)m[0, 2], (float)m[1, 2], (float)m[2, 2], (float)m[3, 2],
        (float)m[0, 3], (float)m[1, 3], (float)m[2, 3], (float)m[3, 3]);

    /// <summary>RotateAboutVectorMatrix : rotation de angle degrés autour de u.</summary>
    public static M4 RotateAboutVector(Vector3 u, double angle)
    {
        double a = u.X, b = u.Y, c = u.Z;
        double d = Math.Sqrt(b * b + c * c);
        if (d < 1e-6) return Rotation(a < 0 ? -angle : angle, 'x');

        M4 rx = Identity(), irx = Identity(), ry = Identity(), iry = Identity();
        rx.m[1, 1] = c / d; rx.m[2, 1] = -b / d; rx.m[1, 2] = b / d; rx.m[2, 2] = c / d;
        irx.m[1, 1] = c / d; irx.m[2, 1] = b / d; irx.m[1, 2] = -b / d; irx.m[2, 2] = c / d;
        ry.m[0, 0] = d; ry.m[2, 0] = -a; ry.m[0, 2] = a; ry.m[2, 2] = d;
        iry.m[0, 0] = d; iry.m[2, 0] = a; iry.m[0, 2] = -a; iry.m[2, 2] = d;

        var mat = Rotation(angle, 'z');
        mat = mat * ry;
        mat = mat * rx;
        mat = iry * mat;
        mat = irx * mat;
        return mat;
    }

    public M4 Transposed()
    {
        var r = new M4 { m = new double[4, 4] };
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) r.m[j, i] = m[i, j];
        return r;
    }
}

public struct Quat(double x, double y, double z, double w)
{
    public double X = x, Y = y, Z = z, W = w;

    public static Quat operator *(Quat q, Quat r) => new(
        q.Y * r.Z - q.Z * r.Y + r.W * q.X + q.W * r.X,
        q.Z * r.X - q.X * r.Z + r.W * q.Y + q.W * r.Y,
        q.X * r.Y - q.Y * r.X + r.W * q.Z + q.W * r.Z,
        q.W * r.W - q.X * r.X - q.Y * r.Y - q.Z * r.Z);

    public Quat Conjugate() => new(-X, -Y, -Z, W);

    public M4 ToMatrix()
    {
        var mat = M4.Identity();
        var q = this;
        mat[0, 0] = 1 - 2 * (q.Y * q.Y + q.Z * q.Z);
        mat[1, 0] = 2 * (q.X * q.Y - q.W * q.Z);
        mat[2, 0] = 2 * (q.X * q.Z + q.W * q.Y);
        mat[0, 1] = 2 * (q.X * q.Y + q.W * q.Z);
        mat[1, 1] = 1 - 2 * (q.X * q.X + q.Z * q.Z);
        mat[2, 1] = 2 * (q.Y * q.Z - q.W * q.X);
        mat[0, 2] = 2 * (q.X * q.Z - q.W * q.Y);
        mat[1, 2] = 2 * (q.Y * q.Z + q.W * q.X);
        mat[2, 2] = 1 - 2 * (q.X * q.X + q.Y * q.Y);
        return mat;
    }

    public static Quat FromMatrix(M4 m)
    {
        double tr = m[0, 0] + m[1, 1] + m[2, 2];
        if (tr > 0)
        {
            double s = Math.Sqrt(tr + 1);
            double w = 0.5 * s;
            s = 0.5 / s;
            return new Quat((m[1, 2] - m[2, 1]) * s, (m[2, 0] - m[0, 2]) * s, (m[0, 1] - m[1, 0]) * s, w);
        }
        int[] nxt = [1, 2, 0];
        int i = 0;
        if (m[1, 1] > m[0, 0]) i = 1;
        if (m[2, 2] > m[i, i]) i = 2;
        int j = nxt[i], k = nxt[j];
        double ss = Math.Sqrt(m[i, i] - m[j, j] - m[k, k] + 1);
        var q = new double[4];
        q[i] = ss * 0.5;
        if (ss != 0) ss = 0.5 / ss;
        q[3] = (m[j, k] - m[k, j]) * ss;
        q[j] = (m[i, j] + m[j, i]) * ss;
        q[k] = (m[i, k] + m[k, i]) * ss;
        return new Quat(q[0], q[1], q[2], q[3]);
    }

    /// <summary>MakeRotationQuaternion : rotation qui amène s sur t.</summary>
    public static Quat FromTo(Vector3 s, Vector3 t)
    {
        var u = Vector3.Cross(s, t);
        double sin2phi = u.Length();
        if (sin2phi < 1e-6) return new Quat(0, 0, 0, 1);
        u /= (float)sin2phi;
        double cos2phi = Vector3.Dot(s, t);
        double sinphi = Math.Sqrt((1 - cos2phi) / 2), cosphi = Math.Sqrt((1 + cos2phi) / 2);
        return new Quat(sinphi * u.X, sinphi * u.Y, sinphi * u.Z, cosphi);
    }

    public static Quat Slerp(Quat q, Quat r, double t)
    {
        double cosphi = q.X * r.X + q.Y * r.Y + q.Z * r.Z + q.W * r.W;
        if (cosphi < 0) { cosphi = -cosphi; r = new Quat(-r.X, -r.Y, -r.Z, -r.W); }
        double s0, s1;
        if (1 - cosphi > 1e-6)
        {
            double phi = Math.Acos(Math.Min(cosphi, 1)), sinphi = Math.Sin(phi);
            s0 = Math.Sin(phi * (1 - t)) / sinphi;
            s1 = Math.Sin(phi * t) / sinphi;
        }
        else { s0 = 1 - t; s1 = t; }
        return new Quat(s0 * q.X + s1 * r.X, s0 * q.Y + s1 * r.Y, s0 * q.Z + s1 * r.Z, s0 * q.W + s1 * r.W);
    }

    public Vector3 Rotate(Vector3 v)
    {
        var p = new Quat(v.X, v.Y, v.Z, 1);
        var res = this * (p * Conjugate());
        return new Vector3((float)res.X, (float)res.Y, (float)res.Z);
    }
}

public static class VecUtil
{
    public static Vector3 ProjectToPlane(Vector3 nml, Vector3 v) => v - Vector3.Dot(nml, v) * nml;

    public static Vector3 SafeNormalize(Vector3 v)
    {
        float len = v.Length();
        return len < 1e-9f ? Vector3.Zero : v / len;
    }

    public static double LinearInterp(double[] x, double[] y, double val)
    {
        int n = x.Length, i;
        if (val < x[0]) i = 0;
        else if (val >= x[n - 1]) i = n - 2;
        else for (i = 0; i < n - 1; i++) if (val < x[i + 1]) break;
        double m = (y[i + 1] - y[i]) / (x[i + 1] - x[i]);
        double b = y[i] - m * x[i];
        return m * val + b;
    }
}
