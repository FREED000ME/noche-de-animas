// Noche de Ánimas — cuando te alcanzan: caes al suelo, los muertos se te echan encima a comer
// y luego aparece el GAME OVER con sangre escurriendo, con REINTENTAR y MENÚ PRINCIPAL.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Forja3D;

namespace NocheDeAnimas
{
    public class NAMuerte : MonoBehaviour
    {
        public static bool Comido { get; private set; }
        static Sprite gota, franja;

        void Awake() { Comido = false; Forja3DGameManager.DerrotaPersonalizada = Empezar; }
        void OnDestroy() { if (Forja3DGameManager.DerrotaPersonalizada == (System.Action)Empezar) Forja3DGameManager.DerrotaPersonalizada = null; }

        void Empezar()
        {
            if (Comido) return;
            Comido = true;
            StartCoroutine(Secuencia());
        }

        IEnumerator Secuencia()
        {
            var cam = Camera.main ? Camera.main.transform : null;
            var j = NAJugador.Transform;
            var centro = j ? j.position : (cam ? cam.position : Vector3.zero);
            if (NACamaraFP.Inst) NACamaraFP.Inst.enabled = false;
            if (NATirador.Instancia) NATirador.Instancia.OcultarArma();
            var controles = GameObject.Find("ControlesTactiles"); if (controles) controles.SetActive(false);
            NASonido.Ambiente(null); // se apaga la música; quedan los muertos comiendo
            NASonido.Sonar("dolor", null, 1f, 0.85f);

            // Los más cercanos se agachan alrededor (si hay pocos, llegan más)
            var comensales = new List<NAZombie>();
            var vivos = new List<NAZombie>(NAZombie.Vivos);
            vivos.Sort((a, b) => (a.transform.position - centro).sqrMagnitude.CompareTo((b.transform.position - centro).sqrMagnitude));
            foreach (var z in vivos) { if (z && !z.Muerto && !z.esJefe) comensales.Add(z); if (comensales.Count >= 4) break; }
            for (int k = comensales.Count; k < 3; k++)
            {
                var a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                var z = NAZombie.Crear(TipoZombie.Caminante, centro + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 6f, true);
                comensales.Add(z);
            }
            float paso = 360f / comensales.Count, giro0 = Random.Range(0f, 360f);
            for (int k = 0; k < comensales.Count; k++)
            {
                float a = (giro0 + k * paso) * Mathf.Deg2Rad;
                comensales[k].Comer(centro, centro + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.85f);
            }

            // La cámara cae de lado y queda mirando hacia arriba, entre ellos
            NASonido.Bucle("comer", centro, 1f);
            if (cam)
            {
                cam.SetParent(null, true);
                Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
                var dirMirar = comensales.Count > 0 ? (comensales[0].transform.position - centro) : Vector3.forward; dirMirar.y = 0;
                var p1 = centro + Vector3.up * 0.28f;
                var r1 = Quaternion.LookRotation(Vector3.up * 0.75f + dirMirar.normalized * 0.65f) * Quaternion.Euler(0, 0, 70f);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
                {
                    float e = 1f - (1f - t) * (1f - t);
                    cam.position = Vector3.Lerp(p0, p1, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.15f;
                    cam.rotation = Quaternion.Slerp(r0, r1, e);
                    yield return null;
                }
                Forja3DFX.Polvo(centro, 1f);
                // Mordidas: sacudidas, sangre en el suelo y en la pantalla
                var ui = Lienzo("Mordidas", 70);
                float fin = Time.time + 4.2f, proxima = 0f;
                while (Time.time < fin)
                {
                    if (Time.time > proxima)
                    {
                        proxima = Time.time + Random.Range(0.25f, 0.55f);
                        Forja3DFX.Sangre(centro + Vector3.up * 0.3f + Random.insideUnitSphere * 0.3f, Vector3.up, 10);
                        NASplash.En(centro + Vector3.up * 0.2f, new Color(0.5f, 0.02f, 0.02f), 4, 2f, 0.8f);
                        Mancha(ui.transform);
                    }
                    cam.position = p1 + Random.insideUnitSphere * 0.03f;
                    cam.rotation = r1 * Quaternion.Euler(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 0);
                    yield return null;
                }
            }
            else yield return new WaitForSeconds(4f);
            GameOver();
        }

        // Manchas de sangre que caen sobre la pantalla
        static void Mancha(Transform lienzo)
        {
            var g = new GameObject("Mancha", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(lienzo, false);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(Random.value, Random.Range(0.1f, 0.9f));
            float s = Random.Range(140f, 420f);
            r.sizeDelta = new Vector2(s, s * Random.Range(0.7f, 1.2f));
            r.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            var im = g.GetComponent<Image>(); im.sprite = Gota(); im.color = new Color(Random.Range(0.35f, 0.6f), 0f, 0f, Random.Range(0.55f, 0.85f));
            im.raycastTarget = false;
        }

        void GameOver()
        {
            NASonido.Sonar("gameover", null, 1f);
            var c = Lienzo("GameOver", 95);
            var fondo = Panel(c.transform, new Color(0.05f, 0f, 0f, 0f));
            StartCoroutine(Aparecer(fondo.GetComponent<Image>(), 0.82f, 1.2f));

            // Franja de sangre arriba y gotas que escurren a distintas velocidades
            var banda = new GameObject("Banda", typeof(RectTransform), typeof(Image));
            banda.transform.SetParent(c.transform, false);
            var rb = banda.GetComponent<RectTransform>(); rb.anchorMin = new Vector2(0, 1); rb.anchorMax = new Vector2(1, 1); rb.pivot = new Vector2(0.5f, 1); rb.sizeDelta = new Vector2(0, 170); rb.anchoredPosition = Vector2.zero;
            var ib = banda.GetComponent<Image>(); ib.sprite = Franja(); ib.color = new Color(0.55f, 0.02f, 0.02f); ib.raycastTarget = false;
            for (int i = 0; i < 26; i++) StartCoroutine(Escurrir(c.transform, (i + Random.value) / 26f));

            var titulo = Forja3DGameManager.Texto(c.transform, "TE COMIERON", 150, TextAnchor.MiddleCenter);
            titulo.color = new Color(0.85f, 0.05f, 0.04f); titulo.fontStyle = FontStyle.Bold;
            titulo.rectTransform.anchorMin = new Vector2(0, 0.56f); titulo.rectTransform.anchorMax = new Vector2(1, 0.8f);
            var sombra = titulo.gameObject.AddComponent<Outline>(); sombra.effectColor = Color.black; sombra.effectDistance = new Vector2(4, -4);
            var esc = SceneManager.GetActiveScene().name;
            var o = NAOleadas.Inst;
            var sub = Forja3DGameManager.Texto(c.transform, $"GAME OVER\n<size=38><color=#ffb347>{NAMapas.Titulo(esc)}  ·  Oleada {(o ? o.Oleada : 0)}  ·  {NAPuntos.Puntos} pts</color></size>", 64, TextAnchor.MiddleCenter);
            sub.supportRichText = true; sub.color = new Color(0.95f, 0.9f, 0.85f);
            sub.rectTransform.anchorMin = new Vector2(0, 0.42f); sub.rectTransform.anchorMax = new Vector2(1, 0.58f);

            NAPausa.Boton(c.transform, "REINTENTAR", new Vector2(0.5f, 0.28f), new Vector2(-340, 0), new Vector2(600, 120), () => { NASonido.Sonar("click"); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
            NAPausa.Boton(c.transform, "MENÚ PRINCIPAL", new Vector2(0.5f, 0.28f), new Vector2(340, 0), new Vector2(600, 120), () => { NASonido.Sonar("click"); Forja3DTitle.AbrirSelector = false; SceneManager.LoadScene(0); });
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        IEnumerator Aparecer(Image im, float alfa, float seg)
        {
            var c = im.color;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / seg) { c.a = alfa * t; im.color = c; yield return null; }
            c.a = alfa; im.color = c;
        }

        IEnumerator Escurrir(Transform lienzo, float x)
        {
            yield return new WaitForSecondsRealtime(Random.Range(0f, 1.2f));
            var g = new GameObject("Gota", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(lienzo, false);
            g.transform.SetSiblingIndex(2);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(x, 1f); r.pivot = new Vector2(0.5f, 1f);
            float ancho = Random.Range(18f, 46f), largo = Random.Range(180f, 820f), vel = Random.Range(60f, 220f);
            r.anchoredPosition = new Vector2(0, -120f);
            var im = g.GetComponent<Image>(); im.sprite = Gota(); im.type = Image.Type.Sliced; im.raycastTarget = false;
            im.color = new Color(Random.Range(0.45f, 0.6f), 0.01f, 0.01f);
            float h = 0f;
            while (h < largo)
            {
                h += vel * Time.unscaledDeltaTime * (1f - h / largo * 0.7f);
                r.sizeDelta = new Vector2(ancho, Mathf.Max(ancho * 1.2f, h));
                yield return null;
            }
        }

        static Canvas Lienzo(string nombre, int orden)
        {
            var go = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = orden;
            var esc = go.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            return c;
        }

        static GameObject Panel(Transform padre, Color color)
        {
            var g = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(padre, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            g.GetComponent<Image>().color = color;
            return g;
        }

        // Gota: hilo que baja y termina en una bola redonda. Es un sprite "sliced": al estirarse solo crece el hilo
        static Sprite Gota()
        {
            if (gota) return gota;
            const int W = 64, H = 192, R = 30;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - (W - 1) / 2f, dy = y - R;
                    float bola = R - Mathf.Sqrt(dx * dx + dy * dy);
                    float v = (y - R) / (float)(H - R);              // 0 en la bola, 1 arriba
                    float hilo = y > R ? Mathf.Lerp(R * 0.85f, R * 0.45f, v) - Mathf.Abs(dx) : -1f;
                    float a = Mathf.Clamp01(Mathf.Max(bola, hilo) * 0.8f);
                    bool reflejo = dx > -18 && dx < -8 && dy > 0 && dy < 12;
                    byte c = (byte)(reflejo ? 120 : 255);
                    px[y * W + x] = new Color32(255, c, c, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            gota = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f, 0, SpriteMeshType.FullRect, new Vector4(0, R * 2, 0, 0));
            return gota;
        }

        // Franja con borde inferior ondulado
        static Sprite Franja()
        {
            if (franja) return franja;
            const int W = 512, H = 64;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int x = 0; x < W; x++)
            {
                float borde = 0.35f + 0.18f * Mathf.Sin(x * 0.045f) + 0.12f * Mathf.Sin(x * 0.13f + 1.7f) + 0.06f * Mathf.Sin(x * 0.37f);
                for (int y = 0; y < H; y++)
                {
                    float v = (y + 0.5f) / H;
                    byte a = (byte)(Mathf.Clamp01((v - borde) * 20f) * 255);
                    px[y * W + x] = new Color32(255, 255, 255, a);
                }
            }
            t.SetPixels32(px); t.Apply();
            franja = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f);
            return franja;
        }
    }
}
