// Color por vértice con luz de sol, óxido y niebla. Alfa 0 en el color = brilla solo.
// Las caras son planas: la luz se calcula por vértice y el grano sale de una textura, no de fórmulas por píxel.
Shader "Chatarra/Mundo"
{
    Properties { _Destello ("Destello", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Grano; float4 _SolDir; half4 _SolColor, _AmbCielo, _AmbSuelo, _NieblaColor, _NieblaSol; float _NieblaDens; half _Destello;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half4 col : COLOR; half3 luz : TEXCOORD0; half3 borde : TEXCOORD1; float3 v : TEXCOORD2; float2 uv : TEXCOORD3; half3 nie : TEXCOORD4; };
            v2f vert (appdata i)
            {
                v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.col = i.color;
                float3 w = mul(unity_ObjectToWorld, i.vertex).xyz, n = normalize(UnityObjectToWorldNormal(i.normal)); o.v = (_WorldSpaceCameraPos - w) * _NieblaDens;
                float3 ver = normalize(_WorldSpaceCameraPos - w); half dif = saturate(dot(n, _SolDir.xyz)), b = 1.0 - saturate(dot(n, ver));
                o.luz = lerp(_AmbSuelo.rgb, _AmbCielo.rgb, n.y * 0.5 + 0.5) + _SolColor.rgb * dif; o.borde = _SolColor.rgb * (b * b * b * 0.22 * (0.3 + dif));
                half a = saturate(dot(-ver, _SolDir.xyz)); a = a * a * a; o.nie = lerp(_NieblaColor.rgb, _NieblaSol.rgb, a * a);
                // grano proyectado por la cara dominante; fino en la cabina y grueso en el paisaje
                float3 q = abs(i.normal), org = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23) - _WorldSpaceCameraPos;
                o.uv = (q.y > q.x && q.y > q.z ? i.vertex.xz : q.x > q.z ? i.vertex.zy : i.vertex.xy) * (dot(org, org) < 16.0 ? 0.8125 : 0.05); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half g = tex2D(_Grano, i.uv).r; half3 base = lerp(i.col.rgb * (0.80 + 0.36 * g), half3(0.42, 0.20, 0.10), saturate(g * 4.2 - 2.6) * 0.35);
                half3 c = i.col.a < 0.5 ? i.col.rgb * 1.15 : base * i.luz + i.borde; c = lerp(c, half3(1.0, 0.95, 0.85), _Destello);
                return fixed4(lerp(i.nie, c, exp(-dot(i.v, i.v))), 1);
            }
            ENDCG
        }
    }
}
