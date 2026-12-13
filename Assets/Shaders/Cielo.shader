// Pedal Express — cielo procedural con ciclo de día y noche: degradado, sol, luna y estrellas.
// Globales que pone Tiempo.cs: _CieloCenit, _CieloHorizonte, _DirSol (xyz), _Noche.
Shader "PedalExpress/Cielo"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _CieloCenit, _CieloHorizonte, _DirSol;
            float _Noche;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = lerp(_CieloHorizonte.rgb, _CieloCenit.rgb, smoothstep(-0.05, 0.6, d.y));
                c = lerp(c, _CieloHorizonte.rgb * 0.5, smoothstep(0.0, -0.4, d.y));
                float3 s = normalize(_DirSol.xyz);
                float sd = saturate(dot(d, s));
                c += float3(1.0, 0.85, 0.6) * (pow(sd, 900.0) * 6.0 + pow(sd, 12.0) * 0.25) * (1.0 - _Noche);
                float md = saturate(dot(d, -s));
                c += float3(0.85, 0.9, 1.0) * pow(md, 1600.0) * 3.0 * _Noche;
                float3 celda = floor(d * 180.0);
                float h = hash(celda);
                float estrella = step(0.9965, h) * (0.6 + 0.4 * sin(_Time.y * (2.0 + h * 5.0) + h * 40.0));
                c += estrella * _Noche * saturate(d.y * 4.0);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
