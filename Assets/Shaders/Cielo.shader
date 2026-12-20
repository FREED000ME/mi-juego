// Cielo de cada nivel: degradado, nubes altas, cúmulos, sol, luna, estrellas, Vía Láctea y una galaxia espiral.
// Los valores salen de Ambiente.cs y se mezclan durante el vuelo.
Shader "Chatarra/Cielo"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _NieblaColor, _NieblaSol, _CieloAlto, _DiscoDir, _DiscoColor, _NubeClara, _NubeOscura;
            float _Reloj, _Estrellas, _Nubes, _Cumulos, _Luna;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float h2(float2 p) { p = frac(p * float2(0.1031, 0.1030) * 7.0); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float r2(float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y);
            }
            float r3(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float2 p) { float v = 0, a = 0.5; for (int k = 0; k < 4; k++) { v += a * r2(p); p = p * 2.1 + 7.3; a *= 0.5; } return v; }
            float fb3(float3 p) { return r3(p) * 0.55 + r3(p * 2.3 + 5.1) * 0.29 + r3(p * 5.1 + 9.7) * 0.16; }
            float3 capa(float3 d, float esc, float corte, float tam)
            {
                float3 q = d * esc + 40.0, c = floor(q); float h = h3(c);
                float3 p = c + 0.5 + (float3(h3(c + 11.0), h3(c + 23.0), h3(c + 37.0)) - 0.5) * 0.6;
                float b = step(corte, h) * smoothstep(tam, 0.0, length(q - p)); b *= 0.72 + 0.28 * sin(_Reloj * (1.0 + h * 5.0) + h * 90.0);
                return lerp(float3(0.70, 0.82, 1.0), float3(1.0, 0.86, 0.66), h3(c + 51.0)) * b;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float s = saturate(dot(d, _DiscoDir.xyz));
                float3 hor = lerp(_NieblaColor.rgb, _NieblaSol.rgb, pow(s, 6.0));
                float3 c = lerp(hor, _CieloAlto.rgb, pow(saturate(d.y * 1.5), 0.62));
                if (_Estrellas > 0.01)
                {
                    float ve = _Estrellas * smoothstep(0.02, 0.22, d.y);
                    // Vía Láctea: banda con núcleo cálido y vetas de polvo
                    float b = dot(d, normalize(float3(0.80, 0.35, -0.25))); float f = fb3(d * 4.0 + 3.0);
                    float banda = exp(-b * b * 13.0), polvo = smoothstep(0.46, 0.66, fb3(d * 7.0 + 12.0)) * exp(-b * b * 60.0);
                    float nuc = exp(-dot(d - normalize(float3(0.30, 0.42, 1.0)), d - normalize(float3(0.30, 0.42, 1.0))) * 4.0);
                    float3 via = lerp(float3(0.20, 0.26, 0.62), float3(0.95, 0.62, 0.50), nuc) * banda * (0.20 + f * 0.95) * (1.0 - polvo * 0.75);
                    via += float3(0.62, 0.16, 0.48) * banda * pow(saturate(fb3(d * 5.0 + 31.0) * 1.35 - 0.35), 2.0) * 1.1;
                    // galaxia espiral inclinada
                    float3 g = normalize(float3(-0.46, 0.46, 0.85)), u = normalize(cross(g, float3(0.25, 1, 0))), w = cross(u, g);
                    float2 p = float2(dot(d, u), dot(d, w) * 2.1) * 5.6; float r = length(p) + 0.001; float lado = step(0.0, dot(d, g));
                    float an = atan2(p.y, p.x) + _Reloj * 0.01, brazo = pow(0.5 + 0.5 * cos(2.0 * an + log(r) * 5.0), 2.0);
                    float3 gal = (float3(1.0, 0.86, 0.64) * exp(-r * r * 22.0) * 1.3 + lerp(float3(0.95, 0.55, 0.75), float3(0.40, 0.66, 1.0), saturate(r)) * brazo * exp(-r * 2.6) * smoothstep(0.0, 0.2, r) * 1.25) * lado;
                    float3 est = capa(d, 62.0, 0.90, 0.16) + capa(d, 120.0, 0.82, 0.20) * 0.6 * (0.5 + banda * 1.5) + capa(d, 26.0, 0.95, 0.10) * 1.6;
                    c += (via * 0.62 + gal + est) * ve;
                }
                // luna con cráteres
                if (_Luna > 0.01)
                {
                    float3 l = normalize(float3(-0.42, 0.30, 0.86)); float q = length(d - l);
                    float m = smoothstep(0.062, 0.058, q); float cr = 0.80 + 0.28 * r3(d * 46.0) - 0.16 * smoothstep(0.5, 0.75, r3(d * 24.0 + 5.0));
                    c = lerp(c, float3(0.97, 0.95, 0.86) * cr, m * _Luna); c += float3(0.45, 0.55, 0.75) * exp(-q * 9.0) * 0.30 * _Luna;
                }
                // nubes altas
                float2 uv = d.xz / (abs(d.y) + 0.14); float n = fbm(uv * float2(0.55, 1.5) + float2(_Reloj * 0.004, 0));
                float nube = smoothstep(0.50, 0.78, n) * saturate(d.y * 5.0) * _Nubes;
                c = lerp(c, lerp(_NubeOscura.rgb, _NubeClara.rgb, pow(s, 3.0) * 0.7 + smoothstep(0.7, 0.5, n) * 0.5), nube * 0.75);
                c += _DiscoColor.rgb * (pow(s, 24.0) * 0.30 + pow(s, 220.0) * 0.5) * _DiscoColor.a;
                c = lerp(c, float3(1.0, 0.96, 0.84), smoothstep(0.9982, 0.9987, s) * _DiscoColor.a);
                // cúmulos: torres de algodón sobre el horizonte, iluminadas desde arriba
                if (_Cumulos > 0.01 && d.y > -0.02 && d.y < 0.42)
                {
                    float az = atan2(d.x, d.z) * 3.2; float2 cu = float2(az + _Reloj * 0.006, d.y * 9.0);
                    float base = fbm(float2(cu.x * 0.9, 3.0)) * 0.46 + 0.02, den = fbm(cu * 1.5 + 4.0);
                    float alto = saturate(1.0 - d.y / max(0.04, base * 0.62)), m = smoothstep(0.50, 0.62, den * 0.62 + alto * 0.42) * smoothstep(-0.01, 0.035, d.y);
                    float luzN = saturate((den - fbm(cu * 1.5 + 4.0 + float2(0.10, 0.22))) * 3.5 + 0.45 + s * 0.35);
                    c = lerp(c, lerp(lerp(_NubeOscura.rgb, hor, 0.35), _NubeClara.rgb, luzN), m * _Cumulos * 0.92);
                }
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
