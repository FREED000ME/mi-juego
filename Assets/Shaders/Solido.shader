// Cromacorre — superficie sólida con luz difusa sencilla (pipeline integrado, móvil).
// _Patron dibuja la ayuda para daltonismo según los bits del color: 1 rojo = rayas diagonales,
// 2 amarillo = puntos, 4 azul = líneas horizontales. Los colores mezclados suman sus patrones.
// _Bordes oscurece el borde de cada cara para que se lea la rejilla de bloques.
Shader "Cromacorre/Solido"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Patron ("Patrón (bits de color)", Float) = 0
        _FuerzaPatron ("Fuerza del patrón", Range(0,1)) = 0.16
        _Bordes ("Bordes de rejilla", Range(0,1)) = 1
        _Brillo ("Brillo propio", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            fixed4 _Color;
            float _Patron, _FuerzaPatron, _Bordes, _Brillo;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 wn : TEXCOORD1; float3 opos : TEXCOORD2; float3 on : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.opos = v.vertex.xyz;
                o.on = v.normal;
                return o;
            }

            float bit(float valor, float b) { return fmod(floor(valor / b + 0.001), 2.0); }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 an = abs(normalize(i.on));
                // Coordenadas sobre la cara en espacio de objeto (un cubo de 1 m centrado: -0.5..0.5)
                float2 uv = an.x > 0.5 ? i.opos.zy : (an.y > 0.5 ? i.opos.xz : i.opos.xy);
                uv += 0.5;

                float difusa = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                float cielo = 0.5 + 0.5 * n.y;
                float3 luz = _LightColor0.rgb * difusa * 0.65 + lerp(float3(0.42, 0.42, 0.48), float3(0.62, 0.64, 0.7), cielo);
                float3 c = _Color.rgb * luz;

                // Patrones para daltonismo
                float p = 0;
                float2 w = uv * 4.0;
                if (bit(_Patron, 1) > 0.5) p = max(p, step(0.72, frac(w.x + w.y)));
                if (bit(_Patron, 2) > 0.5) p = max(p, step(length(frac(w) - 0.5), 0.17));
                if (bit(_Patron, 4) > 0.5) p = max(p, step(0.78, frac(w.y)));
                c *= 1.0 - p * _FuerzaPatron;

                // Borde de la cara
                float2 d = min(uv, 1.0 - uv);
                float borde = 1.0 - smoothstep(0.0, 0.06, min(d.x, d.y));
                c *= 1.0 - borde * 0.35 * _Bordes;

                c += _Color.rgb * _Brillo;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
