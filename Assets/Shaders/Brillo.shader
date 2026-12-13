// Pedal Express — luz aditiva: charcos de luz de los faroles, neones, sirenas, luces del cruce.
// Con UV (0..1) hace un degradado redondo; las cajas sin UV brillan parejo.
// _SoloNoche = 1: solo se ve de noche (usa la global _Noche).
Shader "PedalExpress/Brillo"
{
    Properties { _SoloNoche ("Solo de noche", Float) = 0 _Fuerza ("Fuerza", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Noche, _SoloNoche, _Fuerza;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color; o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float f = (i.uv.x + i.uv.y < 0.0005) ? 1.0 : saturate(1.0 - d * d);
                float k = lerp(1.0, _Noche, _SoloNoche) * _Fuerza;
                return fixed4(i.col.rgb * f * k, 1);
            }
            ENDCG
        }
    }
}
