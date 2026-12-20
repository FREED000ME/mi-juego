// Bóveda barata: lee el cielo ya pintado (dos, para mezclar) y solo añade el disco del sol y la luna.
Shader "Chatarra/Cielo"
{
    SubShader
    {
        Tags { "Queue"="Geometry+400" "RenderType"="Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _CieloA, _CieloB, _Grano; float4 _DiscoDir; half4 _DiscoColor; half _MezclaCielo, _Luna;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 d : TEXCOORD1; };
            v2f vert (float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.d = v.xyz;
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = 0;
                #else
                o.pos.z = o.pos.w * 0.99999;
                #endif
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 c = lerp(tex2D(_CieloA, i.uv).rgb, tex2D(_CieloB, i.uv).rgb, _MezclaCielo);
                float3 d = normalize(i.d); float s = dot(d, _DiscoDir.xyz);
                c = lerp(c, half3(1.0, 0.96, 0.84), smoothstep(0.9982, 0.9987, s) * _DiscoColor.a);
                float3 l = d - float3(-0.41880, 0.29914, 0.85755); float q = dot(l, l);
                half cr = 0.72 + 0.42 * tex2D(_Grano, d.xy * 0.9).r;
                c = lerp(c, half3(0.97, 0.95, 0.86) * cr, smoothstep(0.00384, 0.00336, q) * _Luna);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
