using System.IO;
using System.Linq;
using Chatarra;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Gancho de Forja3D: deja el proyecto listo y vuela una misión de prueba antes de compilar.</summary>
public static class Forja3DPreparar
{
    const string Escena = "Assets/Scenes/Valle.unity", Mat = "Assets/Materiales";

    [MenuItem("Chatarra Celeste/Preparar todo")]
    public static void Preparar()
    {
        Debug.Log("[Forja3D] Chatarra Celeste: preparando…");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(o => o is PlayerSettings);
        if (ps != null) { var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler"); if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); } }
        PlayerSettings.companyName = "Forja3D"; PlayerSettings.productName = "Chatarra Celeste"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.SplashScreen.backgroundColor = new Color(.20f, .12f, .08f); PlayerSettings.Android.optimizedFramePacing = true;
        QualitySettings.antiAliasing = 0; QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.vSyncCount = 0;
        Icono(); CrearEscena(); AssetDatabase.SaveAssets();
        Prueba.Volar();
        EditorSceneManager.OpenScene(Escena, OpenSceneMode.Single);
        Debug.Log("[Forja3D] Chatarra Celeste: lista.");
    }
    static void Icono()
    {
        var imp = AssetImporter.GetAtPath("Assets/Arte/icono.png") as TextureImporter; if (imp == null) return;
        imp.npotScale = TextureImporterNPOTScale.None; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Arte/icono.png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { t }, IconKind.Any);
        try
        {
            foreach (var k in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var ic = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, k); if (ic == null) continue;
                foreach (var i in ic) { if (i.maxLayerCount >= 2) i.SetTextures(t, t); else i.SetTextures(t); } PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, k, ic);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[Forja3D] Ícono: " + e.Message); }
    }
    static Material M(string n)
    {
        var sh = Shader.Find("Chatarra/" + n); if (sh == null) throw new System.Exception("[Forja3D] ERROR: falta el shader " + n);
        if (ShaderUtil.ShaderHasError(sh)) foreach (var m in ShaderUtil.GetShaderMessages(sh)) Debug.LogError("[Forja3D] ERROR shader " + n + ": " + m.message + " línea " + m.line);
        string r = Mat + "/" + n + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(r); if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, r); } else mat.shader = sh; EditorUtility.SetDirty(mat); return mat;
    }
    static void CrearEscena()
    {
        foreach (var c in new[] { "Materiales", "Scenes" }) if (!AssetDatabase.IsValidFolder("Assets/" + c)) AssetDatabase.CreateFolder("Assets", c);
        Material mundo = M("Mundo"), brillo = M("Brillo"), humo = M("Humo"), cielo = M("Cielo"), mar = M("Mar"), horno = M("CieloHorno"), estrellas = M("Estrellas"), copia = M("Copia"); AssetDatabase.SaveAssets();
        var e = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cg = new GameObject("Camara") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cg.AddComponent<AudioListener>();
        var g = new GameObject("Juego"); var r = g.AddComponent<Recursos>(); r.mundo = mundo; r.brillo = brillo; r.humo = humo; r.cielo = cielo; r.mar = mar; r.horno = horno; r.estrellas = estrellas; r.copia = copia; g.AddComponent<Juego>().cam = cam; RenderSettings.skybox = null; RenderSettings.fog = false;
        EditorSceneManager.SaveScene(e, Escena); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
    }
}

/// <summary>Vuela la misión con un piloto automático, guarda fotos en capturas/ y anota el equilibrio en capturas/prueba.txt.</summary>
public static class Prueba
{
    const int W = 1600, H = 720; static StreamWriter log; static RenderTexture rt; static Juego j; static int foto;
    static void Di(string s) { log.WriteLine(s); log.Flush(); Debug.Log("[Forja3D] Prueba: " + s); }

    public static void Volar()
    {
        Directory.CreateDirectory("capturas"); log = new StreamWriter("capturas/prueba.txt"); foto = 0; Application.LogCallback oye = (m, s, t) => { if (t == LogType.Exception || (t == LogType.Error && !m.Contains("Prueba"))) { log.WriteLine(t + ": " + m + "\n" + s); log.Flush(); } };
        Application.logMessageReceived += oye;
        try
        {
            Pantalla.fijoW = W; Pantalla.fijoH = H; Pantalla.fijoU = 2; rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            j = Object.FindFirstObjectByType<Juego>(); j.cam.targetTexture = rt; j.cam.aspect = W / (float)H; Random.InitState(7);
            var ca = System.Diagnostics.Stopwatch.StartNew(); j.Arrancar(); Di("COSTO arranque: " + ca.ElapsedMilliseconds + " ms"); j.ui.canvas.renderMode = RenderMode.ScreenSpaceCamera; j.ui.canvas.worldCamera = j.cam; j.ui.canvas.planeDistance = .1f;
            for (int i = 0; i < 90; i++) j.Tick(1 / 60f); Foto("portada"); j.Ir(Estado.Listo); j.Tick(1 / 60f); Foto("listo"); j.Ir(Estado.Portada); j.Ir(Estado.Ajustes); j.Tick(.02f); Foto("ajustes"); j.Ir(Estado.Portada); Taller();
            
            Galas(); j.Ir(Estado.Portada); j.Despegar(); j.entrada.piloto = (e, dt) => { e.eje = new Vector2(Mathf.Sin(j.tiempo * .5f) * .4f, 0); e.gas = .6f; };
            for (int a = 0; a < Armas.D.Length; a++) { for (int i = 0; i < 60 * 5; i++) j.Tick(1 / 60f); j.nave.casco = 100; if (a < 2) { if (a == 1) j.armas.Cambiar(); } else j.armas.Recoger(a); for (int i = 0; i < 34; i++) j.Tick(1 / 60f); Foto("mira_" + (a + 1)); }
            // el mismo camino que usa el teléfono: mundo a resolución reducida → cámara final → pantalla
            Pantalla.fijoU = 2; var cal = new Calidad(j.transform, j.cam); cal.Aplicar(); var chica = j.cam.targetTexture; Di("calidad: " + chica.width + "x" + chica.height); j.ui.canvas.enabled = false; cal.Final.targetTexture = rt; cal.Final.aspect = W / (float)H; cal.Tick(.016f, false); cal.Final.Render(); Guardar("resolucion_telefono"); cal.Final.targetTexture = null;
        }
        catch (System.Exception e) { Di("FALLO " + e); }
        finally { Application.logMessageReceived -= oye; log.Close(); Pantalla.fijoW = Pantalla.fijoH = 0; Pantalla.fijoU = 0; if (j != null) j.cam.targetTexture = null; }
    }
    /// <summary>Costo de dibujar la escena actual en el servidor (sin GPU): sirve para comparar versiones, no para predecir FPS.</summary>
    static void Medir(string n)
    {
        long tri = 0; int dib = 0; var pl = GeometryUtility.CalculateFrustumPlanes(j.cam); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue; var m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null) continue; dib++; tri += m.GetIndexCount(0) / 3; }
        var t = new Texture2D(1, 1, TextureFormat.RGB24, false); System.Action pinta = () => { j.cam.Render(); RenderTexture.active = j.cam.targetTexture; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }; pinta();
        var c = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 6; i++) pinta(); Di("COSTO " + n + ": " + (c.Elapsed.TotalMilliseconds / 6).ToString("0") + " ms · " + dib + " objetos · " + tri / 1000 + " mil triángulos"); Object.DestroyImmediate(t);
    }
    static void Foto(string n)
    {
        var cr = System.Diagnostics.Stopwatch.StartNew(); Canvas.ForceUpdateCanvases(); j.cam.Render(); Guardar(n); if (cr.ElapsedMilliseconds > 3000) { Di("foto lenta " + n + ": " + cr.ElapsedMilliseconds + " ms · horneados " + Boveda.Horneados); Experimento(); }
    }
    static float Una() { var c = System.Diagnostics.Stopwatch.StartNew(); j.cam.Render(); var t = new Texture2D(1, 1); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; Object.DestroyImmediate(t); return c.ElapsedMilliseconds; }
    static int exp;
    static void Experimento()
    {
        if (exp++ > 1) return;
        var g = Shader.GetGlobalTexture("_Grano") as Texture2D; var sin = new Texture2D(g.width, g.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat }; sin.SetPixels32(g.GetPixels32(0)); sin.Apply(false);
        var b1 = new Texture2D(1, 1, TextureFormat.RGBA32, false); b1.SetPixel(0, 0, new Color(.5f, .5f, .5f)); b1.Apply();
        string q = "  textura con mips " + Una(); Shader.SetGlobalTexture("_Grano", sin); q += " · sin mips " + Una(); Shader.SetGlobalTexture("_Grano", b1); q += " · de 1 píxel " + Una(); Shader.SetGlobalTexture("_Grano", g); Di(q);
        var mm = Object.FindFirstObjectByType<Recursos>().mundo; var sh = mm.shader; mm.shader = Shader.Find("Unlit/Color"); Di("  mundo con un shader mínimo " + Una()); mm.shader = sh; var est = Boveda.Estrellas_; var domo = Boveda.Domo_; var agua = j.mapa.go.transform.Find("agua"); string r = "  otra vez " + Una();
        System.Action<string, GameObject> prueba = (n, g) => { if (g == null) return; bool a = g.activeSelf; g.SetActive(false); r += " · sin " + n + " " + Una(); g.SetActive(a); };
        prueba("estrellas", est); prueba("cielo", domo); prueba("agua", agua != null ? agua.gameObject : null); prueba("interfaz", j.ui.canvas.gameObject); prueba("cabina", j.transform.Find("Cabina").gameObject); prueba("mapa", j.mapa.go);
        foreach (var e in j.enemigos.todos) if (e.vivo && e.tipo == Tipo.Manta) { prueba("mantas", e.m.go); break; }
        Di(r);
    }
    static void Guardar(string n)
    {
        RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = null;
        File.WriteAllBytes("capturas/" + (foto++).ToString("00") + "_" + n + ".jpg", t.EncodeToJPG(82)); Object.DestroyImmediate(t);
    }
    /// <summary>v = 0 piloto hábil, 1 normal, 2 torpe (no esquiva).</summary>
    static void Esperar(float s) { for (int i = 0; i < s * 60; i++) j.Tick(1 / 60f); }
    static void Nada() { for (int i = 0; i < Garaje.MEJORAS; i++) Garaje.mejora[i] = 0; Garaje.traje = Garaje.tema = 0; Garaje.tengoTraje = Garaje.tengoTema = 1; Garaje.xp = 0; j.banco = 0; }
    static void Galas() { for (int i = 0; i < Garaje.MEJORAS; i++) Garaje.mejora[i] = 3; Garaje.traje = 3; Garaje.tema = 3; }
    static void Taller()
    {
        j.entrada.piloto = (e, dt) => { }; j.Ir(Estado.Mapa); Esperar(.3f); Foto("mundos"); Nada(); Garaje.xp = 260; j.banco = 620; j.ui.AbrirTaller(Estado.Portada); Esperar(1); Foto("taller_0");
        for (int n = 1; n <= 3; n++) { Garaje.xp = 9999; for (int i = 0; i < Garaje.MEJORAS; i++) if (!Garaje.Mejorar(i)) Di("no mejoró " + i); j.Mejorado(0); j.ui.Pintar2(); Esperar(2.5f); Foto("taller_" + n); }
        for (int k = 1; k < 4; k++) { j.banco = 2000; Garaje.Comprar(false, k); j.ui.verTema = k; j.Estreno(); j.ui.Pintar2(); Esperar(2); Foto("tema_" + k); }
        for (int k = 0; k < 4; k++) { j.ui.verTraje = k; j.ui.mirarPiloto = 9; j.Vestir(0, k); j.ui.Pintar2(); Esperar(1.6f); Foto("traje_" + k); } j.ui.mirarPiloto = 0;
        j.Ir(Estado.Portada); Nada();
    }
    static readonly float[][] Cuando = { new float[] { 4, 17, 38.5f, 64, 88, 112, 150, 158, 186, 198 }, new float[] { 5, 17, 31, 37, 52, 66, 80, 84, 98, 108, 118, 131, 142, 150, 163, 176, 187, 194, 202, 212, 222, 232, 242, 252, 262 } };
    static void Mision(int v, int mundo)
    {
        Galas(); Nada(); j.Ir(Estado.Portada); j.mision = mundo; j.Despegar(); j.entrada.piloto = (e, dt) => Piloto(e, v); float[] t = Cuando[mundo]; if (v == 0) Di("=== mundo " + (mundo + 1)); int k = 0; int balas = 0; float tj = 0; var reloj = System.Diagnostics.Stopwatch.StartNew(); float tProximo = 30;
        while (j.estado == Estado.Volando && j.tiempo < 420)
        {
            j.Tick(1 / 60f); balas = Mathf.Max(balas, j.enemigos.balasVivas); if (j.jefe.activo) tj += 1 / 60f;
            if (v == 0 && k < t.Length && j.tiempo >= t[k]) { Foto((mundo == 0 ? "valle_" : "mar_") + Mathf.RoundToInt(t[k])); k++; } if (j.tiempo > tProximo) { tProximo += 10; Di("  t=" + (int)j.tiempo + " real " + reloj.ElapsedMilliseconds / 1000 + " s" + " casco " + (int)j.nave.casco + " golpes " + j.nave.golpes + " derribados " + j.enemigos.derribados + " jefe " + j.jefe.Vida.ToString("0.00") + " vel " + (int)j.nave.velocidad); }
            if (v == 0 && j.jefe.Muriendo && k < 100) { k = 100; for (int i = 0; i < 205; i++) j.Tick(1 / 60f); Foto("remate_" + mundo); }
        }
        Di("mundo " + (mundo + 1) + " piloto " + v + (j.gano ? " GANA" : " pierde") + " en " + (int)j.tiempo + " s · casco " + (int)j.nave.casco + " · golpes " + j.nave.golpes + " · derribados " + j.enemigos.derribados + " · formaciones " + j.formaciones + " · respetadas " + j.respetadas + " · tuercas " + j.tuercas + " · xp " + j.xpVuelo + " · balas máx " + balas + " · jefe " + (int)tj + " s · simulado en " + reloj.ElapsedMilliseconds / 1000 + " s reales");
        if (v == 0) Foto("fin_" + mundo);
    }
    static void Piloto(Entrada e, int v)
    {
        var n = j.nave; e.turbo = e.pulso = e.cambiarArma = false; e.maniobra = Maniobra.Ninguna; e.escudo = false; e.gas = .62f; e.especial = false; Vector2 meta = new Vector2(0, 18); float mejor = 999; e.fuego = j.armas.calor < .8f;
        Blanco b = null; foreach (var x in j.Blancos()) if (x.Vivo && x.Pos.z > 15 && x.Pos.z < mejor && !(x is Enemigo g && g.Criatura)) { mejor = x.Pos.z; b = x; }
        if (b != null) meta = new Vector2(b.Pos.x * .75f, Mathf.Max(6, b.Pos.y - 2)); else e.fuego = false;
        var c = j.capsulas.Cercana; if (c.HasValue && c.Value.z < 90) meta = c.Value;
        var es = j.mapa.Estorbo(n); if (es.HasValue && v < 2) meta.x = n.pos.x + (n.pos.x > es.Value.x ? 14 : -14);
        e.eje = Vector2.ClampMagnitude((meta - (Vector2)n.pos) * (v == 0 ? .16f : .10f), 1);
        if (v < 2 && Random.value < (v == 0 ? .05f : .012f)) { if (j.enemigos.HayDetras) e.maniobra = Maniobra.Rizo; else foreach (var x in j.enemigos.todos) if (x.vivo && x.p.z > 0 && x.p.z < 30 && ((Vector2)(x.p - n.pos)).magnitude < 5 && x.tipo != Tipo.Torreta) e.maniobra = x.p.x > n.pos.x ? Maniobra.TonelI : Maniobra.TonelD; }
        if (v == 0 && j.enemigos.balasVivas > 2) e.escudo = Mathf.Repeat(j.tiempo, 2.4f) < .7f; if (j.armas.focos >= 1 && b != null && mejor < 120) e.especial = Mathf.Repeat(j.tiempo, 9) < 1.4f;
    }
}
