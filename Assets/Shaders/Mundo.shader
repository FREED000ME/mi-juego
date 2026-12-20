// Color por vértice con luz de sol, óxido procedural y niebla de arena. Alfa 0 en el color = brilla solo.
Shader "Chatarra/Mundo"
{
    Properties { _Destello ("Destello", Float) = 0 }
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
            float4 _SolDir, _SolColor, _AmbCielo, _AmbSuelo, _NieblaColor, _NieblaSol;
            float _NieblaDens, _Destello;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 col : COLOR; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 o : TEXCOORD2; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color;
                o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.o = v.vertex.xyz; return o;
            }
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float ruido(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 ver = _WorldSpaceCameraPos - i.w; float dist = length(ver); ver /= max(dist, 0.001);
                // grano más fino de cerca (cabina) y más grande de lejos
                float esc = dist < 4.0 ? 26.0 : 1.6;
                float g = ruido(i.o * esc) * 0.6 + ruido(i.o * esc * 2.7) * 0.4;
                float3 base = i.col.rgb * (0.80 + 0.36 * g);
                base = lerp(base, float3(0.42, 0.20, 0.10), smoothstep(0.62, 0.86, g) * 0.35);
                float dif = saturate(dot(n, _SolDir.xyz));
                float3 amb = lerp(_AmbSuelo.rgb, _AmbCielo.rgb, n.y * 0.5 + 0.5);
                float borde = pow(1.0 - saturate(dot(n, ver)), 3.0) * 0.22;
                float3 c = base * (amb + _SolColor.rgb * dif) + _SolColor.rgb * borde * (0.3 + dif);
                c = lerp(i.col.rgb * 1.15, c, step(0.5, i.col.a));
                c = lerp(c, float3(1.0, 0.95, 0.85), _Destello);
                float nie = 1.0 - exp(-dist * dist * _NieblaDens * _NieblaDens);
                float alSol = pow(saturate(dot(-ver, _SolDir.xyz)), 6.0);
                c = lerp(c, lerp(_NieblaColor.rgb, _NieblaSol.rgb, alSol), nie);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
