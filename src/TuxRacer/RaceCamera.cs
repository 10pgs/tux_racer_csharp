// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Caméra de course : modes « au-dessus » (ABOVE, par défaut) et « derrière » (BEHIND)
// de update_view (src/view.cpp).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class RaceCamera
{
    const double MinCameraHeight = 1.5, CameraAngleAboveSlope = 10, PlayerAngleInCamera = 20;
    const double MaxCameraPitch = 40, BehindOrbitTc = 0.06, BehindOrientTc = 0.06;
    const float MaxInterpolation = 0.3f;
    const double BaselineInterpolationSpeed = 4.5, NoInterpolationSpeed = 2.0;

    public enum Mode { Above, Behind }
    public Mode ViewMode = Mode.Above;
    public double Distance = 4.0;
    public Vector3 Position, Dir = -Vector3.UnitZ, Up = Vector3.UnitY;
    Vector3 lastPlayerPos;
    bool initialized;

    public void Reset() { Distance = 4.0; initialized = false; }

    Vector3 MakeViewVector(double courseAngle)
    {
        double rad = (courseAngle - CameraAngleAboveSlope + PlayerAngleInCamera) * Math.PI / 180;
        return new Vector3(0, (float)(Distance * Math.Sin(rad)), (float)(Distance * Math.Cos(rad)));
    }

    public void Update(Physics p, CourseTerrain course, float dt)
    {
        var viewVec = MakeViewVector(course.Info.Angle);
        Vector3 viewPt, viewDir;

        if (ViewMode == Mode.Above || !initialized)
        {
            viewPt = p.Pos + viewVec;
            float ground = course.FindY(viewPt.X, viewPt.Z);
            if (viewPt.Y < ground + MinCameraHeight) viewPt.Y = ground + (float)MinCameraHeight;
            viewVec = viewPt - p.Pos;
            viewDir = -M4.Rotation(PlayerAngleInCamera, 'x').TransformVector(viewVec);
            Up = Vector3.UnitY;
        }
        else
        {
            // BEHIND : la caméra tourne autour de Tux pour rester derrière sa trajectoire.
            double speed = p.Vel.Length();
            double tcMult = 1.0 / Math.Clamp((speed - NoInterpolationSpeed) / (BaselineInterpolationSpeed - NoInterpolationSpeed), 1e-6, 1.0);
            var velDir = VecUtil.SafeNormalize(p.Vel);
            var velProj = VecUtil.SafeNormalize(VecUtil.ProjectToPlane(Vector3.UnitY, velDir));
            if (velProj == Vector3.Zero) velProj = -Vector3.UnitZ;
            viewVec = Quat.FromTo(-Vector3.UnitZ, velProj).Rotate(viewVec);
            var target = p.Pos + viewVec;
            viewPt = InterpolateViewPos(lastPlayerPos, p.Pos, MaxCameraPitch, Position, target,
                                        Distance, dt, BehindOrbitTc * tcMult);
            float ground = course.FindY(viewPt.X, viewPt.Z);
            if (viewPt.Y < ground + MinCameraHeight) viewPt.Y = ground + (float)MinCameraHeight;
            viewVec = viewPt - p.Pos;
            var axis = VecUtil.SafeNormalize(Vector3.Cross(Vector3.UnitY, viewVec));
            viewDir = -M4.RotateAboutVector(axis, PlayerAngleInCamera).TransformVector(viewVec);
            // Lissage de l'orientation (interpolate_view_frame simplifié)
            float a = Math.Min(MaxInterpolation, 1f - MathF.Exp(-dt / (float)(BehindOrientTc * tcMult)));
            viewDir = VecUtil.SafeNormalize(Vector3.Lerp(VecUtil.SafeNormalize(Dir), VecUtil.SafeNormalize(viewDir), a));
        }

        Position = viewPt;
        Dir = VecUtil.SafeNormalize(viewDir);
        lastPlayerPos = p.Pos;
        initialized = true;
    }

    static Vector3 InterpolateViewPos(Vector3 ctrlPos1, Vector3 ctrlPos2, double maxVecAngle, Vector3 pos1, Vector3 pos2,
                                      double dist, float dt, double tc)
    {
        var vec1 = VecUtil.SafeNormalize(pos1 - ctrlPos1);
        var vec2 = VecUtil.SafeNormalize(pos2 - ctrlPos2);
        var q1 = Quat.FromTo(Vector3.UnitY, vec1);
        var q2 = Quat.FromTo(Vector3.UnitY, vec2);
        double alpha = Math.Min(MaxInterpolation, 1 - Math.Exp(-dt / tc));
        q2 = Quat.Slerp(q1, q2, alpha);
        vec2 = q2.Rotate(Vector3.UnitY);
        double theta = (Math.PI / 2 - Math.Acos(Math.Clamp(Vector3.Dot(vec2, Vector3.UnitY), -1, 1))) * 180 / Math.PI;
        if (theta > maxVecAngle)
        {
            var axis = VecUtil.SafeNormalize(Vector3.Cross(Vector3.UnitY, vec2));
            vec2 = M4.RotateAboutVector(axis, theta - maxVecAngle).TransformVector(vec2);
        }
        return ctrlPos2 + (float)dist * vec2;
    }

    public Camera3D ToCamera3D() => new()
    {
        Position = Position,
        Target = Position + Dir,
        Up = Up,
        FovY = 60,
        Projection = CameraProjection.Perspective,
    };
}
