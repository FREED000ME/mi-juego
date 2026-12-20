// Estrellas grandes: una sola malla de puntitos que titilan. Casi no cuestan y quedan nítidas.
Shader "Chatarra/Estrellas"
{
    SubShader
    {
        Tags { "Queue"="Geometry+401" "RenderType"="Background" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Reloj; half _Estrellas;
            struct v2f { float4 pos : SV_POSITION; half3 col : COLOR; half2 uv : TEXCOORD0; };
            v2f vert (float4 v : POSITION, half4 c : COLOR, float2 uv : TEXCOORD0)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; half y = normalize(v.xyz).y;
                o.col = c.rgb * _Estrellas * smoothstep(0.02, 0.22, y) * (0.72 + 0.28 * sin(_Reloj * (1.0 + c.a * 5.0) + c.a * 90.0));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = 0;
                #else
                o.pos.z = o.pos.w * 0.99999;
                #endif
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { half f = saturate(1.0 - dot(i.uv, i.uv)); return fixed4(i.col * f * f, 1); }
            ENDCG
        }
    }
}
