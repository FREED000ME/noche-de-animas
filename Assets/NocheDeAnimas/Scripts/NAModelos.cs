// Noche de Ánimas — modelos de Meshy en tiempo de juego.
// Al compilar, NARegistro (editor) guarda en Resources/NAModelos.asset el prefab de cada carpeta de
// Assets/Forja3D/Modelos. Aquí se instancian ajustados al tamaño que pide cada pieza del juego.
// Si un modelo falta, cada quien usa su versión hecha con piezas simples (el juego nunca se rompe).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NocheDeAnimas
{
    public class NAModelos : ScriptableObject
    {
        [Serializable] public class Entrada { public string nombre; public GameObject prefab; }
        public List<Entrada> modelos = new List<Entrada>();
        // Materiales alternos (p. ej. huacales con otra fruta), generados al compilar
        [Serializable] public class Variante { public string nombre; public Material material; }
        public List<Variante> variantes = new List<Variante>();
        static Dictionary<string, Material> tablaVariantes;

        static Dictionary<string, GameObject> tabla;

        static Dictionary<string, GameObject> Tabla
        {
            get
            {
                if (tabla != null) return tabla;
                tabla = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
                var r = Resources.Load<NAModelos>("NAModelos");
                if (r) foreach (var e in r.modelos) if (e != null && e.prefab && !string.IsNullOrEmpty(e.nombre)) tabla[e.nombre] = e.prefab;
                return tabla;
            }
        }

        public static Material Variacion(string nombre)
        {
            if (tablaVariantes == null)
            {
                tablaVariantes = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
                var r = Resources.Load<NAModelos>("NAModelos");
                if (r) foreach (var v in r.variantes) if (v != null && v.material) tablaVariantes[v.nombre] = v.material;
            }
            return tablaVariantes.TryGetValue(nombre ?? "", out var m) ? m : null;
        }

        // Cambia el material de todas las piezas del modelo
        public static void Pintar(GameObject g, Material m)
        {
            if (!g || !m) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        public static bool Hay(string nombre) => !string.IsNullOrEmpty(nombre) && Tabla.ContainsKey(nombre);

        // El prefab se instancia DENTRO de un contenedor y conserva su propia rotación y escala de importación
        // (los FBX de Meshy traen la raíz girada -90° en X y a escala 100: sin ella quedan acostados).
        // Todo lo demás (escala, giro, posición) se le aplica al contenedor.
        static GameObject Crudo(string nombre, Transform padre)
        {
            if (!Hay(nombre)) return null;
            var caja = new GameObject("Modelo_" + nombre);
            caja.transform.SetParent(padre, false);
            var g = Instantiate(Tabla[nombre], caja.transform, false);
            // Las colisiones las pone cada pieza del juego (cápsulas, cajas, obstáculos del NavMesh)
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = false;
            }
            return caja;
        }

        // Límites del modelo en el espacio local del padre
        public static Bounds Limites(GameObject g, Transform padre)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            bool hay = false; var b = new Bounds();
            foreach (var r in rs)
            {
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = new Vector3((i & 1) == 0 ? wb.min.x : wb.max.x, (i & 2) == 0 ? wb.min.y : wb.max.y, (i & 4) == 0 ? wb.min.z : wb.max.z);
                    var l = padre ? padre.InverseTransformPoint(p) : p;
                    if (!hay) { b = new Bounds(l, Vector3.zero); hay = true; } else b.Encapsulate(l);
                }
            }
            return b;
        }

        // De pie, con los pies en y=0 y centrado: mide 'alto' metros (sin pasarse de 'maxAncho' si se da)
        public static GameObject Instanciar(string nombre, Transform padre, float alto, float maxAncho = 0f)
        {
            var g = Crudo(nombre, padre);
            if (!g) return null;
            var b = Limites(g, padre);
            float s = alto / Mathf.Max(0.01f, b.size.y);
            if (maxAncho > 0f) s = Mathf.Min(s, maxAncho / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)));
            g.transform.localScale = Vector3.one * s;
            b = Limites(g, padre);
            g.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return g;
        }

        // Cabe en una huella de 'ancho' x 'fondo' (el lado largo del modelo va a lo ancho) y mide como mucho 'alto'
        public static GameObject Huella(string nombre, Transform padre, float ancho, float fondo, float alto)
        {
            var g = Crudo(nombre, padre);
            if (!g) return null;
            var b = Limites(g, padre);
            if ((b.size.z > b.size.x) != (fondo > ancho)) { g.transform.localRotation = Quaternion.Euler(0, 90, 0); b = Limites(g, padre); }
            float s = Mathf.Min(ancho / Mathf.Max(0.01f, b.size.x), fondo / Mathf.Max(0.01f, b.size.z), alto / Mathf.Max(0.01f, b.size.y));
            g.transform.localScale = Vector3.one * s;
            b = Limites(g, padre);
            g.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return g;
        }

        // Llena exactamente una caja (puertas, contraventanas): el lado más delgado del modelo queda en Z
        public static GameObject Encajar(string nombre, Transform padre, Vector3 centro, Vector3 tam)
        {
            if (!Hay(nombre)) return null;
            // Un soporte sin girar recibe la escala no uniforme; el modelo gira dentro de él
            var soporte = new GameObject(nombre + "_caja").transform;
            soporte.SetParent(padre, false);
            var g = Crudo(nombre, soporte);
            if (!g) { Destroy(soporte.gameObject); return null; }
            var b = Limites(g, soporte);
            if (b.size.x < b.size.z) { g.transform.localRotation = Quaternion.Euler(0, 90, 0); b = Limites(g, soporte); }
            g.transform.localPosition -= b.center;
            soporte.localScale = new Vector3(tam.x / Mathf.Max(0.01f, b.size.x), tam.y / Mathf.Max(0.01f, b.size.y), tam.z / Mathf.Max(0.01f, b.size.z));
            soporte.localPosition = centro;
            return soporte.gameObject;
        }

        // Armas en primera persona: el lado largo apunta a +Z local y mide 'largo'; la culata queda en z≈0
        public static GameObject Arma(string nombre, Transform padre, float largo)
        {
            var g = Crudo(nombre, padre);
            if (!g) return null;
            var b = Limites(g, padre);
            // Eje más largo → Z
            if (b.size.x >= b.size.z && b.size.x >= b.size.y) g.transform.localRotation = Quaternion.Euler(0, -90, 0);
            else if (b.size.y > b.size.z && b.size.y > b.size.x) g.transform.localRotation = Quaternion.Euler(90, 0, 0);
            b = Limites(g, padre);
            float s = largo / Mathf.Max(0.01f, b.size.z);
            g.transform.localScale = Vector3.one * s;
            b = Limites(g, padre);
            g.transform.localPosition += new Vector3(-b.center.x, -b.center.y, -b.min.z - largo * 0.1f);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }
}
