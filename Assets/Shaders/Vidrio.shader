// Cromacorre — vidrio barato para móvil: transparencia + borde de Fresnel + reflejo especular.
// Sin refracción real (no necesita la textura de la cámara).
Shader "Cromacorre/Vidrio"
{
    Properties
    {
        _Color ("Tinte", Color) = (0.85,0.95,1,0.18)
        _Borde ("Color del borde", Color) = (1,1,1,0.9)
        _Potencia ("Potencia del borde", Range(0.5,8)) = 2.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color, _Borde;
            float _Potencia;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 vd : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.vd = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 v = normalize(i.vd);
                float fres = pow(1.0 - saturate(dot(n, v)), _Potencia);
                float3 h = normalize(normalize(_WorldSpaceLightPos0.xyz) + v);
                float esp = pow(saturate(dot(n, h)), 60.0);
                float3 c = lerp(_Color.rgb, _Borde.rgb, fres) + esp;
                float a = saturate(_Color.a + fres * _Borde.a + esp);
                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
