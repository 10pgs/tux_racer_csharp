// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Shader qui reproduit l'éclairage fixe OpenGL de l'original (2 lumières directionnelles + brouillard linéaire).
using System.Numerics;
using Raylib_cs;

namespace TuxRacer;

public sealed class TerrainShader : IDisposable
{
    const string Vs = """
        #version 330
        in vec3 vertexPosition;
        in vec2 vertexTexCoord;
        in vec3 vertexNormal;
        in vec4 vertexColor;
        uniform mat4 mvp;
        uniform mat4 matModel;
        out vec2 fragTexCoord;
        out vec4 fragColor;
        out vec3 fragNormal;
        out vec3 fragPos;
        void main() {
            fragTexCoord = vertexTexCoord;
            fragColor = vertexColor;
            fragNormal = normalize(transpose(inverse(mat3(matModel))) * vertexNormal);
            fragPos = vec3(matModel * vec4(vertexPosition, 1.0));
            gl_Position = mvp * vec4(vertexPosition, 1.0);
        }
        """;

    const string Fs = """
        #version 330
        in vec2 fragTexCoord;
        in vec4 fragColor;
        in vec3 fragNormal;
        in vec3 fragPos;
        uniform sampler2D texture0;
        uniform vec4 colDiffuse;
        uniform vec3 lightDir0;  uniform vec4 lightDiff0;  uniform vec4 lightAmb0;
        uniform vec3 lightDir1;  uniform vec4 lightDiff1;  uniform vec4 lightAmb1;
        uniform vec3 viewPos;
        uniform vec4 fogColor;
        uniform float fogStart;
        uniform float fogEnd;
        uniform int fogOn;
        uniform float alphaCut;
        out vec4 finalColor;
        void main() {
            vec4 tex = texture(texture0, fragTexCoord);
            if (tex.a < alphaCut) discard;
            vec3 n = normalize(fragNormal);
            vec3 light = lightAmb0.rgb + lightAmb1.rgb
                       + lightDiff0.rgb * max(dot(n, lightDir0), 0.0)
                       + lightDiff1.rgb * max(dot(n, lightDir1), 0.0);
            vec3 rgb = tex.rgb * colDiffuse.rgb * min(light, vec3(1.0));
            if (fogOn != 0) {
                float d = length(fragPos - viewPos);
                float f = clamp((fogEnd - d) / max(fogEnd - fogStart, 0.001), 0.0, 1.0);
                rgb = mix(fogColor.rgb, rgb, f);
            }
            finalColor = vec4(rgb, tex.a * fragColor.a);
        }
        """;

    public Shader Shader { get; }
    readonly int locAlphaCut;
    readonly int locDir0, locDiff0, locAmb0, locDir1, locDiff1, locAmb1, locView, locFogCol, locFogStart, locFogEnd, locFogOn;

    public TerrainShader()
    {
        Shader = Raylib.LoadShaderFromMemory(Vs, Fs);
        int L(string n) => Raylib.GetShaderLocation(Shader, n);
        locDir0 = L("lightDir0"); locDiff0 = L("lightDiff0"); locAmb0 = L("lightAmb0");
        locDir1 = L("lightDir1"); locDiff1 = L("lightDiff1"); locAmb1 = L("lightAmb1");
        locView = L("viewPos"); locFogCol = L("fogColor");
        locFogStart = L("fogStart"); locFogEnd = L("fogEnd"); locFogOn = L("fogOn");
        locAlphaCut = L("alphaCut");
    }

    public void SetLighting(Lighting l)
    {
        Raylib.SetShaderValue(Shader, locDir0, l.LightDir[0], ShaderUniformDataType.Vec3);
        Raylib.SetShaderValue(Shader, locDiff0, l.Diffuse[0], ShaderUniformDataType.Vec4);
        Raylib.SetShaderValue(Shader, locAmb0, l.Ambient[0], ShaderUniformDataType.Vec4);
        Raylib.SetShaderValue(Shader, locDir1, l.LightDir[1], ShaderUniformDataType.Vec3);
        Raylib.SetShaderValue(Shader, locDiff1, l.Diffuse[1], ShaderUniformDataType.Vec4);
        Raylib.SetShaderValue(Shader, locAmb1, l.Ambient[1], ShaderUniformDataType.Vec4);
        Raylib.SetShaderValue(Shader, locFogCol, l.FogColor, ShaderUniformDataType.Vec4);
        Raylib.SetShaderValue(Shader, locFogStart, l.FogStart, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(Shader, locFogEnd, l.FogEnd, ShaderUniformDataType.Float);
    }

    public void SetFrame(Vector3 viewPos, bool fogOn)
    {
        Raylib.SetShaderValue(Shader, locView, viewPos, ShaderUniformDataType.Vec3);
        Raylib.SetShaderValue(Shader, locFogOn, fogOn ? 1 : 0, ShaderUniformDataType.Int);
    }

    /// <summary>Seuil de transparence : 0 pour le terrain (fondu), 0.5 pour les arbres et objets.</summary>
    public void SetAlphaCut(float cut) => Raylib.SetShaderValue(Shader, locAlphaCut, cut, ShaderUniformDataType.Float);

    public void Dispose() => Raylib.UnloadShader(Shader);
}
