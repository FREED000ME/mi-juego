// Tarde baja en el Valle del Óxido: sol grande, bruma de polvo y nubes encendidas.
Shader "Chatarra/Cielo"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _SolDir, _NieblaColor, _NieblaSol, _CieloAlto;
            float _Reloj;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float h2(float2 p) { p = frac(p * float2(0.1031, 0.1030) * 7.0); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float r2(float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p) { float v = 0, a = 0.5; for (int k = 0; k < 4; k++) { v += a * r2(p); p = p * 2.1 + 7.3; a *= 0.5; } return v; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float s = saturate(dot(d, _SolDir.xyz));
                float3 hor = lerp(_NieblaColor.rgb, _NieblaSol.rgb, pow(s, 6.0));
                float3 c = lerp(hor, _CieloAlto.rgb, pow(saturate(d.y * 1.5), 0.62));
                float2 uv = d.xz / (abs(d.y) + 0.14);
                float n = fbm(uv * float2(0.55, 1.5) + float2(_Reloj * 0.004, 0));
                float nube = smoothstep(0.50, 0.78, n) * saturate(d.y * 5.0);
                float3 colN = lerp(float3(0.86, 0.55, 0.42), float3(1.0, 0.90, 0.66), pow(s, 3.0) * 0.7 + smoothstep(0.7, 0.5, n) * 0.5);
                c = lerp(c, colN, nube * 0.75);
                c += float3(1.0, 0.72, 0.38) * (pow(s, 24.0) * 0.30 + pow(s, 220.0) * 0.5);
                c = lerp(c, float3(1.0, 0.96, 0.84), smoothstep(0.9982, 0.9987, s));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
