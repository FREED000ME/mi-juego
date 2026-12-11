// Cromacorre — cielo procedural "alucinante" (skybox): degradado de tres colores, caleidoscopio
// que gira, bandas de aurora onduladas, anillos concéntricos y estrellas que titilan.
// Cada nivel cambia la paleta y la simetría desde código.
Shader "Cromacorre/Cielo"
{
    Properties
    {
        _ColorA ("Cénit", Color) = (0.12,0.08,0.35,1)
        _ColorB ("Horizonte", Color) = (0.95,0.35,0.55,1)
        _ColorC ("Acento", Color) = (0.2,0.9,0.85,1)
        _Simetria ("Simetría del caleidoscopio", Float) = 6
        _Velocidad ("Velocidad", Float) = 0.15
        _Intensidad ("Intensidad del patrón", Range(0,1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorA, _ColorB, _ColorC;
            float _Simetria, _Velocidad, _Intensidad;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = _Time.y * _Velocidad;
                float elev = d.y;
                float ang = atan2(d.z, d.x);

                // degradado base
                float3 c = lerp(_ColorB.rgb, _ColorA.rgb, smoothstep(-0.15, 0.85, elev));
                c = lerp(c, _ColorA.rgb * 0.35, smoothstep(0.0, -0.9, elev));

                // caleidoscopio: plegar el ángulo en N sectores espejados
                float sector = 6.2831853 / max(_Simetria, 1.0);
                float a = abs(fmod(ang + t + 31.4159, sector) - sector * 0.5) / sector;
                float r = acos(clamp(elev, -1.0, 1.0));
                float flor = sin(r * 9.0 - t * 4.0 + a * 12.0) * sin(a * 18.0 + r * 5.0 + t * 2.0);
                float petalos = smoothstep(0.25, 0.9, flor);
                c = lerp(c, _ColorC.rgb, petalos * _Intensidad * smoothstep(-0.2, 0.4, elev));

                // aurora: bandas onduladas cerca del horizonte
                float banda = sin(ang * 3.0 + sin(ang * 7.0 + t * 3.0) * 0.8 + t) * 0.08 + 0.18;
                float aurora = exp(-pow((elev - banda) * 9.0, 2.0));
                float3 tonoAurora = 0.5 + 0.5 * cos(6.2831853 * (float3(0.0, 0.33, 0.67) + ang * 0.15 + t * 0.3));
                c += tonoAurora * aurora * 0.55 * _Intensidad;

                // anillos concéntricos hacia el cénit
                float anillos = smoothstep(0.92, 1.0, sin(r * 40.0 - t * 10.0)) * smoothstep(0.3, 0.9, elev);
                c += _ColorC.rgb * anillos * 0.25;

                // estrellas
                float2 celda = floor(float2(ang * 60.0, elev * 60.0));
                float h = hash(celda);
                float2 f = frac(float2(ang * 60.0, elev * 60.0)) - 0.5;
                float estrella = step(0.965, h) * smoothstep(0.22, 0.0, length(f)) * (0.6 + 0.4 * sin(_Time.y * 3.0 + h * 50.0));
                c += estrella * smoothstep(-0.05, 0.3, elev);

                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
