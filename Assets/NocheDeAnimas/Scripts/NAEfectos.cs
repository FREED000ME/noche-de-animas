// Noche de Ánimas — salpicaduras (zombies que revientan, frutas del mercado), récord de oleadas
// y menú de pausa (continuar, reiniciar, elegir nivel, menú principal).
using System.Collections;
using System.Collections.Generic;
using Forja3D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NocheDeAnimas
{
    // ───────── Salpicaduras: trozos que saltan y una mancha en el suelo ─────────
    public static class NASplash
    {
        static int manchas;

        public static void En(Vector3 pos, Color color, int trozos, float fuerza, float tamMancha)
        {
            for (int i = 0; i < trozos; i++)
            {
                var g = new GameObject("Trozo");
                g.transform.position = pos + Random.insideUnitSphere * 0.15f;
                float t = Random.Range(0.06f, 0.16f);
                NAMat.Pieza(PrimitiveType.Cube, g.transform, Vector3.zero, Vector3.one * t, color * Random.Range(0.75f, 1.1f), new Vector3(Random.Range(0, 90f), Random.Range(0, 90f), 0));
                var tr = g.AddComponent<NATrozo>();
                var v = Random.insideUnitSphere; v.y = Mathf.Abs(v.y) + 0.6f;
                tr.vel = v.normalized * fuerza * Random.Range(0.6f, 1.2f);
            }
            if (tamMancha > 0f) Mancha(pos, color * 0.7f, tamMancha);
        }

        public static void Mancha(Vector3 pos, Color color, float tam)
        {
            if (manchas > 40) return; // tope para el móvil
            float suelo = Suelo(pos);
            var g = new GameObject("Mancha");
            g.transform.position = new Vector3(pos.x, suelo + 0.03f + Random.Range(0f, 0.01f), pos.z);
            for (int i = 0; i < 4; i++)
            {
                var off = i == 0 ? Vector3.zero : new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * tam * 0.6f;
                float s = i == 0 ? tam : tam * Random.Range(0.25f, 0.5f);
                NAMat.Pieza(PrimitiveType.Cylinder, g.transform, off, new Vector3(s, 0.005f, s * Random.Range(0.7f, 1.1f)), color);
            }
            g.AddComponent<NAMancha>();
            manchas++;
        }

        public static void Quitada() => manchas = Mathf.Max(0, manchas - 1);
        public static void Reiniciar() => manchas = 0;

        public static float Suelo(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            return t ? t.SampleHeight(p) + t.transform.position.y : 0f;
        }
    }

    public class NATrozo : MonoBehaviour
    {
        public Vector3 vel; float vida = 1.6f; bool quieto;
        void Update()
        {
            vida -= Time.deltaTime;
            if (vida <= 0f) { Destroy(gameObject); return; }
            if (vida < 0.4f) transform.localScale = Vector3.one * (vida / 0.4f);
            if (quieto) return;
            vel += Vector3.down * 14f * Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            transform.Rotate(vel * 40f * Time.deltaTime, Space.World);
            float s = NASplash.Suelo(transform.position) + 0.05f;
            if (transform.position.y < s) { transform.position = new Vector3(transform.position.x, s, transform.position.z); quieto = true; }
        }
    }

    public class NAMancha : MonoBehaviour
    {
        float nace;
        void Start() => nace = Time.time;
        void Update()
        {
            float edad = Time.time - nace;
            if (edad > 14f) transform.localScale = Vector3.one * Mathf.Clamp01(1f - (edad - 14f) / 2f);
            if (edad > 16f) Destroy(gameObject);
        }
        void OnDestroy() => NASplash.Quitada();
    }

    // ───────── Frutas del mercado: revientan de un tiro ─────────
    // Lo que revienta de un tiro (fruta) o de varios (huacales, macetas): salpica pulpa, astillas o pétalos
    public class NAFruta : MonoBehaviour
    {
        public static readonly List<NAFruta> Todas = new List<NAFruta>();

        // Frutas de los huacales: el modelo trae naranjas; las demás se pintan cambiando el tono de la fruta
        // en la textura al compilar (NARegistro). tono < 0 = la textura original.
        public struct TipoFruta { public string nombre; public float tono, brillo; public string cascara, pulpa; }
        public static readonly TipoFruta[] Frutas =
        {
            new TipoFruta { nombre = "naranja", tono = -1f, brillo = 1f, cascara = "#f77f00", pulpa = "#ffb347" },
            new TipoFruta { nombre = "manzana", tono = 0.0f, brillo = 0.85f, cascara = "#c1121f", pulpa = "#f6eac2" },
            new TipoFruta { nombre = "limon", tono = 0.27f, brillo = 0.8f, cascara = "#4f8a2b", pulpa = "#c8f07a" },
            new TipoFruta { nombre = "mango", tono = 0.14f, brillo = 1.1f, cascara = "#f9c80e", pulpa = "#ffd23f" },
            new TipoFruta { nombre = "uva", tono = 0.79f, brillo = 0.6f, cascara = "#5e2a7e", pulpa = "#a05aa0" },
            new TipoFruta { nombre = "pitaya", tono = 0.9f, brillo = 0.95f, cascara = "#d6247a", pulpa = "#fbe9f2" },
        };

        // Huacal con una fruta de la lista: sobre el mostrador o en el piso
        public static NAFruta Huacal(Transform padre, Vector3 pos, float rotY, float alto, int fruta, int vida)
        {
            var tf = Frutas[Mathf.Clamp(fruta, 0, Frutas.Length - 1)];
            var f = Rompible(padre, pos, rotY, "huacal", alto, alto * 1.45f, NAMat.Hex("#a8774a"), NAMat.Hex(tf.pulpa), vida, "madera");
            f.cascara = NAMat.Hex(tf.cascara);
            if (tf.tono >= 0f) foreach (Transform h in f.transform) if (h.name.StartsWith("Modelo_")) NAModelos.Pintar(h.gameObject, NAModelos.Variacion("huacal_" + tf.nombre));
            return f;
        }
        public Color cascara = Color.clear;
        public Color color, pulpa;
        public int vida = 1, puntos = 5;
        public string sonido = "fruta";
        public float tamSplash = 1f;
        bool rota;
        float sacudida;
        Vector3 escala0;

        public static NAFruta Crear(Transform padre, Vector3 pos, float tam, Color color, Color pulpa)
        {
            var g = new GameObject("Fruta"); g.transform.SetParent(padre, false); g.transform.localPosition = pos;
            NAMat.Pieza(PrimitiveType.Sphere, g.transform, Vector3.zero, Vector3.one * tam, color);
            var col = g.AddComponent<SphereCollider>(); col.radius = tam * 0.6f;
            var f = g.AddComponent<NAFruta>(); f.color = color; f.pulpa = pulpa;
            Todas.Add(f);
            return f;
        }

        // Rompible con el modelo de Meshy (o una caja de color si falta): se apoya en el suelo y mide 'alto'
        public static NAFruta Rompible(Transform padre, Vector3 pos, float rotY, string modelo, float alto, float ancho,
            Color astillas, Color relleno, int vida, string sonido)
        {
            var g = new GameObject("Rompible_" + modelo); g.transform.SetParent(padre, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            var m = NAModelos.Instanciar(modelo, g.transform, alto, ancho);
            Vector3 tam = new Vector3(ancho, alto, ancho);
            if (m) { var b = NAModelos.Limites(m, g.transform); tam = b.size; }
            else NAMat.Pieza(PrimitiveType.Cube, g.transform, Vector3.up * alto / 2f, tam, astillas);
            var col = g.AddComponent<BoxCollider>(); col.size = tam; col.center = Vector3.up * tam.y / 2f;
            var f = g.AddComponent<NAFruta>();
            f.color = astillas; f.pulpa = relleno; f.vida = vida; f.puntos = 10; f.sonido = sonido; f.tamSplash = 1.4f;
            Todas.Add(f);
            return f;
        }

        void Awake() => escala0 = transform.localScale;
        void OnDestroy() => Todas.Remove(this);

        void Update()
        {
            if (sacudida <= 0f) return;
            sacudida = Mathf.MoveTowards(sacudida, 0f, Time.deltaTime * 5f);
            transform.localScale = escala0 * (1f + Mathf.Sin(sacudida * 30f) * 0.06f * sacudida);
        }

        // Un tiro: resta vida; al llegar a cero revienta
        public void Reventar()
        {
            if (rota) return;
            if (--vida > 0)
            {
                sacudida = 1f;
                NASonido.Sonar("golpe", transform.position, 0.5f, Random.Range(1.2f, 1.5f));
                NASplash.En(transform.position + Vector3.up * 0.3f, color, 3, 1.5f * tamSplash, 0.4f);
                return;
            }
            Romper();
        }

        public void Romper()
        {
            if (rota) return;
            rota = true;
            var centro = transform.position + Vector3.up * 0.25f * tamSplash;
            NASonido.Sonar(sonido, centro, 0.8f, Random.Range(1.1f, 1.5f));
            NASplash.En(centro, pulpa, Mathf.RoundToInt(9 * tamSplash), 3.5f * tamSplash, 0f);
            NASplash.En(centro, color, Mathf.RoundToInt(4 * tamSplash * tamSplash), 2.5f * tamSplash, 0.55f);
            if (cascara.a > 0f) NASplash.En(centro + Vector3.up * 0.1f, cascara, Mathf.RoundToInt(7 * tamSplash), 3f * tamSplash, 0f);
            NAPuntos.Sumar(puntos);
            Destroy(gameObject);
        }

        public static void Explosion(Vector3 centro, float radio)
        {
            foreach (var f in new List<NAFruta>(Todas)) if (f && Vector3.Distance(f.transform.position, centro) <= radio) f.Romper();
        }
    }

    // ───────── Récord de oleadas por nivel ─────────
    public static class NARecord
    {
        static string Clave(string escena) => "na_record_" + (escena.Length >= 2 ? escena.Substring(0, 2) : escena);
        public static int De(string escena) => PlayerPrefs.GetInt(Clave(escena), 0);
        public static bool Registrar(string escena, int oleada)
        {
            if (oleada <= De(escena)) return false;
            PlayerPrefs.SetInt(Clave(escena), oleada); PlayerPrefs.Save();
            return true;
        }
    }

    // ───────── Pausa ─────────
    public class NAPausa : MonoBehaviour
    {
        public static bool Activa { get; private set; }
        GameObject panel, controles;
        Text textoRecord, reloj;
        RectTransform celular;
        Coroutine anim;

        void Awake() => Activa = false;
        void OnDestroy() { if (Activa) { Activa = false; Time.timeScale = 1f; AudioListener.pause = false; } }

        void Start()
        {
            if (!FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = new GameObject("Pausa", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = canvasGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 80;
            var esc = canvasGo.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            var raiz = canvasGo.transform;

            // Botón de pausa, arriba a la derecha (junto al texto de la oleada)
            var bp = Boton(raiz, "II", new Vector2(0.5f, 1f), new Vector2(430, -62), new Vector2(96, 96), Pausar);
            bp.GetComponentInChildren<Text>().fontSize = 44;

            // El menú es el celular del protagonista: lo saca del bolsillo y las opciones están en la pantalla
            panel = new GameObject("Menu", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(raiz, false);
            var r = panel.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.03f, 0.55f);

            celular = Caja(panel.transform, "Celular", new Color(0.07f, 0.07f, 0.08f), new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(600, 1060));
            celular.pivot = new Vector2(0.5f, 0f);
            var borde = celular.gameObject.AddComponent<Outline>(); borde.effectColor = new Color(0.55f, 0.55f, 0.6f); borde.effectDistance = new Vector2(5, -5);
            // Pantalla
            var pantalla = Caja(celular, "Pantalla", new Color(0.11f, 0.05f, 0.14f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(548, 990));
            // Fondo de pantalla: papel picado y cempasúchil
            string[] papel = { "#e63946", "#f4a261", "#2a9d8f", "#9b5de5", "#ffbe0b", "#ff006e" };
            for (int i = 0; i < 6; i++)
                Caja(pantalla, "Papel", NAMat.Hex(papel[i]) * new Color(1, 1, 1, 0.75f), new Vector2((i + 0.5f) / 6f, 1f), new Vector2(0, -88), new Vector2(84, 52));
            for (int i = 0; i < 5; i++)
                Caja(pantalla, "Flor", new Color(1f, 0.55f, 0f, 0.13f), new Vector2(Random.Range(0.1f, 0.9f), Random.Range(0.05f, 0.4f)), Vector2.zero, Vector2.one * Random.Range(70f, 150f)).localRotation = Quaternion.Euler(0, 0, 45);
            // Barra de estado y cámara
            Caja(celular, "Camara", Color.black, new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(120, 26));
            reloj = Forja3DGameManager.Texto(pantalla, "", 26, TextAnchor.UpperLeft);
            reloj.rectTransform.anchorMin = new Vector2(0.05f, 0.94f); reloj.rectTransform.anchorMax = new Vector2(0.95f, 0.995f);
            var titulo = Forja3DGameManager.Texto(pantalla, "PAUSA", 76, TextAnchor.MiddleCenter);
            titulo.color = new Color(1f, 0.62f, 0.2f); titulo.fontStyle = FontStyle.Bold;
            titulo.rectTransform.anchorMin = new Vector2(0, 0.74f); titulo.rectTransform.anchorMax = new Vector2(1, 0.86f);
            textoRecord = Forja3DGameManager.Texto(pantalla, "", 30, TextAnchor.MiddleCenter);
            textoRecord.supportRichText = true;
            textoRecord.rectTransform.anchorMin = new Vector2(0.04f, 0.63f); textoRecord.rectTransform.anchorMax = new Vector2(0.96f, 0.75f);

            AppBoton(pantalla, "CONTINUAR", 0.53f, Continuar);
            AppBoton(pantalla, "REINICIAR NIVEL", 0.40f, () => Cargar(SceneManager.GetActiveScene().buildIndex, false));
            AppBoton(pantalla, "ELEGIR NIVEL", 0.27f, () => Cargar(0, true));
            AppBoton(pantalla, "MENÚ PRINCIPAL", 0.14f, () => Cargar(0, false));
            Caja(pantalla, "Inicio", new Color(1, 1, 1, 0.6f), new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(170, 8));

            // La mano que lo sostiene: pulgar sobre el borde izquierdo y dedos asomando a la derecha
            var piel = NAMat.Hex("#b07a50");
            var palma = Caja(celular, "Palma", piel, new Vector2(0f, 0f), new Vector2(-30, 120), new Vector2(170, 330)); palma.localRotation = Quaternion.Euler(0, 0, -18);
            var pulgar = Caja(celular, "Pulgar", piel, new Vector2(0f, 0f), new Vector2(40, 330), new Vector2(70, 210)); pulgar.localRotation = Quaternion.Euler(0, 0, -38);
            Caja(pulgar, "Una", NAMat.Hex("#d9a48a"), new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(48, 44));
            for (int i = 0; i < 3; i++) Caja(celular, "Dedo", Color.Lerp(piel, Color.black, i * 0.05f), new Vector2(1f, 0f), new Vector2(18, 170 + i * 92), new Vector2(64, 78));
            var manga = Caja(palma, "Manga", NAMat.Hex("#5b2620"), new Vector2(0.5f, 0f), new Vector2(0, -60), new Vector2(230, 170));
            manga.SetAsFirstSibling();
            panel.SetActive(false);
        }

        static RectTransform Caja(Transform padre, string nombre, Color color, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var g = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(padre, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = g.GetComponent<Image>(); im.color = color; im.raycastTarget = false;
            return r;
        }

        static void AppBoton(Transform pantalla, string texto, float y, UnityEngine.Events.UnityAction accion)
        {
            var b = Boton(pantalla, texto, new Vector2(0.5f, y), Vector2.zero, new Vector2(470, 104), () => { NASonido.SonarUI("click"); accion(); });
            b.GetComponent<Image>().color = new Color(0.2f, 0.09f, 0.22f, 0.95f);
            b.GetComponentInChildren<Text>().fontSize = 38;
        }

        // Sacar el celular del bolsillo (con el juego en pausa: tiempo sin escalar)
        IEnumerator Sacar(bool sacar)
        {
            float y0 = sacar ? -1150f : celular.anchoredPosition.y, y1 = sacar ? 10f : -1150f;
            float g0 = sacar ? -16f : -3f, g1 = sacar ? -3f : 12f;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / (sacar ? 0.38f : 0.25f))
            {
                float e = sacar ? 1f + 2.2f * Mathf.Pow(t - 1f, 3) + 1.2f * Mathf.Pow(t - 1f, 2) : t * t;
                celular.anchoredPosition = new Vector2(sacar ? Mathf.Lerp(160f, 0f, e) : 0f, Mathf.LerpUnclamped(y0, y1, e));
                celular.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(g0, g1, e));
                yield return null;
            }
            celular.anchoredPosition = new Vector2(0, y1); celular.localRotation = Quaternion.Euler(0, 0, g1);
            if (!sacar) panel.SetActive(false);
            anim = null;
        }

        public static RectTransform Boton(Transform padre, string texto, Vector2 ancla, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject(texto, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            go.GetComponent<Image>().color = new Color(0.45f, 0.08f, 0.06f, 0.85f);
            var o = go.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.62f, 0.2f, 0.8f); o.effectDistance = new Vector2(2, -2);
            go.GetComponent<Button>().onClick.AddListener(accion);
            Forja3DGameManager.Texto(go.transform, texto, 44, TextAnchor.MiddleCenter);
            return r;
        }

        void Update()
        {
            if (!Forja3DInput.EsTactil && Input.GetKeyDown(KeyCode.Escape)) { if (Activa) Continuar(); else Pausar(); }
        }

        public void Pausar()
        {
            if (Activa || Forja3DGameManager.Terminado || !panel) return;
            Activa = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (!controles) controles = GameObject.Find("ControlesTactiles");
            if (controles) controles.SetActive(false);
            Forja3DInput.Reiniciar();
            var esc = SceneManager.GetActiveScene().name;
            var o = NAOleadas.Inst;
            textoRecord.text = $"{NAMapas.Titulo(esc)}\n<color=#ffb347>Oleada {(o ? o.Oleada : 0)}  ·  Récord: {NARecord.De(esc)} oleadas</color>";
            reloj.text = System.DateTime.Now.ToString("HH:mm") + "<size=22>                              4G  " + (SystemInfo.batteryLevel < 0f ? 87 : Mathf.Clamp(Mathf.RoundToInt(SystemInfo.batteryLevel * 100f), 1, 100)) + "%</size>";
            reloj.supportRichText = true;
            panel.SetActive(true);
            NASonido.SonarUI("celular");
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Sacar(true));
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        public void Continuar()
        {
            if (!Activa) return;
            Activa = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (controles) controles.SetActive(true);
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Sacar(false));
        }

        void Cargar(int indice, bool selector)
        {
            Activa = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Forja3DTitle.AbrirSelector = selector;
            SceneManager.LoadScene(indice);
        }
    }
}
