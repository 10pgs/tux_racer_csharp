// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Caméra libre de prototypage (n'existe pas dans l'original).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class FreeCamera
{
    public Vector3 Position;
    public float Yaw;    // radians, 0 = regarde vers -Z (vers le bas de la piste)
    public float Pitch;  // radians, positif = vers le haut
    public float Speed = 15f;
    public float FovY = 60f; // param.fov de l'original

    public Vector3 Forward => new(
        MathF.Cos(Pitch) * MathF.Sin(Yaw),
        MathF.Sin(Pitch),
        -MathF.Cos(Pitch) * MathF.Cos(Yaw));

    public Vector3 Right => new(MathF.Cos(Yaw), 0, MathF.Sin(Yaw));

    public void Update(float dt)
    {
        // Regard : souris (bouton droit maintenu) ou flèches.
        if (Raylib.IsMouseButtonPressed(MouseButton.Right)) Raylib.DisableCursor();
        if (Raylib.IsMouseButtonReleased(MouseButton.Right)) Raylib.EnableCursor();
        if (Raylib.IsMouseButtonDown(MouseButton.Right))
        {
            var d = Raylib.GetMouseDelta();
            Yaw += d.X * 0.003f;
            Pitch -= d.Y * 0.003f;
        }
        const float keyLook = 1.5f;
        if (Raylib.IsKeyDown(KeyboardKey.Left)) Yaw -= keyLook * dt;
        if (Raylib.IsKeyDown(KeyboardKey.Right)) Yaw += keyLook * dt;
        if (Raylib.IsKeyDown(KeyboardKey.Up)) Pitch += keyLook * dt;
        if (Raylib.IsKeyDown(KeyboardKey.Down)) Pitch -= keyLook * dt;
        Pitch = Math.Clamp(Pitch, -1.55f, 1.55f);

        // Déplacement. Raylib lit la position physique des touches : WASD sur un clavier
        // QWERTY = ZQSD sur AZERTY. E/Espace monte, Q (A en AZERTY)/Ctrl descend, Maj accélère.
        var move = Vector3.Zero;
        if (Raylib.IsKeyDown(KeyboardKey.W)) move += Forward;
        if (Raylib.IsKeyDown(KeyboardKey.S)) move -= Forward;
        if (Raylib.IsKeyDown(KeyboardKey.D)) move += Right;
        if (Raylib.IsKeyDown(KeyboardKey.A)) move -= Right;
        if (Raylib.IsKeyDown(KeyboardKey.E) || Raylib.IsKeyDown(KeyboardKey.Space)) move += Vector3.UnitY;
        if (Raylib.IsKeyDown(KeyboardKey.Q) || Raylib.IsKeyDown(KeyboardKey.LeftControl)) move -= Vector3.UnitY;
        if (move != Vector3.Zero)
        {
            float speed = Speed * (Raylib.IsKeyDown(KeyboardKey.LeftShift) ? 4f : 1f);
            Position += Vector3.Normalize(move) * speed * dt;
        }
    }

    public Camera3D ToCamera3D() => new()
    {
        Position = Position,
        Target = Position + Forward,
        Up = Vector3.UnitY,
        FovY = FovY,
        Projection = CameraProjection.Perspective,
    };
}
