// Noche de Ánimas — antes de compilar guarda en Resources la lista de prefabs de Assets/Forja3D/Modelos,
// para que el juego pueda crear zombies, armas y escenario con los modelos de Meshy en tiempo de juego.
#if UNITY_EDITOR
using System.IO;
using Forja3D.EditorTools;
using UnityEditor;
using UnityEngine;

namespace NocheDeAnimas.EditorTools
{
    public static class NARegistro
    {
        const string Ruta = "Assets/NocheDeAnimas/Resources/NAModelos.asset";

        [MenuItem("Forja3D/Noche de Ánimas/Registrar modelos")]
        public static void Generar()
        {
            Directory.CreateDirectory("Assets/NocheDeAnimas/Resources");
            var reg = AssetDatabase.LoadAssetAtPath<NAModelos>(Ruta);
            if (!reg) { reg = ScriptableObject.CreateInstance<NAModelos>(); AssetDatabase.CreateAsset(reg, Ruta); }
            reg.modelos.Clear();
            if (Directory.Exists(Forja3DImporter.Raiz))
                foreach (var d in Directory.GetDirectories(Forja3DImporter.Raiz))
                {
                    string nombre = Path.GetFileName(d);
                    var pf = Forja3DImporter.RutaPrefab(nombre) ?? Forja3DImporter.PrepararCarpeta(d.Replace('\\', '/'), false);
                    if (pf) reg.modelos.Add(new NAModelos.Entrada { nombre = nombre, prefab = pf });
                    else Debug.LogWarning($"[NocheDeAnimas] Sin prefab para {nombre}");
                }
            reg.variantes.Clear();
            VariantesHuacal(reg);
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NocheDeAnimas] {reg.modelos.Count} modelos registrados: {string.Join(", ", reg.modelos.ConvertAll(e => e.nombre))}");
        }

        // El huacal de Meshy viene lleno de naranjas: se pintan las otras frutas girando el tono de los píxeles
        // naranjas de la textura (la madera y las hojas no cambian)
        static void VariantesHuacal(NAModelos reg)
        {
            var e = reg.modelos.Find(x => x.nombre == "huacal");
            if (e == null || !e.prefab) return;
            var r = e.prefab.GetComponentInChildren<Renderer>();
            var mat = r ? r.sharedMaterial : null;
            var tex = mat ? mat.mainTexture as Texture2D : null;
            string ruta = tex ? AssetDatabase.GetAssetPath(tex) : null;
            if (string.IsNullOrEmpty(ruta) || ruta.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) || !File.Exists(ruta))
            { Debug.LogWarning("[NocheDeAnimas] Huacal sin textura legible: sin variantes de fruta"); return; }
            var original = new Texture2D(2, 2);
            original.LoadImage(File.ReadAllBytes(ruta));
            const string dir = "Assets/NocheDeAnimas/Generado";
            Directory.CreateDirectory(dir);
            var px0 = original.GetPixels32();
            foreach (var fruta in NAFruta.Frutas)
            {
                if (fruta.tono < 0f) continue;
                var px = (Color32[])px0.Clone();
                for (int i = 0; i < px.Length; i++)
                {
                    Color.RGBToHSV(px[i], out float h, out float s, out float v);
                    if (h < 0.035f || h > 0.15f || s < 0.45f || v < 0.3f) continue; // solo la fruta naranja
                    var c = Color.HSVToRGB(fruta.tono, Mathf.Clamp01(s * (fruta.nombre == "mango" ? 0.95f : 1f)), Mathf.Clamp01(v * fruta.brillo));
                    px[i] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), px[i].a);
                }
                var t = new Texture2D(original.width, original.height, TextureFormat.RGB24, false);
                t.SetPixels32(px); t.Apply();
                string png = $"{dir}/huacal_{fruta.nombre}.png";
                File.WriteAllBytes(png, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(png);
                var ti = (TextureImporter)AssetImporter.GetAtPath(png);
                if (ti) { ti.maxTextureSize = 512; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
                var nueva = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
                string rutaMat = $"{dir}/huacal_{fruta.nombre}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
                if (!m) { m = new Material(mat); AssetDatabase.CreateAsset(m, rutaMat); }
                else m.CopyPropertiesFromMaterial(mat);
                m.mainTexture = nueva;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", nueva);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", nueva);
                EditorUtility.SetDirty(m);
                reg.variantes.Add(new NAModelos.Variante { nombre = "huacal_" + fruta.nombre, material = m });
            }
            Object.DestroyImmediate(original);
            Debug.Log($"[NocheDeAnimas] {reg.variantes.Count} variantes de huacal");
        }
    }
}
#endif
