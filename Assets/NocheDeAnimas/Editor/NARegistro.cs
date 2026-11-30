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
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NocheDeAnimas] {reg.modelos.Count} modelos registrados: {string.Join(", ", reg.modelos.ConvertAll(e => e.nombre))}");
        }
    }
}
#endif
