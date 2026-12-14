using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PedalExpress;

/// <summary>
/// Importa los modelos que guarda Forja3D en Assets/Forja3D/Modelos/&lt;nombre&gt;/ (FBX + forja3d.json):
/// personas con esqueleto humanoide, animales con esqueleto genérico, objetos con malla legible (para
/// combinarla y dibujarla por lotes). Extrae la textura incrustada y junta todo en una lista para Recursos.
/// </summary>
public static class ModelosForjaEditor
{
    public const string Raiz = "Assets/Forja3D/Modelos";

    [Serializable] public class Archivo { public string nombre; public string tipo; public string[] clips; }
    [Serializable] public class Manifiesto { public int forja3d; public bool personaje; public string esqueleto; public string cuerpo; public Archivo[] archivos; }

    static Manifiesto Leer(string carpeta)
    {
        var ruta = Path.Combine(carpeta, "forja3d.json");
        if (!File.Exists(ruta)) return null;
        try { return JsonUtility.FromJson<Manifiesto>(File.ReadAllText(ruta)); } catch { return null; }
    }

    public static bool EsAnimal(string carpeta, Manifiesto m)
    {
        string n = Path.GetFileName(carpeta).ToLowerInvariant();
        if (m != null && !string.IsNullOrEmpty(m.cuerpo)) return m.cuerpo != "humanoide" && m.cuerpo != "persona";
        if (m != null && !string.IsNullOrEmpty(m.esqueleto) && m.esqueleto != "meshy") return true;
        return n.Contains("perro") || n.Contains("gato") || n.Contains("paloma") || n.Contains("ave");
    }

    public static List<ModeloForja> Recolectar()
    {
        var lista = new List<ModeloForja>();
        if (!Directory.Exists(Raiz)) { Debug.Log("[Forja3D] Sin modelos de Meshy todavía (se usan los modelos por código)."); return lista; }
        foreach (var dir in Directory.GetDirectories(Raiz))
        {
            string carpeta = dir.Replace('\\', '/');
            var fbxs = Directory.GetFiles(carpeta, "*.fbx").Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList();
            if (fbxs.Count == 0) continue;
            var m = Leer(carpeta);
            string principal = fbxs.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == "personaje")
                            ?? fbxs.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == "modelo") ?? fbxs[0];
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(principal);
            if (go == null) { Debug.LogWarning("[Forja3D] No pude cargar " + principal); continue; }
            var clips = new List<AnimationClip>();
            foreach (var f in fbxs)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f))
                    if (o is AnimationClip c && !c.name.StartsWith("__preview__")) clips.Add(c);
            var mf = new ModeloForja
            {
                nombre = Path.GetFileName(carpeta),
                modelo = go,
                textura = Textura(carpeta, principal),
                clips = clips.ToArray(),
                animado = (m != null && m.personaje) || clips.Count > 0,
            };
            lista.Add(mf);
            Debug.Log($"[Forja3D] Modelo {mf.nombre}: {(mf.animado ? "animado, " + clips.Count + " clips" : "estático")}{(mf.textura ? ", con textura" : ", SIN textura")}.");
        }
        return lista;
    }

    /// <summary>Busca la textura de color: primero las de la carpeta, luego la incrustada en el FBX.</summary>
    static Texture2D Textura(string carpeta, string fbx)
    {
        foreach (var ext in new[] { "png", "jpg", "jpeg" })
        {
            var t = Directory.GetFiles(carpeta, "*." + ext, SearchOption.AllDirectories)
                .Select(f => f.Replace('\\', '/')).FirstOrDefault(f => !f.ToLowerInvariant().Contains("normal") && !f.ToLowerInvariant().Contains("metal") && !f.ToLowerInvariant().Contains("rough"));
            if (t != null) { Ajustar(t); return AssetDatabase.LoadAssetAtPath<Texture2D>(t); }
        }
        // texturas que Unity ya extrajo como sub-recursos del FBX
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is Texture2D tx) return tx;
        // imágenes incrustadas en el FBX binario
        byte[] d;
        try { d = File.ReadAllBytes(fbx); } catch { return null; }
        var imagenes = new List<(byte[] datos, string ext)>();
        void Buscar(byte[] firma, string ext)
        {
            for (int i = 5; i < d.Length - firma.Length; i++)
            {
                bool ok = true;
                for (int k = 0; k < firma.Length; k++) if (d[i + k] != firma[k]) { ok = false; break; }
                if (!ok || d[i - 5] != (byte)'R') continue;
                int n = BitConverter.ToInt32(d, i - 4);
                if (n <= 0 || i + n > d.Length) continue;
                var b = new byte[n]; Buffer.BlockCopy(d, i, b, 0, n);
                imagenes.Add((b, ext)); i += n - 1;
            }
        }
        Buscar(new byte[] { 0xFF, 0xD8, 0xFF }, "jpg");
        Buscar(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "png");
        byte[] color = null; string extC = "jpg";
        foreach (var (datos, ext) in imagenes)
        {
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(datos)) { UnityEngine.Object.DestroyImmediate(t); continue; }
            float r = 0, g = 0, bl = 0, mx = 0; int c = 0;
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    var p = t.GetPixel(x * t.width / 16, y * t.height / 16);
                    r += p.r; g += p.g; bl += p.b; c++;
                    mx = Mathf.Max(mx, Mathf.Abs(p.r - p.g) + Mathf.Abs(p.g - p.b));
                }
            r /= c; g /= c; bl /= c;
            UnityEngine.Object.DestroyImmediate(t);
            bool normal = bl > .8f && Mathf.Abs(r - .5f) < .15f && Mathf.Abs(g - .5f) < .15f;
            if (!normal && mx >= .04f) { color = datos; extC = ext; break; }
        }
        if (color == null && imagenes.Count > 0) { color = imagenes[0].datos; extC = imagenes[0].ext; }
        if (color == null) return null;
        string dirT = carpeta + "/Texturas";
        Directory.CreateDirectory(dirT);
        string ruta = $"{dirT}/color.{extC}";
        File.WriteAllBytes(ruta, color);
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
        Ajustar(ruta);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static void Ajustar(string ruta)
    {
        if (AssetImporter.GetAtPath(ruta) is TextureImporter ti && (ti.maxTextureSize != 1024 || !ti.sRGBTexture))
        {
            ti.maxTextureSize = 1024; ti.sRGBTexture = true; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
    }

    /// <summary>Configura la importación de los FBX de Forja3D.</summary>
    public class Postprocesador : AssetPostprocessor
    {
        static readonly string[] EnBucle = { "idle", "quieto", "caminar", "walk", "correr", "run", "trotar", "galopar", "volar", "planear", "cola", "olfatear", "sit_idle", "discuss", "clap" };
        public override uint GetVersion() => 3;
        bool EsNuestro => assetPath.StartsWith(Raiz) && assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        void OnPreprocessModel()
        {
            if (!EsNuestro) return;
            var mi = (ModelImporter)assetImporter;
            string carpeta = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            var m = Leer(carpeta);
            mi.isReadable = true; // se combinan en tiempo de ejecución
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false; mi.importLights = false;
            bool animado = m != null && m.personaje;
            if (!animado && !EsAnimal(carpeta, m) && Path.GetFileNameWithoutExtension(assetPath) == "modelo")
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                return;
            }
            mi.animationType = EsAnimal(carpeta, m) ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
        }

        void OnPreprocessAnimation()
        {
            if (!EsNuestro) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            for (int i = 0; i < clips.Length; i++)
            {
                var n = clips[i].name.ToLowerInvariant();
                clips[i].loopTime = EnBucle.Any(k => n.Contains(k));
                clips[i].lockRootRotation = clips[i].lockRootHeightY = clips[i].lockRootPositionXZ = true;
                clips[i].keepOriginalOrientation = clips[i].keepOriginalPositionY = clips[i].keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }
    }
}
