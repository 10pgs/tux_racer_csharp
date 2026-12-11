// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Physique de la glisse : équivalent de CControl (src/physics.cpp), avec le même
// solveur ODE23 à pas adaptatif et les mêmes constantes.
using System.Numerics;

namespace TuxRacer;

public sealed class Physics
{
    // physics.h
    const double MaxPaddlingSpeed = 60.0 / 3.6, PaddleFact = 1.0, EarthGrav = 9.81, JumpForceDuration = 0.20;
    const double TuxMass = 20, MinTuxSpeed = 1.4, InitTuxSpeed = 3.0, MaxSurfPen = 0.2;
    public const double TuxYCorr = 0.36;
    const double IdealRollSpeed = 6.0, IdealRollFric = 0.35, MinFrictSpeed = 2.8, MaxFrictForce = 800.0;
    const double MaxTurnAngle = 45, MaxTurnPerp = 400, MaxTurnPen = 0.15, PaddlingDuration = 0.40;
    const double IdealPaddFric = 0.35, MaxPaddForce = 122.5, BrakeForce = 200;
    const double MinTimeStep = 0.01, MaxTimeStep = 0.10, MaxStepDist = 0.20, MaxPosErr = 0.005, MaxVelErr = 0.05;
    const double MaxRollAngle = 30, BrakingRollAngle = 55;
    const double FinAirGrav = 500, FinGrav = 500, FinAirBrake = 20;
    const double ToAirTime = 0.5, ToTime = 0.14;

    readonly CourseTerrain course;
    readonly List<TerrainType> terrains;
    readonly CourseObjects objects;
    readonly double[] surfWeights;

    // État (noms de l'original)
    public Vector3 Pos, Vel, NetForce;
    public Quat Orientation;
    bool orientationInitialized;
    public bool Airborne;
    public double Way;
    double odeTimeStep = -1;

    // Commandes
    public double TurnFact, TurnAnimation;
    public bool IsBraking, IsPaddling, Jumping, JumpCharging, BeginJump;
    public double PaddleTime, JumpAmt, JumpStartTime;
    public double RollFactor, FlipFactor;
    public bool RollLeft, RollRight, FrontFlip, BackFlip;

    // Course
    public bool Finish;
    double finishSpeed;
    double minSpeed, minFrictSpeed;
    public double Time;          // g_game.time
    public int Herring;
    public event Action? HerringCollected;
    public event Action? TreeHit;

    // Forces du pas courant (TForce)
    Vector3 ffSurfNml, ffRollNml, ffVel, ffFrictDir;
    double ffFrictCoeff, ffCompDepth, ffSurfDistance, ffCompression;

    public Physics(CourseTerrain course, List<TerrainType> terrains, CourseObjects objects)
    {
        this.course = course;
        this.terrains = terrains;
        this.objects = objects;
        surfWeights = new double[terrains.Count];
    }

    /// <summary>CControl::Init : Tux au point de départ, petite vitesse dans le sens de la pente.</summary>
    public void Init(Vector3 start)
    {
        Pos = start;
        var nml = course.FindNormal(Pos.X, Pos.Z);
        Vel = M4.Rotation(-90, 'x').TransformVector(nml) * (float)InitTuxSpeed;
        Pos.Y = course.FindY(Pos.X, Pos.Z);
        NetForce = Vector3.Zero;
        orientationInitialized = false;
        Airborne = false;
        Way = 0;
        TurnFact = TurnAnimation = 0;
        IsBraking = IsPaddling = Jumping = JumpCharging = BeginJump = false;
        JumpAmt = 0;
        RollFactor = FlipFactor = 0;
        RollLeft = RollRight = FrontFlip = BackFlip = false;
        odeTimeStep = -1;
        Finish = false;
        Time = 0;
        Herring = 0;
    }

    // ------------------------------------------------------------------ collisions

    /// <summary>
    /// Approximation de CheckTreeCollisions : l'original teste le polyèdre de l'arbre
    /// (losange étiré) contre les sphères de Tux. Ici : rayon de l'arbre à la hauteur de Tux
    /// + rayon du corps de Tux.
    /// </summary>
    bool CheckTreeCollision(Vector3 pos, out Vector3 treeLoc)
    {
        foreach (var t in objects.Trees)
        {
            var d = new Vector2(t.Pos.X - pos.X, t.Pos.Z - pos.Z);
            float reach = t.Diam / 2 + 0.6f;
            if (d.LengthSquared() > reach * reach) continue;
            float hRel = pos.Y + (float)TuxYCorr - t.Pos.Y;           // hauteur du centre de Tux au-dessus du pied
            if (hRel > t.Height) continue;
            float k = Math.Clamp((t.Height - hRel) / (t.Height * 0.85f), 0, 1);
            float radius = t.Diam * 0.5f * k * 0.6f + 0.3f;            // tronc et branches + corps de Tux
            if (d.Length() < radius) { treeLoc = t.Pos; return true; }
        }
        treeLoc = default;
        return false;
    }

    Vector3 lastCollisionPos = new(-999, -999, -999);
    bool lastCollision;

    void AdjustTreeCollision(Vector3 pos, ref Vector3 vel)
    {
        bool hit;
        Vector3 treeLoc;
        if ((pos - lastCollisionPos).LengthSquared() < 0.1f)
        {
            if (!lastCollision || Airborne) return;
            hit = CheckTreeCollision(pos, out treeLoc);
        }
        else
        {
            hit = CheckTreeCollision(pos, out treeLoc);
            if (hit && !lastCollision) TreeHit?.Invoke();
            lastCollisionPos = pos;
            lastCollision = hit;
        }
        if (!hit) return;

        var treeNml = VecUtil.SafeNormalize(new Vector3(pos.X - treeLoc.X, 0, pos.Z - treeLoc.Z));
        double speed = vel.Length() * 0.8;
        double cosTheta = Vector3.Dot(vel, treeNml);
        if (cosTheta < 0)
        {
            double factor = Airborne ? 0.5 : 1.5;
            vel += (float)(-factor * cosTheta) * treeNml;
            vel = VecUtil.SafeNormalize(vel);
        }
        else vel = VecUtil.SafeNormalize(vel);
        speed = Math.Max(speed, minSpeed);
        vel *= (float)speed;
    }

    void CheckItemCollection(Vector3 pos)
    {
        foreach (var it in objects.Items)
        {
            if (!it.Type.Collectable || it.Collected) continue;
            float r = it.Diam / 2 + 0.7f;
            if ((it.Pos - pos).LengthSquared() <= r * r)
            {
                it.Collected = true;
                Herring++;
                HerringCollected?.Invoke();
            }
        }
    }

    // ------------------------------------------------------------------ forces

    Vector3 CalcRollNormal(double speed)
    {
        var vel = VecUtil.SafeNormalize(VecUtil.ProjectToPlane(ffSurfNml, ffVel));
        double rollAngle = IsBraking ? BrakingRollAngle : MaxRollAngle;
        double angle = TurnFact * rollAngle
            * Math.Min(1, Math.Max(0, ffFrictCoeff) / IdealRollFric)
            * Math.Min(1, Math.Max(0, speed - minSpeed) / (IdealRollSpeed - minSpeed));
        return M4.RotateAboutVector(vel, angle).TransformVector(ffSurfNml);
    }

    static readonly double[] AirLog = [-1, 0, 1, 2, 3, 4, 5, 6];
    static readonly double[] AirDrag = [2.25, 1.35, 0.6, 0, -0.35, -0.45, -0.33, -0.9];

    Vector3 CalcAirForce()
    {
        var windVec = -ffVel;
        double windSpeed = windVec.Length();
        if (windSpeed < 1e-9) return Vector3.Zero;
        double re = 34600 * windSpeed;
        double interpol = VecUtil.LinearInterp(AirLog, AirDrag, Math.Log10(re));
        double dragCoeff = Math.Pow(10, interpol);
        double airFact = 0.104 * dragCoeff * windSpeed;
        return (float)airFact * windVec;
    }

    Vector3 CalcSpringForce()
    {
        double springVel = Vector3.Dot(ffVel, ffRollNml);
        double f = Math.Min(ffCompression, 0.05) * 1500;
        f += Math.Clamp(ffCompression - 0.05, 0, 0.12) * 3000;
        f += Math.Max(0, ffCompression - 0.12 - 0.05) * 10000;
        f -= springVel * (ffCompression <= 0.05 ? 1500 : 500);
        f = Math.Clamp(f, 0, 3000);
        return (float)f * ffRollNml;
    }

    Vector3 CalcNormalForce()
    {
        if (ffSurfDistance <= -ffCompDepth)
        {
            ffCompression = -ffSurfDistance - ffCompDepth;
            return CalcSpringForce();
        }
        return Vector3.Zero;
    }

    Vector3 CalcJumpForce()
    {
        if (BeginJump)
        {
            BeginJump = false;
            if (!Airborne) { Jumping = true; JumpStartTime = Time; }
            else Jumping = false;
        }
        if (Jumping && Time - JumpStartTime < JumpForceDuration)
            return new Vector3(0, (float)(294 + JumpAmt * 294), 0);
        Jumping = false;
        return Vector3.Zero;
    }

    Vector3 CalcFrictionForce(double speed, Vector3 nmlForce)
    {
        if ((!Airborne && speed > minFrictSpeed) || Finish)
        {
            double mag = Math.Min(MaxFrictForce, nmlForce.Length() * ffFrictCoeff);
            var frict = (float)mag * ffFrictDir;
            double steer = TurnFact * MaxTurnAngle;
            if (Math.Abs(mag * Math.Sin(steer * Math.PI / 180)) > MaxTurnPerp)
                steer = Math.Asin(MaxTurnPerp / mag) * 180 / Math.PI * TurnFact / Math.Abs(TurnFact);
            frict = M4.RotateAboutVector(ffSurfNml, steer).TransformVector(frict);
            return (float)(1 + MaxTurnPen) * frict;
        }
        return Vector3.Zero;
    }

    Vector3 CalcBrakeForce(double speed)
    {
        if (!Finish)
        {
            if (!Airborne && speed > minFrictSpeed && speed > minSpeed && IsBraking)
                return (float)(ffFrictCoeff * BrakeForce) * ffFrictDir;
            return Vector3.Zero;
        }
        if (!Airborne)
        {
            IsBraking = true;
            return (float)(finishSpeed * course.Info.FinishBrake) * ffFrictDir;
        }
        return (float)(finishSpeed * FinAirBrake) * ffFrictDir;
    }

    Vector3 CalcPaddleForce(double speed)
    {
        if (IsPaddling && Time - PaddleTime >= PaddlingDuration) IsPaddling = false;
        if (!IsPaddling) return Vector3.Zero;
        Vector3 f;
        if (Airborne)
            f = Orientation.Rotate(new Vector3(0, 0, (float)(-TuxMass * EarthGrav / 4.0)));
        else
        {
            double factor = -Math.Min(MaxPaddForce, MaxPaddForce * (MaxPaddlingSpeed - speed) / MaxPaddlingSpeed
                                                   * Math.Min(1, ffFrictCoeff / IdealPaddFric));
            f = (float)factor * ffFrictDir;
        }
        return (float)PaddleFact * f;
    }

    Vector3 CalcGravitationForce()
    {
        if (!Finish) return new Vector3(0, (float)(-EarthGrav * TuxMass), 0);
        return new Vector3(0, (float)(Airborne ? -FinAirGrav : -FinGrav), 0);
    }

    Vector3 CalcNetForce(Vector3 pos, Vector3 vel)
    {
        ffVel = vel;
        double speed = vel.Length();
        ffFrictDir = -VecUtil.SafeNormalize(vel);

        course.SurfaceWeights(pos.X, pos.Z, surfWeights);
        ffFrictCoeff = ffCompDepth = 0;
        for (int i = 0; i < terrains.Count; i++)
        {
            ffFrictCoeff += surfWeights[i] * terrains[i].Friction;
            ffCompDepth += surfWeights[i] * terrains[i].Depth;
        }

        var (nml, d) = course.LocalPlane(pos);
        ffSurfNml = nml;
        ffRollNml = CalcRollNormal(speed);
        ffSurfDistance = Vector3.Dot(nml, pos) + d;
        Airborne = ffSurfDistance > 0;

        // même ordre que l'original
        var grav = CalcGravitationForce();
        var nmlForce = CalcNormalForce();
        var jump = CalcJumpForce();
        var frict = CalcFrictionForce(speed, nmlForce);
        var brake = CalcBrakeForce(speed);
        var air = CalcAirForce();
        var paddle = CalcPaddleForce(speed);
        return jump + grav + nmlForce + frict + air + brake + paddle;
    }

    // ------------------------------------------------------------------ solveur ODE23

    static readonly double[,] Coeff =
    {
        { 0.0, 1.0 / 2, 0.0, 2.0 / 9 },
        { 0.0, 0.0, 3.0 / 4, 1.0 / 3 },
        { 0.0, 0.0, 0.0, 4.0 / 9 },
        { 0.0, 0.0, 0.0, 0.0 },
    };
    static readonly double[] ErrMat = [-5.0 / 72, 1.0 / 12, 1.0 / 9, -1.0 / 8];
    const double TimestepExp = 1.0 / 3;

    static double AdjustTimeStep(double h, Vector3 vel)
    {
        double speed = vel.Length();
        h = Math.Clamp(h, MinTimeStep, Math.Max(MinTimeStep, MaxStepDist / Math.Max(speed, 1e-9)));
        return Math.Min(h, MaxTimeStep);
    }

    void SolveOdeSystem(double timestep)
    {
        double h = odeTimeStep < 0 ? AdjustTimeStep(timestep, Vel) : odeTimeStep;
        double t = 0, err = 0, tol = 0;
        var newPos = Pos; var newVel = Vel; var newF = NetForce;
        bool done = false;
        // k[étape][composante] : 0-2 position, 3-5 vitesse
        var k = new double[4, 6];

        while (!done)
        {
            if (t >= timestep) break;
            if (1.1 * h > timestep - t) { h = timestep - t; done = true; }
            var savedPos = newPos; var savedVel = newVel; var savedF = newF;
            bool failed = false;

            for (; ; )
            {
                double[] init = [newPos.X, newPos.Y, newPos.Z, newVel.X, newVel.Y, newVel.Z];
                void Update(int step, Vector3 v, Vector3 f)
                {
                    k[step, 0] = h * v.X; k[step, 1] = h * v.Y; k[step, 2] = h * v.Z;
                    k[step, 3] = h * f.X / TuxMass; k[step, 4] = h * f.Y / TuxMass; k[step, 5] = h * f.Z / TuxMass;
                }
                double Next(int comp, int step)
                {
                    double val = init[comp];
                    for (int i = 0; i < step; i++) val += Coeff[i, step] * k[i, comp];
                    return val;
                }
                Update(0, newVel, newF);
                for (int i = 1; i < 4; i++)
                {
                    newPos = new Vector3((float)Next(0, i), (float)Next(1, i), (float)Next(2, i));
                    newVel = new Vector3((float)Next(3, i), (float)Next(4, i), (float)Next(5, i));
                    newF = CalcNetForce(newPos, newVel);
                    Update(i, newVel, newF);
                }
                double Final(int comp)
                {
                    double val = init[comp];
                    for (int i = 0; i < 3; i++) val += Coeff[i, 3] * k[i, comp];
                    return val;
                }
                newPos = new Vector3((float)Final(0), (float)Final(1), (float)Final(2));
                newVel = new Vector3((float)Final(3), (float)Final(4), (float)Final(5));

                double totPos = 0, totVel = 0;
                for (int c = 0; c < 6; c++)
                {
                    double e = 0;
                    for (int i = 0; i < 4; i++) e += ErrMat[i] * k[i, c];
                    if (c < 3) totPos += e * e; else totVel += e * e;
                }
                totPos = Math.Sqrt(totPos); totVel = Math.Sqrt(totVel);
                if (totPos / MaxPosErr > totVel / MaxVelErr) { err = totPos; tol = MaxPosErr; }
                else { err = totVel; tol = MaxVelErr; }

                if (err > tol && h > MinTimeStep + 1e-6)
                {
                    done = false;
                    if (!failed) { failed = true; h *= Math.Max(0.5, 0.8 * Math.Pow(tol / err, TimestepExp)); }
                    else h *= 0.5;
                    h = AdjustTimeStep(h, savedVel);
                    newPos = savedPos; newVel = savedVel; newF = savedF;
                }
                else break;
            }

            t += h;
            newF = CalcNetForce(newPos, newVel);
            if (!failed)
            {
                double temp = 1.25 * Math.Pow(err / tol, TimestepExp);
                h = temp > 0.2 ? h / temp : 5 * h;
            }
            h = AdjustTimeStep(h, newVel);
            AdjustTreeCollision(newPos, ref newVel);
            CheckItemCollection(newPos);
        }
        odeTimeStep = h;
        NetForce = newF;
        var last = Pos;
        Vel = newVel;
        Pos = newPos;
        Way += (Pos - last).Length();
    }

    // ------------------------------------------------------------------ mise à jour

    /// <summary>CControl::UpdatePlayerPos. Renvoie true quand la course est terminée.</summary>
    public bool Update(double dt, CharShape shape)
    {
        bool over = false;
        if (Finish) { minSpeed = 0; minFrictSpeed = 0; }
        else { minSpeed = MinTuxSpeed; minFrictSpeed = MinFrictSpeed; }

        if (dt > 2e-6) SolveOdeSystem(dt);

        var (surfNml, d) = course.LocalPlane(Pos);
        double distFromSurface = Vector3.Dot(surfNml, Pos) + d;
        double speed = Vel.Length();

        // AdjustVelocity
        double s = Math.Max(minSpeed, speed);
        Vel = VecUtil.SafeNormalize(Vel) * (float)s;
        if (Finish && s < 3) over = true;

        // AdjustPosition : Tux ne s'enfonce pas de plus de 20 cm
        if (distFromSurface < -MaxSurfPen)
            Pos += (float)(-MaxSurfPen - distFromSurface) * surfNml;

        // SetTuxPosition : bords de la zone jouable et ligne d'arrivée
        float boundary = (course.Info.Width - course.Info.PlayWidth) / 2;
        Pos.X = Math.Clamp(Pos.X, boundary, course.Info.Width - boundary);
        if (Pos.Z > 0) Pos.Z = 0;
        if (!Finish && -Pos.Z >= course.Info.PlayLength)
        {
            Finish = true;
            finishSpeed = speed;
        }

        var orient = AdjustOrientation(dt, distFromSurface, surfNml);
        shape.SetRoot(Pos + new Vector3(0, (float)TuxYCorr, 0), orient);

        double paddlingFactor = 0, flapFactor = 0;
        if (IsPaddling)
        {
            double f = (Time - PaddleTime) / PaddlingDuration;
            if (Airborne) flapFactor = f; else paddlingFactor = f;
        }
        var localForce = Orientation.Conjugate().Rotate(NetForce);
        if (Jumping) flapFactor = (Time - JumpStartTime) / JumpForceDuration;
        shape.AdjustJoints(TurnAnimation, IsBraking, paddlingFactor, speed, localForce, flapFactor);
        return over;
    }

    Vector3 AdjustRollVector(Vector3 vel, Vector3 zvec)
    {
        var v = VecUtil.SafeNormalize(VecUtil.ProjectToPlane(zvec, vel));
        return M4.RotateAboutVector(v, TurnFact * (IsBraking ? BrakingRollAngle : MaxRollAngle)).TransformVector(zvec);
    }

    /// <summary>CCharShape::AdjustOrientation : Tux suit la pente, s'incline dans les virages.</summary>
    M4 AdjustOrientation(double dt, double distFromSurface, Vector3 surfNml)
    {
        Vector3 newY, newZ;
        if (distFromSurface > 0)
        {
            newY = VecUtil.SafeNormalize(Vel);
            newZ = VecUtil.SafeNormalize(VecUtil.ProjectToPlane(newY, new Vector3(0, -1, 0)));
            newZ = AdjustRollVector(Vel, newZ);
        }
        else
        {
            newZ = AdjustRollVector(Vel, -surfNml);
            newY = VecUtil.SafeNormalize(VecUtil.ProjectToPlane(surfNml, Vel));
        }
        var newX = Vector3.Cross(newY, newZ);
        var newOrient = Quat.FromMatrix(M4.FromAxes(newX, newY, newZ));
        if (!orientationInitialized) { orientationInitialized = true; Orientation = newOrient; }

        double tc = distFromSurface > 0 ? ToAirTime : ToTime;
        Orientation = Quat.Slerp(Orientation, newOrient, Math.Min(dt / tc, 1));
        var cob = Orientation.ToMatrix();

        // Figures (rotation et salto)
        var y = new Vector3((float)cob[1, 0], (float)cob[1, 1], (float)cob[1, 2]);
        cob = M4.RotateAboutVector(y, RollFactor * 360) * cob;
        var x = new Vector3((float)cob[0, 0], (float)cob[0, 1], (float)cob[0, 2]);
        cob = M4.RotateAboutVector(x, FlipFactor * 360) * cob;
        return cob;
    }
}
