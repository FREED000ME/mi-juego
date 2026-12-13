// Pedal Express — modelos de Meshy (estáticos, instanciados o con esqueleto).
// Textura + tinte por instancia (_Tinte multiplica el color: el mismo modelo pintado de otro color),
// luz con las globales de Tiempo.cs y niebla.
Shader "PedalExpress/Modelo"
{
    Properties { _MainTex ("Textura", 2D) = "white" {} _Tinte ("Tinte", Color) = (1,1,1,1) _Brillo ("Brillo propio", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            float _Noche, _Brillo;
            float4 _AmbCielo, _AmbSuelo;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tinte)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float4 tinte : COLOR; UNITY_FOG_COORDS(2) };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.tinte = UNITY_ACCESS_INSTANCED_PROP(Props, _Tinte);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 tex = tex2D(_MainTex, i.uv).rgb;
                // el tinte afecta más a las zonas claras (pintura) que a las oscuras (llantas, vidrios)
                float lum = dot(tex, float3(0.3, 0.59, 0.11));
                float3 base = lerp(tex, tex * i.tinte.rgb * 1.15, saturate(lum * 1.6) * i.tinte.a);
                float dif = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                float3 amb = lerp(_AmbSuelo.rgb, _AmbCielo.rgb, 0.5 + 0.5 * n.y);
                float3 c = base * (_LightColor0.rgb * dif + amb) + base * _Brillo * (0.3 + _Noche);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return fixed4(c, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "UnityLightingCommon.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wpos : TEXCOORD1; float3 wn : TEXCOORD2; LIGHTING_COORDS(3,4) };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.wpos * _WorldSpaceLightPos0.w);
                float3 c = tex2D(_MainTex, i.uv).rgb * _LightColor0.rgb * saturate(dot(normalize(i.wn), l)) * LIGHT_ATTENUATION(i);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
