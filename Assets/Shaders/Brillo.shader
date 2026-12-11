// Cromacorre — sin iluminación, transparente, multiplica por el color de vértice
// (estelas, partículas, brillos de objetos). _Redondo recorta un disco suave (gotas).
Shader "Cromacorre/Brillo"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Redondo ("Disco suave", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Mezcla destino", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Redondo;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = i.color;
                float d = length(i.uv - 0.5);
                // gota con brillo: borde suave y un punto claro arriba a la izquierda
                float disco = smoothstep(0.5, 0.38, d);
                float brillo = smoothstep(0.16, 0.0, length(i.uv - float2(0.36, 0.64))) * 0.6;
                c.rgb += brillo * _Redondo;
                c.a *= lerp(1.0, disco, _Redondo);
                return c;
            }
            ENDCG
        }
    }
}
