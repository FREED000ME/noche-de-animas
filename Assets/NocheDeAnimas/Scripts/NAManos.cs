// Noche de Ánimas — las manos del protagonista en primera persona.
// Dos antebrazos con manga y manos sujetan el arma que traiga: la derecha en la empuñadura y la izquierda
// adelante. Con la resortera, la izquierda sostiene la horqueta y la derecha estira la liga hasta la cara;
// al soltar, la liga regresa y la mano vuelve a tensarla. Al recargar, la mano izquierda baja por munición.
using UnityEngine;

namespace NocheDeAnimas
{
    public class NAManos : MonoBehaviour
    {
        static readonly Color Piel = NAMat.Hex("#b07a50"), Manga = NAMat.Hex("#5b2620"), Puno = NAMat.Hex("#3d1a16");

        NATirador tirador;
        Brazo der, izq;
        LineRenderer ligaI, ligaD;
        string id;
        Bounds b;          // límites del arma en el espacio de la mano
        float tension = 1f; // resortera: 0 suelta, 1 estirada
        float ultimoVisto;

        class Brazo
        {
            public Transform mano, antebrazo, puno;
            public Vector3 codo; // fuera de cuadro, abajo y hacia atrás
        }

        public static NAManos Crear(Transform padre, NATirador t)
        {
            var g = new GameObject("Manos"); g.transform.SetParent(padre, false);
            var m = g.AddComponent<NAManos>();
            m.tirador = t;
            m.der = m.NuevoBrazo("Derecha", new Vector3(0.16f, -0.38f, -0.42f), false);
            m.izq = m.NuevoBrazo("Izquierda", new Vector3(-0.42f, -0.36f, -0.3f), true);
            m.ligaI = Liga(g.transform); m.ligaD = Liga(g.transform);
            return m;
        }

        static LineRenderer Liga(Transform p)
        {
            var l = new GameObject("Liga").AddComponent<LineRenderer>();
            l.transform.SetParent(p, false);
            l.useWorldSpace = false; l.positionCount = 2; l.widthMultiplier = 0.009f;
            l.material = NAMat.De(NAMat.Hex("#b3261e"));
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
            return l;
        }

        Brazo NuevoBrazo(string nombre, Vector3 codo, bool izquierda)
        {
            var br = new Brazo { codo = codo };
            br.mano = new GameObject("Mano" + nombre).transform; br.mano.SetParent(transform, false);
            // Puño cerrado: palma, dedos doblados y pulgar
            NAMat.Pieza(PrimitiveType.Cube, br.mano, new Vector3(0, 0, -0.01f), new Vector3(0.075f, 0.085f, 0.09f), Piel);
            NAMat.Pieza(PrimitiveType.Capsule, br.mano, new Vector3(0, -0.01f, 0.045f), new Vector3(0.07f, 0.04f, 0.05f), Piel * 0.95f, new Vector3(0, 0, 90));
            NAMat.Pieza(PrimitiveType.Capsule, br.mano, new Vector3(izquierda ? 0.04f : -0.04f, 0.03f, 0.03f), new Vector3(0.028f, 0.035f, 0.028f), Piel, new Vector3(60, 0, 0));
            br.antebrazo = NAMat.Pieza(PrimitiveType.Capsule, transform, Vector3.zero, Vector3.one, Manga);
            br.puno = NAMat.Pieza(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Puno);
            return br;
        }

        // Al cambiar de arma: mide el modelo para saber dónde van las manos
        public void Ajustar(GameObject arma, string idArma)
        {
            id = idArma;
            b = arma ? NAModelos.Limites(arma, transform.parent) : new Bounds(new Vector3(0, 0, 0.2f), new Vector3(0.08f, 0.15f, 0.5f));
            if (b.size == Vector3.zero) b = new Bounds(new Vector3(0, 0, 0.2f), new Vector3(0.08f, 0.15f, 0.5f));
            tension = 1f;
            bool res = id == "resortera";
            ligaI.enabled = ligaD.enabled = res;
        }

        void LateUpdate()
        {
            if (!tirador || id == null) return;
            float L = b.size.z, h = b.size.y;
            float zb = b.min.z;
            Vector3 manoD, manoI;
            Quaternion rotD = Quaternion.identity, rotI = Quaternion.identity;
            float recarga = tirador.Recargando ? Mathf.Sin(tirador.ProgresoRecarga * Mathf.PI) : 0f;

            if (id == "resortera")
            {
                // Al disparar se suelta; luego la mano derecha vuelve a estirar la liga
                if (tirador.UltimoDisparo > ultimoVisto) { ultimoVisto = tirador.UltimoDisparo; tension = 0f; }
                float objetivo = tirador.Recargando ? 0f : 1f;
                tension = Mathf.MoveTowards(tension, objetivo, Time.deltaTime / 0.4f);
                float t = Mathf.SmoothStep(0f, 1f, tension);
                float cx = b.center.x, cz = b.center.z;
                manoI = new Vector3(cx, b.min.y + h * 0.18f, cz);
                rotI = Quaternion.Euler(0, 0, -8f);
                var bolsa = new Vector3(cx + 0.01f, b.max.y - h * 0.12f, cz - 0.03f - t * 0.3f);
                manoD = bolsa + new Vector3(0.02f, -0.03f, -0.03f) + Vector3.down * recarga * 0.25f;
                rotD = Quaternion.Euler(-20f * t, 0, 25f);
                // Ligas: de las puntas de la horqueta a la badana que sujeta la mano
                var puntaI = new Vector3(b.min.x + b.size.x * 0.12f, b.max.y - h * 0.06f, cz);
                var puntaD = new Vector3(b.max.x - b.size.x * 0.12f, b.max.y - h * 0.06f, cz);
                var pBolsa = transform.InverseTransformPoint(transform.parent.TransformPoint(bolsa));
                ligaI.SetPosition(0, transform.InverseTransformPoint(transform.parent.TransformPoint(puntaI))); ligaI.SetPosition(1, pBolsa);
                ligaD.SetPosition(0, transform.InverseTransformPoint(transform.parent.TransformPoint(puntaD))); ligaD.SetPosition(1, pBolsa);
            }
            else if (id == "hechiza")
            {
                manoD = new Vector3(b.center.x, b.min.y + h * 0.3f, zb + L * 0.2f);
                manoI = manoD + new Vector3(-0.045f, -0.02f, 0.02f);
                rotI = Quaternion.Euler(0, 0, 35f);
                manoI += new Vector3(-0.08f, -0.2f, -0.12f) * recarga;
            }
            else
            {
                // Armas largas: empuñadura atrás y la otra mano bajo el cañón
                float atras = id == "cohetero" ? 0.38f : 0.25f, adelante = id == "cohetero" ? 0.62f : 0.62f;
                manoD = new Vector3(b.center.x + 0.01f, b.min.y + h * (id == "ballesta" ? 0.2f : 0.25f), zb + L * atras);
                manoI = new Vector3(b.center.x - 0.01f, b.min.y + h * 0.2f, zb + L * adelante);
                rotI = Quaternion.Euler(0, 0, 20f);
                // Recargar: la izquierda baja a la bolsa por munición y regresa
                manoI = Vector3.Lerp(manoI, new Vector3(-0.15f, -0.32f, 0.05f), recarga);
            }
            Colocar(der, manoD, rotD);
            Colocar(izq, manoI, rotI);
        }

        void Colocar(Brazo br, Vector3 enArma, Quaternion giro)
        {
            // enArma está en el espacio del padre (la mano del tirador); los brazos viven en este transform
            var p = transform.InverseTransformPoint(transform.parent.TransformPoint(enArma));
            br.mano.localPosition = p;
            br.mano.localRotation = giro;
            var muneca = p + new Vector3(0, -0.01f, -0.05f);
            Segmento(br.antebrazo, br.codo, muneca, 0.05f);
            Segmento(br.puno, muneca + (br.codo - muneca).normalized * 0.01f, muneca + (br.codo - muneca).normalized * 0.05f, 0.054f);
        }

        static void Segmento(Transform t, Vector3 a, Vector3 c, float radio)
        {
            var d = c - a;
            t.localPosition = (a + c) * 0.5f;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            t.localScale = new Vector3(radio * 2f, d.magnitude * 0.5f, radio * 2f);
        }
    }
}
