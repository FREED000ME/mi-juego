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
            float _Nubosidad;
            float ruido(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm3(float2 p) { return ruido(p) * 0.5 + ruido(p * 2.07 + 5.3) * 0.3 + ruido(p * 4.13 + 9.1) * 0.2; }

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
                float3 extra = 0;
                float distCam = distance(_WorldSpaceCameraPos, i.wpos);
                float detalle = saturate(1.0 - distCam / 90.0);   // el grano fino se apaga a lo lejos (sin parpadeo)
                if (tipo > 3.5 && tipo < 4.5)
                {
                    // asfalto: grano de agregado, manchas de alquitrán, parches y grietas finas
                    float2 w = i.wpos.xz;
                    float grano = lerp(0.5, hash(floor(w * 38.0)), detalle);
                    float piedras = step(0.93, hash(floor(w * 22.0) + 3.7)) * detalle;
                    float manchas = fbm3(w * 0.18);
                    float parche = smoothstep(0.62, 0.66, ruido(w * 0.06 + 31.0));
                    float grieta = (1.0 - smoothstep(0.0, 0.025, abs(ruido(w * 0.35 + 7.0) - 0.5))) * smoothstep(0.55, 0.7, ruido(w * 0.11 + 2.0)) * detalle;
                    base *= 0.78 + 0.16 * grano + 0.22 * manchas;
                    base = lerp(base, base * 0.72, parche);           // parche de asfalto nuevo, más oscuro
                    base += piedras * 0.07;
                    base *= 1.0 - grieta * 0.55;
                    // mojado: más oscuro, brillo del sol y charcos que reflejan el cielo
                    float mojado = _Nubosidad;
                    float charco = smoothstep(0.58, 0.64, fbm3(w * 0.09 + 13.0)) * mojado;
                    base *= 1.0 - 0.35 * mojado;
                    float3 v = normalize(_WorldSpaceCameraPos - i.wpos);
                    float3 hv = normalize(v + normalize(_WorldSpaceLightPos0.xyz));
                    float brillo = pow(saturate(dot(n, hv)), lerp(24.0, 180.0, max(mojado, charco)));
                    float fres = pow(1.0 - saturate(v.y), 4.0);
                    extra = _LightColor0.rgb * brillo * (0.08 + 0.9 * max(mojado * 0.4, charco)) + _AmbCielo.rgb * fres * (0.04 + 0.6 * charco);
                }
                else if (tipo > 4.5)
                {
                    // pasto: parches de verde amarillento y verde oscuro, mechones y tréboles, algo de tierra
                    float2 w = i.wpos.xz;
                    float grande = fbm3(w * 0.12);
                    float medio = ruido(w * 0.9);
                    float hojas = lerp(0.5, hash(floor(w * 30.0)) * 0.6 + hash(floor(w * float2(55.0, 14.0))) * 0.4, detalle);
                    float3 seco = float3(0.55, 0.6, 0.25), fresco = float3(0.2, 0.45, 0.14), oscuro = float3(0.1, 0.28, 0.09);
                    float3 g = lerp(fresco, seco, smoothstep(0.45, 0.75, grande));
                    g = lerp(g, oscuro, smoothstep(0.55, 0.85, medio) * 0.6);
                    float tierra = smoothstep(0.72, 0.78, ruido(w * 0.25 + 50.0));
                    g = lerp(g, float3(0.36, 0.27, 0.17), tierra * 0.7);
                    float lumBase = dot(base, float3(0.3, 0.59, 0.11)) / 0.4;
                    base = g * (0.75 + 0.5 * hojas) * clamp(lumBase, 0.7, 1.3);
                    base *= 1.0 - 0.2 * _Nubosidad;
                }
                float3 c2 = base * (_LightColor0.rgb * dif + amb) + emis + extra;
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
