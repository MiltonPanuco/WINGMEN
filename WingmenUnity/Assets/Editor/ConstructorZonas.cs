// Baños, comedor, calle y parque armados con modelos (todos CC0) en lugar de cajas:
//  · Baños: Tiny Treats "Bubbly Bathroom" (excusados con tapa, lavabos con mueble, espejos, patitos...).
//  · Comedor: KayKit "Furniture Bits" (lámparas que se prenden, cuadros, macetas).
//  · Calle: KayKit "City Builder Bits" (edificios, faroles que se apagan, hidrantes que echan agua, semáforos).
//  · Parque: Tiny Treats "Pretty Park" y "Fun Playground" (fuente, árboles, bancas, columpios, carrusel...).
// Lo que se puede usar con E es una Cosa (ver Scripts/Cosa.cs). Los lugares del juego (Lugares.cs) no cambian.
using UnityEditor;
using UnityEngine;

public static partial class ConstructorEscena
{
    // ================= BAÑOS =================
    static void BanosModelos(Transform raiz)
    {
        var t = Grupo("Baños modelos", raiz);
        var choques = Grupo("Choques baños", t);

        // Excusados (el que se sienta ve hacia la puerta del cubículo, -z) con tapa que sube y baja
        for (int i = 0; i < Lugares.Inodoros.Length; i++)
        {
            var w = Lugares.Inodoros[i];
            var wc = ModeloAlto("Bano/toilet", new Vector3(w.x, 0, 15.45f), 180, 0.8f, t);
            AlMuro(wc, 'Z', 15.9f);
            Choque(wc, choques);
            var tapa = NuevaCosa(wc, Cosa.Tipo.Bisagra, "Bajar la tapa", "Subir la tapa", 0.6f, new Vector3(w.x, 0, 14.8f));
            tapa.pieza = Hijo(wc, "lid");
            tapa.eje = Vector3.right;
            tapa.angulo = 88f;
            // Papel en la pared del cubículo
            var papel = ModeloAlto("Bano/toilet_roll_holder", new Vector3(w.x + 0.55f, 0.62f, w.z - 0.15f), -90, 0.17f, t);
            AlMuro(papel, 'X', w.x + 0.675f);
        }

        // Lavabos con su mueble, espejo redondo, jabonera, patito y basurero
        var lavabos = new[]
        {
            (pos: new Vector3(15.45f, 0, 12.5f), yaw: 90f, lado: 'x', plano: 15.1f, espejo: new Vector3(15.12f, 1.68f, 12.5f)),
            (pos: new Vector3(21.6f, 0, 10.8f), yaw: 0f, lado: 'z', plano: 10.5f, espejo: new Vector3(21.6f, 1.68f, 10.52f)),
        };
        foreach (var l in lavabos)
        {
            var mueble = ModeloAlto("Bano/cabinet_bathroom", l.pos, l.yaw, 1.36f, t);   // a la altura de la cintura (antes quedaba muy bajito)
            AlMuro(mueble, l.lado, l.plano);
            Choque(mueble, choques);
            var espejo = ModeloAlto("Bano/mirror", l.espejo, l.yaw, 0.85f, t);
            AlMuro(espejo, l.lado, l.plano);
            var bm = Limites(mueble);
            var frente = Quaternion.Euler(0, l.yaw, 0) * Vector3.forward;
            var lado = Quaternion.Euler(0, l.yaw, 0) * Vector3.right;
            // La cubierta del mueble (con la malla real: la caja de choque llega hasta la llave y todo quedaba flotando)
            float arriba = CubiertaReal(mueble, bm.center + lado * 0.36f + frente * 0.02f, bm.max.y - 0.15f);
            var patito = ModeloAlto("Bano/ducky", bm.center - lado * 0.36f + new Vector3(0, arriba - bm.center.y, 0) + frente * 0.05f, l.yaw + 30, 0.12f, t);
            var cp = NuevaCosa(patito, Cosa.Tipo.Chillido, "Apretar el patito", "", 1.3f, new Vector3(bm.center.x, 0, bm.center.z) + frente * 0.7f - lado * 0.6f);
            cp.pieza = patito.transform;
            float arriba2 = CubiertaReal(mueble, bm.center - lado * 0.15f - frente * 0.15f, arriba);
            ModeloAlto("Bano/toothbrush_cup_decorated", bm.center - lado * 0.15f + new Vector3(0, arriba2 - bm.center.y, 0) - frente * 0.15f, l.yaw, 0.16f, t);
            ModeloAlto("Bano/mat", new Vector3(bm.center.x, 0.03f, bm.center.z) + frente * 0.85f, l.yaw, 0.02f, t);
        }
        foreach (var p in new[] { new Vector3(15.45f, 0, 11.3f), new Vector3(20.85f, 0, 10.85f) })
            Choque(ModeloAlto("Bano/bin", p, 0, 0.45f, t), choques);
        foreach (var p in Lugares.PlantasBano)
            Choque(ModeloAlto("Bano/plant", p, Random.Range(0, 360), 0.7f, t), choques);
        // Repisita con toallas y rollos de repuesto
        var repisa = ModeloAlto("Bano/wall_shelf_small", new Vector3(15.2f, 1.55f, 14.8f), 90, 0.16f, t);
        AlMuro(repisa, 'x', 15.1f);
        var br = Limites(repisa);
        ModeloAlto("Bano/towel_stacked", new Vector3(br.center.x, br.max.y, br.center.z), 90, 0.18f, t);
        ModeloAlto("Bano/toilet_roll_stack", new Vector3(25.6f, 0, 15.5f), 0, 0.35f, t);
        ModeloAlto("Bano/candle", new Vector3(br.center.x, br.max.y, br.center.z - 0.3f), 0, 0.12f, t);

        MingitoriosYPuertas(t);
        Fijar(t);
    }

    // Cuadros con marco (KayKit, CC0), separados entre sí y lejos de los apliques y de la cabina del DJ
    static void CuadrosComedor(Transform t)
    {
        var g = Grupo("Cuadros", t);
        var pared = new[]
        {
            (m: "Muebles/pictureframe_large_A", p: new Vector3(0.1f, 1.55f, 5.0f), yaw: 90f, alto: 1.0f, lado: 'x', plano: 0.1f),
            (m: "Muebles/pictureframe_medium", p: new Vector3(0.1f, 1.7f, 8.75f), yaw: 90f, alto: 0.75f, lado: 'x', plano: 0.1f),
            (m: "Muebles/pictureframe_large_B", p: new Vector3(0.1f, 1.55f, 13.3f), yaw: 90f, alto: 1.0f, lado: 'x', plano: 0.1f),
            (m: "Muebles/pictureframe_large_A", p: new Vector3(5.75f, 1.6f, 15.9f), yaw: 180f, alto: 0.95f, lado: 'Z', plano: 15.9f),
            (m: "Muebles/pictureframe_small_A", p: new Vector3(14.9f, 1.75f, 13.9f), yaw: -90f, alto: 0.5f, lado: 'X', plano: 14.9f),
        };
        foreach (var c in pared)
        {
            var go = ModeloAlto(c.m, c.p, c.yaw, c.alto, g);
            AlMuro(go, c.lado, c.plano);
        }
    }

    // Altura de la cubierta en ese punto, tocando la malla del modelo (no su caja)
    static float CubiertaReal(GameObject modelo, Vector3 punto, float siNoHay)
    {
        var temp = new System.Collections.Generic.List<MeshCollider>();
        foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>())
        {
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            temp.Add(mc);
        }
        Physics.SyncTransforms();
        float y = siNoHay;
        var desde = new Vector3(punto.x, 3f, punto.z);
        foreach (var h in Physics.RaycastAll(desde, Vector3.down, 4f))
            if (temp.Contains(h.collider as MeshCollider)) { y = h.point.y; break; }
        // RaycastAll no viene ordenado: el más alto de la malla es la cubierta
        foreach (var h in Physics.RaycastAll(desde, Vector3.down, 4f))
            if (temp.Contains(h.collider as MeshCollider) && h.point.y > y) y = h.point.y;
        foreach (var mc in temp) Object.DestroyImmediate(mc);
        return y;
    }

    // Mingitorios de porcelana (no cajas), mamparas, puertas de los cubículos y de los baños que abren y cierran,
    // secadores y dispensadores de toallas que se usan con E.
    static void MingitoriosYPuertas(Transform t)
    {
        var porcelana = Mat("Porcelana", new Color(0.97f, 0.97f, 1f));
        var hueco = Mat("Porcelana sombra", new Color(0.78f, 0.84f, 0.9f), contorno: 0);
        var cromo = Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f);
        var pastilla = Mat("Pastilla mingitorio", new Color(0.35f, 0.75f, 1f), contorno: 0);
        var mampara = Mat("Cubiculo H", new Color(0.5f, 0.7f, 1f));
        const float muro = 25.9f;   // cara de la pared este del baño de caballeros
        foreach (var z in new[] { 12f, 13f, 14f })
        {
            var g = new GameObject("Mingitorio").transform;
            g.SetParent(t, false);
            g.position = new Vector3(muro, 0, z);
            // Cuerpo ovalado pegado a la pared, la boca más clara y la pastilla azul abajo
            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cuerpo.name = "Cuerpo mingitorio"; cuerpo.transform.SetParent(g, false);
            cuerpo.transform.position = new Vector3(muro - 0.12f, 0.86f, z);
            cuerpo.transform.localScale = new Vector3(0.34f, 0.36f, 0.4f);
            cuerpo.GetComponent<Renderer>().sharedMaterial = porcelana;
            var boca = Esfera("Boca mingitorio", new Vector3(muro - 0.27f, 0.8f, z), 1f, hueco, g, false);
            boca.transform.localScale = new Vector3(0.06f, 0.42f, 0.26f);
            var p = Esfera("Pastilla", new Vector3(muro - 0.25f, 0.62f, z), 1f, pastilla, g, false);
            p.transform.localScale = new Vector3(0.05f, 0.03f, 0.08f);
            // Tubo y fluxómetro cromados, con su palanca
            Cilindro("Tubo", new Vector3(muro - 0.07f, 1.36f, z), 0.04f, 0.3f, cromo, g, false);
            var valv = Cilindro("Fluxometro", new Vector3(muro - 0.12f, 1.52f, z), 0.08f, 0.14f, cromo, g, false);
            valv.transform.rotation = Quaternion.Euler(0, 0, 90);
            Cilindro("Tubo pared", new Vector3(muro - 0.05f, 1.52f, z), 0.04f, 0.1f, cromo, g, false).transform.rotation = Quaternion.Euler(0, 0, 90);
            var palanca = Caja("Palanca", new Vector3(muro - 0.2f, 1.48f, z + 0.06f), new Vector3(0.025f, 0.025f, 0.12f), cromo, g, false);
            var c = NuevaCosa(g.gameObject, Cosa.Tipo.Chillido, "Jalarle al mingitorio", "", 1.2f, new Vector3(muro - 0.65f, 0, z));
            c.pieza = palanca.transform;
            c.sonido = "descarga";
        }
        // Mamparas entre mingitorios
        foreach (var z in new[] { 11.5f, 12.5f, 13.5f, 14.5f })
            Caja("Mampara", new Vector3(muro - 0.3f, 1.05f, z), new Vector3(0.6f, 0.9f, 0.04f), mampara, t);

        // Puertas de los cubículos: frente fijo + puerta con bisagra (empiezan abiertas)
        var madera = Mat("Puerta baño", new Color(0.36f, 0.22f, 0.16f));
        for (int i = 0; i < Lugares.Inodoros.Length; i++)
        {
            var w = Lugares.Inodoros[i];
            var col = Mat(i < 3 ? "Cubiculo" : "Cubiculo H", i < 3 ? new Color(1f, 0.6f, 0.75f) : new Color(0.5f, 0.7f, 1f));
            const float zf = 14.2f;
            Caja("Frente cubiculo", new Vector3(w.x + 0.455f, 1.05f, zf), new Vector3(0.47f, 1.7f, 0.04f), col, t);
            var bis = new GameObject("Puerta cubiculo").transform;
            bis.SetParent(t, false);
            bis.position = new Vector3(w.x - 0.66f, 0, zf);
            var hoja = Caja("Hoja", new Vector3(w.x - 0.66f + 0.235f + 0.21f, 1.05f, zf), new Vector3(0.88f, 1.62f, 0.035f), col, bis);
            hoja.transform.position = bis.position + new Vector3(0.44f, 1.05f, 0);
            Caja("Jaladera", bis.position + new Vector3(0.8f, 1.05f, -0.03f), new Vector3(0.03f, 0.14f, 0.03f), cromo, bis, false);
            Caja("Jaladera", bis.position + new Vector3(0.8f, 1.05f, 0.03f), new Vector3(0.03f, 0.14f, 0.03f), cromo, bis, false);
            var cp = NuevaCosa(bis.gameObject, Cosa.Tipo.Bisagra, "Abrir la puerta", "Cerrar la puerta", 1.0f, new Vector3(w.x - 0.1f, 0, zf));   // en la línea de la puerta: se alcanza desde adentro y desde afuera
            cp.pieza = bis; cp.eje = Vector3.up; cp.angulo = 90f; cp.prendidaAlInicio = true;
        }

        // Puertas de entrada de cada baño (cerradas; abren hacia adentro)
        foreach (var (x0, dama) in new[] { (17.02f, true), (23.02f, false) })
        {
            var bis = new GameObject(dama ? "Puerta baño damas" : "Puerta baño caballeros").transform;
            bis.SetParent(t, false);
            bis.position = new Vector3(x0, 0, 10.4f);
            var hoja = Caja("Hoja", bis.position + new Vector3(0.48f, 1.18f, 0), new Vector3(0.94f, 2.34f, 0.05f), madera, bis);
            var col = dama ? Mat("Rosa baño", new Color(1f, 0.35f, 0.65f), emision: 1.4f) : Mat("Azul baño", new Color(0.25f, 0.55f, 1f), emision: 1.4f);
            foreach (var lado in new[] { -1f, 1f })
            {
                Caja("Placa empuje", bis.position + new Vector3(0.78f, 1.1f, lado * 0.03f), new Vector3(0.1f, 0.3f, 0.01f), cromo, bis, false);
                Caja("Zoclo puerta", bis.position + new Vector3(0.48f, 0.12f, lado * 0.03f), new Vector3(0.9f, 0.2f, 0.01f), cromo, bis, false);
                Caja("Franja puerta", bis.position + new Vector3(0.48f, 1.75f, lado * 0.03f), new Vector3(0.9f, 0.04f, 0.01f), col, bis, false);
            }
            var cp = NuevaCosa(bis.gameObject, Cosa.Tipo.Bisagra, "Abrir la puerta", "Cerrar la puerta", 1.35f, new Vector3(x0 + 0.48f, 0, 10.4f));
            cp.pieza = bis; cp.eje = Vector3.up; cp.angulo = -100f;
        }

        // Secadores de manos (redondeados, con boquilla) y dispensadores de toallas de papel
        foreach (var (pared, haciaAdentro, aparato) in new[] { (15.1f, 1f, Lugares.Secadores[0].aparato), (25.9f, -1f, Lugares.Secadores[1].aparato) })
        {
            var cuerpo = Caja("Secador", new Vector3(pared + haciaAdentro * 0.09f, aparato.y + 0.02f, aparato.z), new Vector3(0.18f, 0.26f, 0.3f), Mat("Secador", new Color(0.95f, 0.95f, 0.97f)), t, false);
            Caja("Frente secador", new Vector3(pared + haciaAdentro * 0.185f, aparato.y + 0.05f, aparato.z), new Vector3(0.01f, 0.12f, 0.22f), cromo, t, false);
            Cilindro("Boquilla", new Vector3(pared + haciaAdentro * 0.12f, aparato.y - 0.15f, aparato.z), 0.07f, 0.1f, cromo, t, false);
        }
        foreach (var (pos, frente) in new[] { (new Vector3(15.1f, 1.35f, 11.55f), Vector3.right), (new Vector3(22.55f, 1.35f, 10.5f), Vector3.forward) })
        {
            var g = new GameObject("Toallas de papel").transform;
            g.SetParent(t, false);
            g.SetPositionAndRotation(pos + frente * 0.07f, Quaternion.LookRotation(frente));
            var caja = Caja("Dispensador", g.position, new Vector3(0.3f, 0.38f, 0.14f), Mat("Secador", Color.white), g, false);
            caja.transform.rotation = g.rotation;
            var ventana = Caja("Ventanita", g.position + frente * 0.071f + Vector3.up * 0.06f, new Vector3(0.12f, 0.12f, 0.005f), Mat("Porcelana sombra", Color.gray), g, false);
            ventana.transform.rotation = g.rotation;
            var hojita = Caja("Toalla", g.position + frente * 0.05f - Vector3.up * 0.22f, new Vector3(0.2f, 0.08f, 0.005f), Mat("Toallas", new Color(0.92f, 0.92f, 0.95f)), g, false);
            hojita.transform.rotation = g.rotation;
            var c = NuevaCosa(g.gameObject, Cosa.Tipo.Chillido, "Sacar una toalla", "", 1.1f, new Vector3(pos.x, 0, pos.z) + frente * 0.6f);
            c.pieza = hojita.transform;
            c.sonido = "papel";
        }
    }

    // ================= COMEDOR =================
    static void ComedorModelos(Transform raiz)
    {
        var t = Grupo("Comedor modelos", raiz);
        var choques = Grupo("Choques comedor", t);
        var foco = Mat("Foco lampara", new Color(1f, 0.85f, 0.55f), emision: 2.5f, contorno: 0);

        // Macetas (antes eran esferas)
        var macetas = new[] { new Vector3(0.5f, 0, 0.5f), new Vector3(14.4f, 0, 15.4f), new Vector3(12.2f, 0, 0.5f), new Vector3(0.5f, 0, 11.2f), new Vector3(14.4f, 0, 11.6f) };
        for (int i = 0; i < macetas.Length; i++)
            Choque(ModeloAlto(i % 2 == 0 ? "Muebles/cactus_medium_A" : "Bano/plant", macetas[i], Random.Range(0, 360), i % 2 == 0 ? 1.1f : 0.8f, t), choques);

        // Lámparas colgantes de vidrio sobre la barra; el apagador está en la orilla de la barra
        var vidrio = Mat("Vidrio ambar", new Color(1f, 0.6f, 0.25f), emision: 1.6f, contorno: 0);
        var negro = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        var colgantes = Grupo("Colgantes barra", t);
        Renderer focoMedio = null; var otros = new System.Collections.Generic.List<Renderer>();
        foreach (var x in new[] { 8.2f, 10.4f, 12.6f })
        {
            Cilindro("Cable colgante", new Vector3(x, 2.95f, 14.2f), 0.012f, 1.1f, negro, colgantes, false);
            Cilindro("Casquillo", new Vector3(x, 2.37f, 14.2f), 0.07f, 0.08f, negro, colgantes, false);
            var v = Esfera("Globo colgante", new Vector3(x, 2.2f, 14.2f), 1f, vidrio, colgantes, false);
            v.transform.localScale = new Vector3(0.26f, 0.32f, 0.26f);
            v.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (x == 10.4f) focoMedio = v.GetComponent<Renderer>(); else otros.Add(v.GetComponent<Renderer>());
        }
        var luzBarra = new GameObject("Luz colgantes").AddComponent<Light>();
        luzBarra.transform.SetParent(colgantes, false);
        luzBarra.transform.position = new Vector3(10.4f, 2f, 14.2f);
        luzBarra.type = LightType.Point; luzBarra.color = new Color(1f, 0.7f, 0.4f); luzBarra.intensity = 1.6f; luzBarra.range = 5f;
        var apagador = Caja("Apagador barra", new Vector3(13.95f, 1.3f, 15.88f), new Vector3(0.1f, 0.14f, 0.03f), Mat("Placa baño", Color.black), colgantes, false);
        var cl = NuevaCosa(colgantes.gameObject, Cosa.Tipo.Luz, "Apagar las luces de la barra", "Apagar las luces de la barra", 1.3f, new Vector3(13.9f, 0, 15.1f));
        cl.texto = "Prender las luces de la barra";
        cl.luz = luzBarra; cl.foco = focoMedio; cl.focosExtra = otros.ToArray(); cl.prendidaAlInicio = true;

        CuadrosComedor(t);
        Fijar(t);
    }

    // ================= CALLE =================
    // Faroles de KayKit (el brazo hacia la calle) que se pueden apagar; sólo algunos con luz de verdad
    static void FarolesModelos(Transform t, (Vector3 p, bool luz)[] faroles)
    {
        var foco = Mat("Foco farol", new Color(1f, 0.88f, 0.62f), emision: 1.4f, contorno: 0);
        foreach (var (p, conLuz) in faroles)
        {
            // Hacia dónde queda la calle desde este farol
            Vector3 brazo = p.z > -2f ? Vector3.back : p.x < -22f ? Vector3.right : p.x > 38f ? Vector3.left : p.z < -40f ? Vector3.forward
                          : p.x < -10f ? Vector3.left : p.x > 25f ? Vector3.right : p.z < -32f ? Vector3.back : Vector3.forward;
            float yaw = YawDesdeX(brazo);   // el brazo del modelo apunta a +x
            var farol = ModeloAlto("Ciudad/streetlight", p, yaw, 4.6f, t);
            var b = Limites(farol);
            var punta = new Vector3(b.center.x, b.max.y - 0.25f, b.center.z) + Vector3.Scale(brazo, b.extents) - brazo * 0.25f;
            // El foco cuelga del modelo (que está escalado): su tamaño se corrige para que mida 18 cm de verdad
            var f = Esfera("Foco", punta, 1f, foco, farol.transform, false);
            float k = 1f / farol.transform.lossyScale.x;
            f.transform.localScale = new Vector3(0.2f, 0.1f, 0.2f) * k;
            f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var c = NuevaCosa(farol, Cosa.Tipo.Luz, "Prender el farol", "Apagar el farol", 1.7f, new Vector3(p.x, 0, p.z));
            c.foco = f.GetComponent<Renderer>();
            c.prendidaAlInicio = true;
            // Charco de luz en el piso: se apaga con el farol (así se nota aunque el farol no tenga luz de verdad)
            var charco = Imagen("Charco de luz", t, new Vector3(punta.x, 0.035f, punta.z), new Vector2(conLuz ? 3.2f : 4.2f, conLuz ? 3.2f : 4.2f), MatImagen("charco_luz", Tex("charco_luz"), 1.6f, 0));
            charco.transform.rotation = Quaternion.Euler(90f, 0, 0);
            c.mostrar = new[] { charco.gameObject };
            if (conLuz) c.luz = Luz("Farol", punta - Vector3.up * 0.15f, new Color(1f, 0.8f, 0.45f), 2.5f, 12f, t);
            var poste = new GameObject("Choque farol").AddComponent<BoxCollider>();
            poste.transform.SetParent(t, false);
            poste.transform.position = p + Vector3.up * 2f;
            poste.size = new Vector3(0.3f, 4f, 0.3f);
        }
    }

    // Edificio de KayKit en lugar de una caja (frente = hacia dónde ve su puerta)
    static readonly string[] edificiosAltos = { "building_E_withoutBase", "building_F_withoutBase", "building_G_withoutBase", "building_H_withoutBase", "building_C_withoutBase", "building_D_withoutBase" };
    static readonly string[] edificiosBajos = { "building_A_withoutBase", "building_B_withoutBase" };
    static int cualEdificio;
    static Transform grupoEdificios;

    static Bounds EdificioModelo(Transform t, Vector3 pos, Vector3 frente, float escala, bool bajo, float linea = float.NaN)
    {
        if (!grupoEdificios) grupoEdificios = Grupo("Edificios modelos", t);
        t = grupoEdificios;
        var lista = bajo ? edificiosBajos : edificiosAltos;
        var nombre = lista[cualEdificio++ % lista.Length];
        var e = Modelo("Ciudad/" + nombre, pos, Quaternion.LookRotation(frente).eulerAngles.y, Vector3.one * escala, t);
        var b = Limites(e);
        if (!float.IsNaN(linea))
        {
            // Que el frente no se meta a la banqueta: si se pasa de la línea, se recorre para atrás
            float cara = frente.z > 0.5f ? b.max.z : frente.z < -0.5f ? -b.min.z : frente.x > 0.5f ? b.max.x : -b.min.x;
            float limite = frente.z > 0.5f || frente.x > 0.5f ? linea : -linea;
            if (cara > limite) { e.transform.position -= frente.normalized * (cara - limite); b = Limites(e); }
        }
        Choque(e, t);
        if (!bajo && cualEdificio % 2 == 0)
            ModeloAlto("Ciudad/watertower", new Vector3(b.center.x + 1.2f, b.max.y, b.center.z - 0.8f), 0, 2.6f, t);
        return b;
    }

    static void CalleModelos(Transform raiz)
    {
        var t = Grupo("Calle modelos", raiz);
        var choques = Grupo("Choques calle", t);

        // Hidrantes que echan agua con E
        foreach (var p in new[] { new Vector3(4f, 0, -0.3f), new Vector3(-12f, 0, -11.05f), new Vector3(29.75f, 0, -27f) })
        {
            var h = ModeloAlto("Ciudad/firehydrant", p, 0, 0.75f, t);
            Choque(h, choques);
            var b = Limites(h);
            var calle = p.z > -2f ? Vector3.back : p.x < 0 ? Vector3.forward : Vector3.right;
            var c = NuevaCosa(h, Cosa.Tipo.Agua, "Abrir el hidrante", "Cerrar el hidrante", 1.3f);
            c.chorro = new Vector3(b.center.x, b.min.y + b.size.y * 0.55f, b.center.z) + calle * 0.12f;
            c.dirChorro = calle + Vector3.up * 0.35f;
            c.fuerzaChorro = 5f;
        }
        // Botes de basura y contenedor en el callejón
        // (pocos y pegados a la pared: los de media banqueta y el que quedó en la calle se quitaron)
        foreach (var p in new[] { new Vector3(25.6f, 0, -0.3f), new Vector3(9f, 0, -11.1f), new Vector3(29.75f, 0, -12.2f) })
            Choque(ModeloAlto("Parque/pp_trashcan", p, 0, 0.85f, t), choques);
        var cont = ModeloAlto("Ciudad/dumpster", new Vector3(27.1f, 0, 13.5f), 90, 1.25f, t);
        Choque(cont, choques);
        ModeloAlto("Ciudad/box_A", new Vector3(27.2f, 0, 11.6f), 15, 0.45f, t);
        ModeloAlto("Ciudad/box_B", new Vector3(27.3f, 0, 11.1f), -10, 0.4f, t);
        // Semáforos en las esquinas de la avenida
        SemaforosYCruces(t, choques);
        Fijar(t);
        if (grupoEdificios) Fijar(grupoEdificios);
    }

    // Giro (en grados) que hace que el +x del modelo apunte hacia dir
    static float YawDesdeX(Vector3 dir) => Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;

    // Banca con respaldo (Tiny Treats) donde uno se puede sentar
    static GameObject BancaParque(Transform t, Transform choques, Vector3 pos, float yaw, bool sentable = true)
    {
        var banca = ModeloAlto("Parque/pp_bench", pos, yaw, 0.95f, t);
        Choque(banca, choques);
        if (sentable)
        {
            var frente = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var b = Limites(banca);
            var asiento = new Vector3(b.center.x, pos.y, b.center.z) + frente * 0.1f;
            var c = NuevaCosa(banca, Cosa.Tipo.Asiento, "Sentarte en la banca", "", 1.2f, asiento + frente * 0.5f);
            c.asiento = asiento;
            c.altoOjos = 1.15f;
            c.mirar = asiento + frente * 4f + Vector3.up * 1.1f;
            c.pararse = asiento + frente * 0.9f;
        }
        return banca;
    }

    // ================= PARQUE =================
    static void ParqueModelos(Transform t, Vector3 c)
    {
        var g = Grupo("Parque modelos", t);
        var choques = Grupo("Choques parque", g);
        var foco = Mat("Foco", new Color(1f, 0.85f, 0.55f), emision: 3f, contorno: 0);

        // Fuente (con E se cierra y se abre el agua)
        var fuente = Modelo("Parque/pp_fountain", c, 0, Vector3.one * 0.85f, g);
        Choque(fuente, choques);
        var bf = Limites(fuente);
        var cf = NuevaCosa(fuente, Cosa.Tipo.Agua, "Abrir la fuente", "Cerrar la fuente", 2.6f);
        cf.prendidaAlInicio = true;
        var aguaFuente = Hijo(fuente, "water");
        cf.mostrar = aguaFuente ? new[] { aguaFuente.gameObject } : new GameObject[0];
        cf.chorro = new Vector3(c.x, bf.max.y - 0.1f, c.z);
        cf.dirChorro = Vector3.up;
        cf.fuerzaChorro = 3.2f;

        // Bancas mirando a la fuente (en la de la izquierda está la pareja)
        BancaParque(g, choques, c + new Vector3(-3f, 0, 0), 90f, false);
        BancaParque(g, choques, c + new Vector3(3f, 0, 0), -90f);
        ModeloAlto("Parque/picnic_table", c + new Vector3(-3.2f, 0, 8.6f), 0, 0.8f, g);

        // Árboles (con choque sólo en el tronco)
        foreach (var (d, grande) in new[] { (new Vector3(0, 0, -9.2f), true), (new Vector3(-9.2f, 0, 9.2f), true), (new Vector3(9.2f, 0, -9.2f), false),
                                            (new Vector3(9.2f, 0, 9.2f), true), (new Vector3(-9.2f, 0, -9.2f), false), (new Vector3(-9.3f, 0, 3.4f), false), (new Vector3(1.8f, 0, 9.3f), false) })
        {
            ModeloAlto(grande ? "Parque/pp_tree_large" : "Parque/pp_tree", c + d, Random.Range(0, 360), grande ? 5.2f : 4.2f, g);
            Caja("Tronco", c + d + Vector3.up * 1f, new Vector3(0.45f, 2f, 0.45f), foco, choques, true).GetComponent<Renderer>().enabled = false;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f + d.x;
                ModeloAlto(i % 2 == 0 ? "Parque/pp_flower_A" : "Parque/pp_flower_B", c + d + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.2f, a * 50f, 0.18f, g);
            }
            ModeloAlto("Parque/pp_bush", c + d + new Vector3(0.9f, 0, -0.8f), d.z * 20f, 0.55f, g);
        }
        // Flores y pasto alrededor del pasto del centro
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            if (Mathf.Abs(Mathf.Cos(a)) > 0.9f) continue;   // no encima de las bancas
            ModeloAlto(i % 3 == 0 ? "Parque/pp_grass_A" : i % 3 == 1 ? "Parque/pp_flower_A" : "Parque/pp_flower_B", c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.3f, a * 57f, i % 3 == 0 ? 0.3f : 0.2f, g);
        }

        // Faroles del parque (se apagan con E)
        for (int i = 0; i < 6; i++)
        {
            float a = (30f + i * 60f) * Mathf.Deg2Rad;
            var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7.9f;
            var farol = ModeloAlto("Parque/pp_street_lantern", p, 0, 3.2f, g);
            var b = Limites(farol);
            var f = Esfera("Foco", new Vector3(b.center.x, b.max.y - 0.55f, b.center.z), 0.3f, foco, farol.transform, false);
            f.transform.localScale = Vector3.one * 0.24f / farol.transform.lossyScale.x;
            f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cl = NuevaCosa(farol, Cosa.Tipo.Luz, "Prender el farol", "Apagar el farol", 1.1f, new Vector3(p.x, 0, p.z));
            cl.foco = f.GetComponent<Renderer>();
            cl.prendidaAlInicio = true;
            var poste = new GameObject("Choque farol").AddComponent<BoxCollider>();
            poste.transform.SetParent(choques, false);
            poste.transform.position = p + Vector3.up * 1.6f;
            poste.size = new Vector3(0.3f, 3.2f, 0.3f);
        }

        // ---- Juegos ----
        // Columpios: cada asiento se empuja con E
        var columpio = ModeloAlto("Parque/swing_A_large", c + new Vector3(6.5f, 0, -6.2f), 0, 2.6f, g);
        Choque(columpio, choques);
        foreach (var (pieza, dx) in new[] { ("seat_A", 1f), ("seat_B", -1f) })
        {
            var asiento = Hijo(columpio, pieza);
            var hueco = new GameObject("Columpio " + pieza);
            hueco.transform.SetParent(columpio.transform, false);
            var cc = NuevaCosa(hueco, Cosa.Tipo.Columpio, "Empujar el columpio", "", 1.4f, new Vector3(asiento.position.x, 0, c.z - 6.2f + 1.3f));
            cc.pieza = asiento;
            cc.eje = Vector3.right;
        }
        // Resbaladilla
        Choque(ModeloAlto("Parque/slide_A", c + new Vector3(-6.5f, 0, -6.4f), 90, 2.2f, g), choques);
        // Carrusel: con E se le da vuelta
        var carrusel = ModeloAlto("Parque/merry_go_round", c + new Vector3(-6.3f, 0, 6.3f), 0, 1.15f, g);
        var ch = new GameObject("Choque carrusel").AddComponent<CapsuleCollider>();
        ch.transform.SetParent(choques, false);
        ch.transform.position = c + new Vector3(-6.3f, 0.6f, 6.3f);
        ch.radius = 0.85f; ch.height = 1.2f;
        var ccar = NuevaCosa(carrusel, Cosa.Tipo.Carrusel, "Darle vuelta al carrusel", "", 1.9f);
        ccar.pieza = carrusel.transform;
        ccar.eje = Vector3.up;
        // Sube y baja
        var sube = ModeloAlto("Parque/seesaw_large", c + new Vector3(8.8f, 0, 3.2f), 0, 0.6f, g);
        Choque(sube, choques);
        var cs = NuevaCosa(sube, Cosa.Tipo.Balancin, "Mover el sube y baja", "", 1.8f);
        cs.pieza = Hijo(sube, "seat");
        cs.eje = Vector3.right;
        // Caballitos de resorte
        foreach (var (nombre, z) in new[] { ("Parque/spring_horse_A", -0.4f), ("Parque/spring_horse_B", -2.2f) })
        {
            var caballo = ModeloAlto(nombre, c + new Vector3(8.8f, 0, z), -90, 1.1f, g);
            Choque(caballo, choques);
            var cr = NuevaCosa(caballo, Cosa.Tipo.Resorte, "Mecer el caballito", "", 1.2f);
            cr.pieza = Hijo(caballo, "seat");
            cr.eje = Vector3.right;
        }
        // Arenero con su castillo y cubeta
        var arenero = ModeloAlto("Parque/sandbox_round_decorated", c + new Vector3(-8.6f, 0, -1.4f), 0, 0.4f, g);
        Choque(arenero, choques);
        // Palomas en el camino
        for (int i = 0; i < 5; i++)
            ModeloAlto("Parque/pp_bird", c + new Vector3(-1.5f + i * 0.55f, 0.06f, 3.7f + (i % 2) * 0.35f), Random.Range(0, 360), 0.2f, g);
        // Botes de basura
        foreach (var d in new[] { new Vector3(-4.2f, 0, 1.5f), new Vector3(4.2f, 0, -1.5f) })
            Choque(ModeloAlto("Parque/pp_trashcan", c + d, 0, 0.85f, g), choques);

        Fijar(g);
    }
}
