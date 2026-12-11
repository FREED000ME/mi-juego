using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Cromacorre;

/// <summary>
/// Gancho de Forja3D: Forja3DBuild (plantilla "basica") llama a Preparar() antes de compilar.
/// Deja todo listo sin tocar nada a mano: Input System, Player Settings, ícono del APK,
/// materiales, niveles y la escena. También está en el menú «Cromacorre/Preparar todo».
/// </summary>
public static class Forja3DPreparar
{
    const string Escena = "Assets/Scenes/Cromacorre.unity";
    const string CarpetaMat = "Assets/Cromacorre/Materiales";
    const string CarpetaArte = "Assets/Cromacorre/Arte";
    const string CarpetaNiveles = "Assets/Cromacorre/Niveles";

    [MenuItem("Cromacorre/Preparar todo")]
    static void Menu()
    {
        Preparar();
        EditorUtility.DisplayDialog("Cromacorre", "Proyecto preparado: Input System, Player, ícono, materiales y escena.", "OK");
    }

    public static void Preparar()
    {
        Debug.Log("[Forja3D] Cromacorre: preparando el proyecto…");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ActivarInputSystem();
        ConfigurarPlayer();
        ConfigurarIconos();
        var materiales = CrearMateriales();
        CrearEscena(materiales);
        AssetDatabase.SaveAssets();
        Debug.Log("[Forja3D] Cromacorre: listo para compilar.");
    }

    // ------------------------------------------------------------------ Input System

    static void ActivarInputSystem()
    {
        var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(o => o is PlayerSettings);
        if (ps == null) { Debug.LogWarning("[Forja3D] No pude abrir ProjectSettings.asset para activar el Input System."); return; }
        var so = new SerializedObject(ps);
        var p = so.FindProperty("activeInputHandler");
        if (p == null) { Debug.LogWarning("[Forja3D] ProjectSettings no tiene activeInputHandler."); return; }
        if (p.intValue == 0)
        {
            p.intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Forja3D] Active Input Handling → Both (Input System activado).");
        }
    }

    // ------------------------------------------------------------------ Player

    static void ConfigurarPlayer()
    {
        PlayerSettings.companyName = "Forja3D";
        PlayerSettings.productName = "Cromacorre";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.09f, 0.11f, 0.19f);
        QualitySettings.antiAliasing = 2;
        Debug.Log("[Forja3D] Player: vertical, GLES3, gamma.");
    }

    // ------------------------------------------------------------------ Ícono del APK

    static Texture2D ImportarIcono(string ruta, bool alfa)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[Forja3D] Falta " + ruta); return null; }
        bool cambio = imp.textureType != TextureImporterType.Default || imp.npotScale != TextureImporterNPOTScale.None ||
                      imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.alphaIsTransparency != alfa;
        if (cambio)
        {
            imp.textureType = TextureImporterType.Default;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = alfa;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static void ConfigurarIconos()
    {
        var icono = ImportarIcono(CarpetaArte + "/icono.png", false);
        var fondo = ImportarIcono(CarpetaArte + "/icono_fondo.png", false);
        var frente = ImportarIcono(CarpetaArte + "/icono_frente.png", true);
        ImportarIcono(CarpetaArte + "/logo.png", true);
        if (icono == null) { Debug.LogWarning("[Forja3D] Sin ícono: el APK usará el de Unity."); return; }

        // Ícono por defecto (vale para todas las plataformas)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);

        // Íconos propios de Android: adaptativo (fondo + frente), redondo y clásico
        int puestos = 0;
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
                    if (adaptativo && ic.maxLayerCount >= 2 && fondo != null && frente != null)
                        ic.SetTextures(fondo, frente);
                    else
                        ic.SetTextures(icono);
                }
                PlayerSettings.SetPlatformIcons(android, tipo, iconos);
                puestos += iconos.Length;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Forja3D] No pude poner los íconos de Android por tipo (" + e.Message + "); queda el ícono por defecto.");
        }
        Debug.Log($"[Forja3D] Ícono del APK configurado ({puestos} tamaños de Android).");
    }

    // ------------------------------------------------------------------ Materiales

    struct Materiales { public Material solido, vidrio, brillo, cielo; }

    static Material MaterialAsset(string nombre, string shader)
    {
        var sh = Shader.Find(shader);
        if (sh == null) throw new System.Exception("[Forja3D] ERROR: no se encontró el shader " + shader + " (Assets/Shaders).");
        string ruta = CarpetaMat + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(sh) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        else m.shader = sh;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Materiales CrearMateriales()
    {
        CrearCarpeta(CarpetaMat);
        var r = new Materiales
        {
            solido = MaterialAsset("Solido", "Cromacorre/Solido"),
            vidrio = MaterialAsset("Vidrio", "Cromacorre/Vidrio"),
            brillo = MaterialAsset("Brillo", "Cromacorre/Brillo"),
            cielo = MaterialAsset("Cielo", "Cromacorre/Cielo"),
        };
        AssetDatabase.SaveAssets();
        return r;
    }

    // ------------------------------------------------------------------ Escena

    static void CrearEscena(Materiales m)
    {
        CrearCarpeta("Assets/Scenes");
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Camara") { tag = "MainCamera" };
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.09f, 0.11f, 0.19f);
        camGO.AddComponent<AudioListener>();
        camGO.transform.position = new Vector3(0, 6, -8);

        var luz = new GameObject("Sol").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.1f;
        luz.color = new Color(1f, 0.97f, 0.9f);
        luz.shadows = LightShadows.None;
        luz.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

        var juegoGO = new GameObject("Juego");
        var rec = juegoGO.AddComponent<Recursos>();
        rec.solido = m.solido;
        rec.vidrio = m.vidrio;
        rec.brillo = m.brillo;
        rec.cielo = m.cielo;
        RenderSettings.skybox = m.cielo;
        rec.logo = AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaArte + "/logo.png");
        rec.niveles = AssetDatabase.FindAssets("t:TextAsset", new[] { CarpetaNiveles })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".json"))
            .OrderBy(p => Path.GetFileName(p))
            .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
            .Where(t => t != null)
            .ToArray();
        juegoGO.AddComponent<Juego>();
        if (rec.niveles.Length == 0) throw new System.Exception("[Forja3D] ERROR: no hay niveles .json en " + CarpetaNiveles);
        Debug.Log("[Forja3D] Niveles: " + string.Join(", ", rec.niveles.Select(t => t.name)));

        EditorSceneManager.SaveScene(escena, Escena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
        Debug.Log("[Forja3D] Escena guardada: " + Escena);
    }

    static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
