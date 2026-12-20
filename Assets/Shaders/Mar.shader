// Mar con oleaje que se desplaza con la nave. La altura es la misma que calcula EscenarioMar.Altura en C#.
Shader "Chatarra/Mar"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _SolDir, _SolColor, _NieblaColor, _NieblaSol, _CieloAlto, _MarHondo, _MarClaro;
            float _NieblaDens, _Reloj, _Avance;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 q : TEXCOORD1; };
            float3 ola(float2 p) // altura y derivadas en x, z
            {
                float a = 0.050 * p.x + 0.0628319 * p.y + _Reloj * 1.1, b = -0.09 * p.x + 0.1570796 * p.y + _Reloj * 1.7, c = 0.16 * p.x + 0.2827433 * p.y + _Reloj * 2.3;
                return float3(0.7 * sin(a) + 0.4 * sin(b) + 0.22 * sin(c),
                    0.7 * 0.050 * cos(a) - 0.4 * 0.09 * cos(b) + 0.22 * 0.16 * cos(c), 0.7 * 0.0628319 * cos(a) + 0.4 * 0.1570796 * cos(b) + 0.22 * 0.2827433 * cos(c));
            }
            v2f vert (float4 v : POSITION)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v).xyz; o.q = float2(w.x, w.z + _Avance); w.y += ola(o.q).x;
                o.w = w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); return o;
            }
            float h2(float2 p) { p = frac(p * float2(0.1031, 0.1030) * 7.0); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float r2(float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 ver = _WorldSpaceCameraPos - i.w; float dist = length(ver); ver /= dist;
                float3 o = ola(i.q); float cerca = saturate(1.0 - dist / 170.0);
                float2 k = i.q * 0.55 + float2(_Reloj * 0.35, _Reloj * 0.6); float a = r2(k), dx = r2(k + float2(0.35, 0)) - a, dz = r2(k + float2(0, 0.35)) - a;
                float3 n = normalize(float3(-o.y * 1.6 - dx * 0.55 * cerca, 1.0, -o.z * 1.6 - dz * 0.55 * cerca));
                float fre = 0.06 + 0.80 * pow(1.0 - saturate(dot(n, ver)), 4.0);
                float3 r = reflect(-ver, n); r.y = abs(r.y);
                float3 cielo = lerp(lerp(_NieblaColor.rgb, _NieblaSol.rgb, pow(saturate(dot(r, _SolDir.xyz)), 5.0)), _CieloAlto.rgb, pow(saturate(r.y * 1.5), 0.62));
                float3 c = lerp(lerp(_MarHondo.rgb, _MarClaro.rgb, saturate(o.x * 0.45 + 0.42)), cielo, fre);
                float brillo = pow(saturate(dot(r, _SolDir.xyz)), 90.0); c += _SolColor.rgb * brillo * 1.4;
                float esp = smoothstep(0.62, 0.95, o.x * 0.50 + r2(i.q * 0.9 + _Reloj * 0.2) * 0.62) * (0.25 + 0.75 * cerca);
                c = lerp(c, (_SolColor.rgb + _NieblaColor.rgb) * 0.55 + 0.12, esp * 0.75);
                float nie = 1.0 - exp(-dist * dist * _NieblaDens * _NieblaDens); float alSol = pow(saturate(dot(-ver, _SolDir.xyz)), 6.0);
                return fixed4(lerp(c, lerp(_NieblaColor.rgb, _NieblaSol.rgb, alSol), nie), 1);
            }
            ENDCG
        }
    }
}
