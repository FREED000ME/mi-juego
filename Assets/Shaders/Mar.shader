// Mar con oleaje que se desplaza con la nave. La altura es la misma que calcula EscenarioMar.Altura en C#.
// El oleaje grande va por vértice; el rizado y la espuma salen de la textura de grano (R = ruido, GB = pendiente).
Shader "Chatarra/Mar"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Grano; float4 _SolDir; half4 _SolColor, _NieblaColor, _NieblaSol, _CieloAlto, _MarHondo, _MarClaro; float _NieblaDens, _Reloj, _Avance;
            struct v2f { float4 pos : SV_POSITION; float3 v : TEXCOORD0; float4 uv : TEXCOORD1; half4 o : TEXCOORD2; };
            v2f vert (float4 v : POSITION)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v).xyz; float2 p = float2(w.x, w.z + _Avance);
                float a = 0.050 * p.x + 0.0628319 * p.y + _Reloj * 1.1, b = -0.09 * p.x + 0.1570796 * p.y + _Reloj * 1.7, c = 0.16 * p.x + 0.2827433 * p.y + _Reloj * 2.3;
                float h = 0.7 * sin(a) + 0.4 * sin(b) + 0.22 * sin(c); w.y += h; o.v = _WorldSpaceCameraPos - w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.o = half4(h, 1.6 * (0.035 * cos(a) - 0.036 * cos(b) + 0.0352 * cos(c)), 1.6 * (0.0439823 * cos(a) + 0.0628319 * cos(b) + 0.0622035 * cos(c)), saturate(1.0 - length(o.v) / 170.0));
                o.uv = float4(p * 0.02 + frac(float2(0.35, 0.6) * 0.03125 * _Reloj), p * 0.03 + frac(_Reloj * 0.00625)); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d2 = dot(i.v, i.v); half3 ver = i.v * rsqrt(d2); half2 riz = (tex2D(_Grano, i.uv.xy).gb - 0.5) * (0.9 * i.o.w);
                half3 n = normalize(half3(-i.o.y - riz.x, 1.0, -i.o.z - riz.y)); half f = 1.0 - saturate(dot(n, ver)); f *= f; half fre = 0.06 + 0.80 * f * f;
                half3 r = reflect(-ver, n); half s = saturate(dot(r, _SolDir.xyz)), s2 = s * s; half3 cielo = lerp(lerp(_NieblaColor.rgb, _NieblaSol.rgb, s2 * s2 * s), _CieloAlto.rgb, sqrt(saturate(abs(r.y) * 1.3)));
                half3 c = lerp(lerp(_MarHondo.rgb, _MarClaro.rgb, saturate(i.o.x * 0.45 + 0.42)), cielo, fre) + _SolColor.rgb * (pow(s, 90.0) * 1.4);
                half esp = saturate((i.o.x * 0.50 + tex2D(_Grano, i.uv.zw).r * 0.62 - 0.62) * 3.0) * (0.25 + 0.75 * i.o.w); c = lerp(c, (_SolColor.rgb + _NieblaColor.rgb) * 0.55 + 0.12, esp * 0.75);
                half a = saturate(dot(-ver, _SolDir.xyz)); a = a * a * a; return fixed4(lerp(lerp(_NieblaColor.rgb, _NieblaSol.rgb, a * a), c, exp(-d2 * _NieblaDens * _NieblaDens)), 1);
            }
            ENDCG
        }
    }
}
