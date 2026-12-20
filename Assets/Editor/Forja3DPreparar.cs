using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using PedalExpress;

/// <summary>
/// Gancho de Forja3D: Forja3DBuild (plantilla "basica") llama a Preparar() antes de compilar.
/// Deja todo listo sin tocar nada a mano: Player (horizontal, GLES3), ícono, materiales, mapa OSM
/// opcional y la escena. También está en el menú «Pedal Express/Preparar todo».
/// </summary>
public static class Forja3DPreparar
{
    const string Escena = "Assets/Scenes/PedalExpress.unity";
    const string CarpetaMat = "Assets/PedalExpress/Materiales";
    const string CarpetaArte = "Assets/PedalExpress/Arte";
    const string CarpetaMapa = "Assets/PedalExpress/Mapa";

    [MenuItem("Pedal Express/Preparar todo")]
    static void Menu()
    {
        Preparar();
        EditorUtility.DisplayDialog("Pedal Express", "Proyecto preparado.", "OK");
    }

    public static void Preparar()
    {
        Debug.Log("[Forja3D] Pedal Express: preparando el proyecto…");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ActivarInput();
        ConfigurarPlayer();
        ConfigurarIconos();
        CrearEscena();
        AssetDatabase.SaveAssets();
        Debug.Log("[Forja3D] Pedal Express: listo para compilar.");
    }

    static void ActivarInput()
    {
        var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(o => o is PlayerSettings);
        if (ps == null) return;
        var so = new SerializedObject(ps);
        var p = so.FindProperty("activeInputHandler");
        if (p != null && p.intValue != 2)
        {
            p.intValue = 2; // Both: el juego usa UnityEngine.Input (toques y teclado)
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Forja3D] Active Input Handling → Both.");
        }
    }

    static void ConfigurarPlayer()
    {
        PlayerSettings.companyName = "Forja3D";
        PlayerSettings.productName = "Pedal Express";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.SplashScreen.backgroundColor = new Color(.1f, .1f, .14f);
        QualitySettings.antiAliasing = 2;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.pixelLightCount = 2;
        Debug.Log("[Forja3D] Player: horizontal, GLES3, gamma.");
    }

    static Texture2D Importar(string ruta, bool alfa)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Default;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = alfa;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static void ConfigurarIconos()
    {
        var icono = Importar(CarpetaArte + "/icono.png", false);
        var fondo = Importar(CarpetaArte + "/icono_fondo.png", false);
        var frente = Importar(CarpetaArte + "/icono_frente.png", true);
        if (icono == null) { Debug.LogWarning("[Forja3D] Sin ícono: el APK usará el de Unity."); return; }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);
        try
        {
            var android = NamedBuildTarget.Android;
            foreach (var tipo in PlayerSettings.GetSupportedIconKinds(android))
            {
                var iconos = PlayerSettings.GetPlatformIcons(android, tipo);
                if (iconos == null || iconos.Length == 0) continue;
                bool adaptativo = tipo.ToString().Contains("Adaptive");
                foreach (var ic in iconos)
                {
                    if (adaptativo && ic.maxLayerCount >= 2 && fondo != null && frente != null) ic.SetTextures(fondo, frente);
                    else ic.SetTextures(icono);
                }
                PlayerSettings.SetPlatformIcons(android, tipo, iconos);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[Forja3D] Íconos de Android: " + e.Message); }
    }

    static Material Mat(string nombre, string shader)
    {
        var sh = Shader.Find(shader);
        if (sh == null) throw new System.Exception("[Forja3D] ERROR: no se encontró el shader " + shader);
        string ruta = CarpetaMat + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(sh) { name = nombre }; AssetDatabase.CreateAsset(m, ruta); }
        else m.shader = sh;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void CrearEscena()
    {
        Carpeta(CarpetaMat);
        Carpeta("Assets/Scenes");
        var ciudad = Mat("Ciudad", "PedalExpress/Ciudad");
        var brillo = Mat("Brillo", "PedalExpress/Brillo");
        var brilloNoche = Mat("BrilloNoche", "PedalExpress/Brillo");
        brilloNoche.SetFloat("_SoloNoche", 1f);
        var cielo = Mat("Cielo", "PedalExpress/Cielo");
        var matModelo = Mat("Modelo", "PedalExpress/Modelo");
        AssetDatabase.SaveAssets();

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGO = new GameObject("Camara") { tag = "MainCamera" };
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 600f;
        camGO.AddComponent<AudioListener>();

        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.shadows = LightShadows.None;
        sol.intensity = 1f;
        sol.transform.rotation = Quaternion.Euler(50, -30, 0);

        var go = new GameObject("Juego");
        var rec = go.AddComponent<Recursos>();
        rec.ciudad = ciudad; rec.brillo = brillo; rec.brilloNoche = brilloNoche; rec.cielo = cielo; rec.sol = sol; rec.modelo = matModelo;
        var matSombra = Mat("Sombra", "PedalExpress/Sombra"); matSombra.enableInstancing = true; EditorUtility.SetDirty(matSombra);
        rec.sombra = matSombra;
        RenderSettings.skybox = cielo;
        RenderSettings.fog = true; // para que la compilación conserve las variantes de niebla
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .004f;

        // Mapa de OpenStreetMap opcional: el primer .xml de Assets/PedalExpress/Mapa
        if (AssetDatabase.IsValidFolder(CarpetaMapa))
        {
            var mapa = AssetDatabase.FindAssets("t:TextAsset", new[] { CarpetaMapa })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".xml")).OrderBy(p => p).FirstOrDefault();
            if (mapa != null)
            {
                rec.mapaOSM = AssetDatabase.LoadAssetAtPath<TextAsset>(mapa);
                string nombre = Path.GetFileNameWithoutExtension(mapa).Replace(".osm", "").Replace("_", " ").Replace("-", " ");
                rec.nombreCiudad = string.IsNullOrWhiteSpace(nombre) ? "Ciudad" : System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre);
                Debug.Log("[Forja3D] Mapa OSM: " + mapa + " (" + rec.mapaOSM.text.Length / 1024 + " KB)");
            }
            else Debug.Log("[Forja3D] Sin mapa OSM: ciudad procedural.");
        }
        rec.modelos = ModelosForjaEditor.Recolectar();
        go.AddComponent<Juego>();

        EditorSceneManager.SaveScene(escena, Escena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
        Debug.Log("[Forja3D] Escena guardada: " + Escena);
    }

    static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
