// Pedal Express — cielo procedural:
//  · día: degradado de Rayleigh, sol con halo de Mie, nubes en capas que toman el color del sol
//  · amanecer / atardecer: banda naranja-rosa-violeta en el horizonte, nubes encendidas por debajo
//  · noche: estrellas en dos capas con titileo, Vía Láctea con polvo oscuro, nebulosas de colores,
//    un cometa con cola de iones y de polvo, y estrellas fugaces cada pocos segundos
// Globales que pone Tiempo.cs: _CieloCenit, _CieloHorizonte, _DirSol (xyz), _Noche. Clima.cs pone _Nubosidad.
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _CieloCenit, _CieloHorizonte, _DirSol;
            float _Noche, _Nubosidad, _GiroCielo;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }

            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float ruido(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * ruido(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return v;
            }
            float2 hash2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }

            // estrellas en una rejilla de celdas sobre la esfera, una por celda como máximo
            float Estrellas(float3 d, float escala, float umbral)
            {
                float3 q = d * escala;
                float3 c = floor(q);
                float h = hash(c);
                if (h < umbral) return 0.0;
                float3 centro = c + 0.5 + (float3(hash(c + 3.1), hash(c + 7.7), hash(c + 1.3)) - 0.5) * 0.6;
                float dist = length(q - centro);
                float brillo = (h - umbral) / (1.0 - umbral);
                float titileo = 0.65 + 0.35 * sin(_Time.y * (1.5 + h * 6.0) + h * 60.0);
                return smoothstep(0.32, 0.0, dist) * (0.4 + brillo * 1.6) * titileo;
            }

            // estrella fugaz: cada 'periodo' segundos una nueva, en dirección al azar sobre el horizonte
            float3 Fugaz(float3 d, float semilla, float periodo)
            {
                float t = _Time.y / periodo + semilla;
                float n = floor(t), f = frac(t);
                if (f > 0.12) return 0;
                float2 r = hash2(float2(n, semilla * 13.0));
                float az = r.x * 6.2832, al = 0.35 + r.y * 0.5;
                float3 a = normalize(float3(cos(az) * cos(al), sin(al), sin(az) * cos(al)));
                float3 lado = normalize(cross(a, float3(0, 1, 0)));
                float3 b = normalize(a - lado * 0.35 - float3(0, 0.18, 0));
                float p = f / 0.12;
                float3 cabeza = normalize(lerp(a, b, p));
                float3 cola = normalize(lerp(a, b, max(0, p - 0.35)));
                // distancia del punto al segmento cola-cabeza (aprox. en el espacio de direcciones)
                float3 ab = cabeza - cola;
                float h = saturate(dot(d - cola, ab) / max(dot(ab, ab), 1e-5));
                float dist = length(d - cola - ab * h);
                float linea = smoothstep(0.0025, 0.0, dist) * h * h;
                float fundido = sin(p * 3.14159);
                return float3(0.9, 0.95, 1.0) * linea * fundido * 2.5;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 s = normalize(_DirSol.xyz);
                float alturaSol = s.y;
                float cosS = dot(d, s);
                float sd = saturate(cosS);

                // ---- degradado base (Rayleigh aproximado) ----
                float altura = saturate(d.y);
                float3 c = lerp(_CieloHorizonte.rgb, _CieloCenit.rgb, pow(altura, 0.45));

                // ---- amanecer / atardecer: sol cerca del horizonte ----
                float ocaso = saturate(1.0 - abs(alturaSol) * 4.0) * (1.0 - _Noche * 0.6);
                float haciaSol = pow(saturate(dot(normalize(float3(d.x, 0, d.z)), normalize(float3(s.x, 0, s.z) + 1e-4)) * 0.5 + 0.5), 2.0);
                float banda = exp(-max(d.y, 0.0) * 7.0);
                float3 naranja = float3(1.0, 0.42, 0.12), rosa = float3(0.95, 0.35, 0.55), violeta = float3(0.38, 0.22, 0.55);
                float3 ocasoCol = lerp(violeta, lerp(rosa, naranja, haciaSol), saturate(banda * 1.4));
                c = lerp(c, ocasoCol, ocaso * banda * (0.45 + 0.55 * haciaSol));
                // cinturón de Venus (rosa) del lado contrario al sol
                c += float3(0.35, 0.18, 0.3) * ocaso * (1.0 - haciaSol) * exp(-abs(d.y - 0.12) * 18.0) * 0.6;

                // ---- sol y halo de Mie ----
                float dia = 1.0 - _Noche;
                float3 colSol = lerp(float3(1.0, 0.95, 0.85), float3(1.0, 0.55, 0.2), ocaso);
                c += colSol * (smoothstep(0.9993, 0.9997, cosS) * 8.0 + pow(sd, 60.0) * 0.8 + pow(sd, 6.0) * 0.25 * (0.5 + ocaso)) * dia;

                // ---- noche: Vía Láctea, nebulosas, estrellas, cometa, fugaces ----
                float noche = _Noche * saturate(d.y * 6.0 + 0.1);
                if (noche > 0.001)
                {
                    // la bóveda gira con la hora del juego (las estrellas salen y se ponen)
                    float sg = sin(_GiroCielo), cg = cos(_GiroCielo);
                    float3 dg = float3(d.x * cg - d.z * sg, d.y, d.x * sg + d.z * cg);
                    // plano galáctico inclinado
                    float3 polo = normalize(float3(0.35, 0.55, 0.76));
                    float lat = dot(dg, polo);
                    float bandaGal = exp(-lat * lat * 28.0);
                    float3 p = dg * 3.0;
                    float nubeGal = fbm(p * 2.2);
                    float polvo = smoothstep(0.45, 0.75, fbm(p * 4.5 + 5.0));
                    float3 gal = lerp(float3(0.35, 0.33, 0.45), float3(0.9, 0.78, 0.65), nubeGal) * bandaGal * (0.35 + nubeGal * 0.9);
                    gal *= 1.0 - polvo * 0.75 * bandaGal;
                    // nebulosas: dos manchas de color sobre la banda
                    float neb1 = smoothstep(0.42, 0.85, fbm(p * 1.6 + 20.0)) * exp(-pow(dot(dg, normalize(float3(0.6, 0.45, -0.66))) - 1.0, 2.0) * 9.0);
                    float neb2 = smoothstep(0.4, 0.85, fbm(p * 1.9 + 40.0)) * exp(-pow(dot(dg, normalize(float3(-0.7, 0.5, 0.5))) - 1.0, 2.0) * 7.0);
                    float3 nebulosas = float3(0.85, 0.2, 0.55) * neb1 * 0.9 + float3(0.15, 0.65, 0.85) * neb2 * 0.8 + float3(0.5, 0.25, 0.9) * neb1 * neb2;
                    float3 cn = gal * 0.55 + nebulosas * 0.55;
                    // estrellas: muchas tenues y pocas brillantes, más densas en la banda
                    float e = Estrellas(dg, 260.0, 0.94 - bandaGal * 0.05) * 0.7 + Estrellas(dg, 90.0, 0.985) * 1.4;
                    float temp = hash(floor(dg * 90.0));
                    float3 colE = lerp(float3(0.7, 0.8, 1.0), float3(1.0, 0.85, 0.65), temp);
                    cn += colE * e;
                    // cometa: cabeza brillante y dos colas que apuntan lejos del sol
                    float3 cabeza = normalize(float3(-0.55, 0.42, 0.72));
                    float3 colaDir = normalize(cabeza - s * 0.0 + float3(0.35, 0.28, -0.1));
                    float dc = length(dg - cabeza);
                    cn += float3(0.85, 0.95, 1.0) * smoothstep(0.012, 0.0, dc) * 3.0;
                    float3 rel = dg - cabeza;
                    float largo = dot(rel, colaDir);
                    float anchoIon = length(rel - colaDir * largo);
                    float colaIon = smoothstep(0.012 + largo * 0.04, 0.0, anchoIon) * smoothstep(0.0, 0.02, largo) * exp(-largo * 4.5);
                    float3 colaDir2 = normalize(colaDir + float3(0.0, -0.15, 0.08));
                    float largo2 = dot(rel, colaDir2);
                    float anchoPolvo = length(rel - colaDir2 * largo2);
                    float colaPolvo = smoothstep(0.03 + largo2 * 0.12, 0.0, anchoPolvo) * smoothstep(0.0, 0.02, largo2) * exp(-largo2 * 3.0);
                    cn += float3(0.45, 0.7, 1.0) * colaIon * 1.3 + float3(1.0, 0.92, 0.75) * colaPolvo * 0.5;
                    // estrellas fugaces
                    cn += Fugaz(d, 0.0, 7.0) + Fugaz(d, 0.37, 11.0) + Fugaz(d, 0.71, 17.0);
                    // luna
                    float md = saturate(dot(d, -s));
                    float luna = smoothstep(0.99955, 0.9997, md);
                    float crater = fbm(d * 400.0);
                    cn += float3(0.92, 0.93, 0.98) * luna * (0.75 + crater * 0.35) * 1.6 + float3(0.4, 0.45, 0.6) * pow(md, 200.0) * 0.4;
                    c += cn * noche * (1.0 - _Nubosidad * 0.85);
                }

                // ---- nubes: capa proyectada sobre un plano alto, iluminadas por el sol ----
                if (d.y > 0.0)
                {
                    float2 uv = d.xz / (d.y + 0.12) * 0.9;
                    float3 q = float3(uv * 1.3 + _Time.y * 0.004, _Time.y * 0.002);
                    float n = fbm(q);
                    float cobertura = lerp(0.55, 0.28, _Nubosidad);
                    float nube = smoothstep(cobertura, cobertura + 0.28, n) * saturate(d.y * 5.0);
                    float denso = smoothstep(cobertura + 0.1, cobertura + 0.45, n);
                    float3 luzNube = lerp(float3(1.0, 1.0, 1.0), float3(1.0, 0.5, 0.3), ocaso) * dia;
                    float3 bordeSol = colSol * pow(sd, 4.0) * (1.0 - denso) * 1.6 * dia;
                    float3 baseNube = lerp(luzNube * 0.95, lerp(float3(0.45, 0.48, 0.55), float3(0.55, 0.28, 0.35), ocaso) * (0.4 + dia * 0.6), denso * 0.7);
                    baseNube += bordeSol;
                    baseNube = lerp(baseNube, float3(0.05, 0.06, 0.09), _Noche * 0.92);
                    baseNube = lerp(baseNube, float3(0.42, 0.44, 0.48) * (1.0 - _Noche * 0.85), _Nubosidad * 0.6);
                    c = lerp(c, baseNube, nube * (0.85 + _Nubosidad * 0.15));
                }

                // ---- suelo lejano bajo el horizonte ----
                c = lerp(c, _CieloHorizonte.rgb * 0.45, smoothstep(0.0, -0.25, d.y));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
