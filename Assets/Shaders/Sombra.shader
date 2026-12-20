// Pedal Express — sombra plana: aplasta la malla sobre el suelo en la dirección de la luz (sol o luna).
// Se mueve con la hora del día (globales _LuzSombra y _FuerzaSombra que pone Tiempo.cs).
// El stencil evita que dos sombras encimadas se oscurezcan el doble.
Shader "PedalExpress/Sombra"
{
    Properties { _SueloY ("Altura del suelo", Float) = 0.04 }
    SubShader
    {
        Tags { "Queue"="Transparent-120" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Offset -1, -1
        Stencil { Ref 1 Comp NotEqual Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _LuzSombra;
            float _FuerzaSombra, _SueloY;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float alfa : TEXCOORD0; };
            v2f vert (appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                float4 w = mul(unity_ObjectToWorld, v.vertex);
                float3 L = normalize(_LuzSombra.xyz);
                L.y = max(L.y, 0.28);                     // sol bajo: sombra larga pero no infinita
                float alto = max(w.y - _SueloY, 0.0);
                w.xz -= L.xz / L.y * alto;
                w.y = _SueloY;
                o.pos = mul(UNITY_MATRIX_VP, float4(w.xyz, 1.0));
                o.alfa = _FuerzaSombra * saturate(1.0 - alto / 60.0);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(0.02, 0.03, 0.06, i.alfa); }
            ENDCG
        }
    }
}
