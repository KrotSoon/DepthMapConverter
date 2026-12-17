namespace DepthMap.Rendering;

// Исходные тексты шейдеров (GLSL 1.20)
internal static class Shaders
{
    public const string Vertex = """
        #version 120
        uniform float uDepthMin;
        uniform float uDepthMax;
        varying vec3 vNormal;
        varying vec3 vEyePos;
        varying float vDepthT;

        void main()
        {
            vec4 eye = gl_ModelViewMatrix * gl_Vertex;
            vEyePos = eye.xyz;
            vNormal = gl_NormalMatrix * gl_Normal;
            float depth = -gl_Vertex.z;                      // model Z = -depth
            vDepthT = clamp((depth - uDepthMin) / max(uDepthMax - uDepthMin, 1e-9), 0.0, 1.0);
            gl_Position = gl_ProjectionMatrix * eye;
        }
        """;

    public const string Fragment = """
        #version 120
        uniform int uLighting;       // 0 - none, 1 - Lambert, 2 - Blinn-Phong
        uniform int uColorByDepth;   // 1 - color by depth
        uniform vec3 uBaseColor;
        varying vec3 vNormal;
        varying vec3 vEyePos;
        varying float vDepthT;

        vec3 depthRamp(float t)
        {
            // near - red/orange, middle - yellow/green, far - blue
            vec3 c0 = vec3(0.85, 0.20, 0.10);
            vec3 c1 = vec3(0.95, 0.80, 0.20);
            vec3 c2 = vec3(0.25, 0.70, 0.45);
            vec3 c3 = vec3(0.15, 0.30, 0.85);
            if (t < 0.333) return mix(c0, c1, t / 0.333);
            if (t < 0.667) return mix(c1, c2, (t - 0.333) / 0.334);
            return mix(c2, c3, (t - 0.667) / 0.333);
        }

        void main()
        {
            vec3 base = uColorByDepth == 1 ? depthRamp(vDepthT) : uBaseColor;
            if (uLighting == 0) { gl_FragColor = vec4(base, 1.0); return; }

            vec3 N = normalize(vNormal);
            if (!gl_FrontFacing) N = -N;                     // light the back side too
            vec3 L = normalize(vec3(0.35, 0.45, 1.0));       // light source near the camera
            vec3 V = normalize(-vEyePos);                    // direction to the viewer

            float ambient = 0.18;
            float diffuse = max(dot(N, L), 0.0);             // Lambert: cos(L, N)
            float specular = 0.0;
            if (uLighting == 2 && diffuse > 0.0)
            {
                vec3 H = normalize(L + V);                   // half-way vector
                specular = pow(max(dot(N, H), 0.0), 48.0);   // shininess alpha = 48
            }

            vec3 color = base * (ambient + (1.0 - ambient) * diffuse) + vec3(0.30) * specular;
            gl_FragColor = vec4(color, 1.0);
        }
        """;
}
