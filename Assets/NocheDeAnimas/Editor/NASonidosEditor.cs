// Noche de Ánimas — los sonidos grabados (Everygen) se descargan al compilar a Resources/Sonidos,
// con la lista de Editor/sonidos.txt ("nombre url" por línea). Si una descarga falla, el juego usa
// el sintetizador de NASonido para ese efecto.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace NocheDeAnimas.EditorTools
{
    public static class NASonidosEditor
    {
        public const string Carpeta = "Assets/NocheDeAnimas/Resources/Sonidos";
        const string Lista = "Assets/NocheDeAnimas/Editor/sonidos.txt";

        [MenuItem("Forja3D/Noche de Ánimas/Descargar sonidos")]
        public static void Descargar()
        {
            if (!File.Exists(Lista)) return;
            Directory.CreateDirectory(Carpeta);
            int bajados = 0, fallos = 0;
            foreach (var linea in File.ReadAllLines(Lista))
            {
                var partes = linea.Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length < 2 || partes[0].StartsWith("#")) continue;
                string nombre = partes[0], url = partes[1];
                string ext = Path.GetExtension(new System.Uri(url).AbsolutePath);
                string destino = $"{Carpeta}/{nombre}{ext}";
                if (File.Exists(destino) && new FileInfo(destino).Length > 1000) continue;
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = 60;
                    var op = req.SendWebRequest();
                    while (!op.isDone) System.Threading.Thread.Sleep(20);
                    if (req.result == UnityWebRequest.Result.Success && req.downloadHandler.data != null && req.downloadHandler.data.Length > 1000)
                    { File.WriteAllBytes(destino, req.downloadHandler.data); bajados++; }
                    else { fallos++; Debug.LogWarning($"[NocheDeAnimas] No se pudo bajar el sonido {nombre}: {req.error}"); }
                }
            }
            AssetDatabase.Refresh();
            Debug.Log($"[NocheDeAnimas] Sonidos: {bajados} descargados, {fallos} con error");
        }
    }

    // Efectos: mono, descomprimidos al cargar (se recortan en el juego). Ambientes y música: en streaming.
    public class NASonidosImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(NASonidosEditor.Carpeta)) return;
            var ai = (AudioImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            bool largo = n.StartsWith("ambiente_") || n.StartsWith("musica_");
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = largo ? 0.45f : 0.6f;
            s.loadType = largo ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.sampleRateSetting = largo ? AudioSampleRateSetting.PreserveSampleRate : AudioSampleRateSetting.OverrideSampleRate;
            s.sampleRateOverride = 32000;
            s.preloadAudioData = !largo;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !largo;
            ai.loadInBackground = largo;
        }
    }
}
#endif
