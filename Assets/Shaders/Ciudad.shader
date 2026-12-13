// Pedal Express — superficie de la ciudad (pipeline integrado, móvil).
// Color por vértice; uv.x dice el tipo: 0 liso, 1 fachada con ventanas (se encienden de noche),
// 2 lámpara (brilla de noche), 3 neón (siempre brilla), 4 asfalto, 5 pasto. uv.y = semilla.
// Variables globales que pone Tiempo.cs: _Noche (0..1), _AmbCielo, _AmbSuelo.
Shader "PedalExpress/Ciudad"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            float _Noche;
            float4 _AmbCielo, _AmbSuelo;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 wn : TEXCOORD1; float4 col : COLOR; float2 uv : TEXCOORD2; UNITY_FOG_COORDS(3) };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.col = v.color;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float dif = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                float3 amb = lerp(_AmbSuelo.rgb, _AmbCielo.rgb, 0.5 + 0.5 * n.y);
                float3 base = i.col.rgb;
                float tipo = i.uv.x;
                float3 emis = 0;
                if (tipo > 0.5 && tipo < 1.5)
                {
                    // ventanas: rejilla de 2.6 m x 3.2 m sobre la fachada
                    float h = abs(n.x) > 0.5 ? i.wpos.z : i.wpos.x;
                    float2 c = float2(h / 2.6, i.wpos.y / 3.2);
                    float2 f = frac(c);
                    float vent = step(0.18, f.x) * step(f.x, 0.82) * step(0.28, f.y) * step(f.y, 0.82) * step(1.2, i.wpos.y) * step(abs(n.y), 0.5);
                    float s = hash(floor(c) + i.uv.y * 7.31);
                    float3 vidrio = float3(0.28, 0.36, 0.45) + 0.12 * s;
                    base = lerp(base, vidrio, vent * 0.85);
                    float encendida = step(0.42, s) * _Noche;
                    emis = vent * encendida * lerp(float3(1.0, 0.82, 0.5), float3(0.65, 0.82, 1.0), step(0.85, s)) * 0.95;
                }
                else if (tipo > 1.5 && tipo < 2.5) { emis = base * (0.1 + 1.3 * _Noche); }
                else if (tipo > 2.5 && tipo < 3.5) { emis = base * (0.55 + 0.5 * _Noche); }
                else if (tipo > 3.5 && tipo < 4.5) { base *= 0.88 + 0.22 * hash(floor(i.wpos.xz * 2.5)); }
                else if (tipo > 4.5) { base *= 0.84 + 0.3 * hash(floor(i.wpos.xz * 1.2)); }
                float3 c2 = base * (_LightColor0.rgb * dif + amb) + emis;
                UNITY_APPLY_FOG(i.fogCoord, c2);
                return fixed4(c2, 1);
            }
            ENDCG
        }
        Pass
        {
            // Luces extra (el faro de la bici de noche)
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "UnityLightingCommon.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 wn : TEXCOORD1; float4 col : COLOR; LIGHTING_COORDS(2,3) UNITY_FOG_COORDS(4) };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.col = v.color;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.wpos * _WorldSpaceLightPos0.w);
                float at = LIGHT_ATTENUATION(i);
                float3 c = i.col.rgb * _LightColor0.rgb * saturate(dot(n, l)) * at;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0,0,0,0));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
