// Cosas del escenario con las que se puede hacer algo con E: abrir el refri, prender una lámpara,
// abrir la fuente o el hidrante, empujar un columpio, girar el carrusel, sentarse en una banca...
// Las pone el constructor de la escena (cada una con su número). El host lleva la cuenta de cuántas
// veces se ha usado cada una (EstadoMundo.cosas) y la manda a todos, así todos ven lo mismo:
//  · Las de prender/apagar (bisagra, luz, agua) quedan "prendidas" cuando la cuenta es non.
//  · Las de empujón (columpio, carrusel, sube y baja, resorte, patito) se mueven cada vez que sube la cuenta.
//  · Los asientos no se mandan: cada quien se sienta solo y su cuerpo ya se ve en los demás.
using System.Collections.Generic;
using UnityEngine;

public class Cosa : MonoBehaviour
{
    public enum Tipo { Bisagra, Luz, Agua, Columpio, Carrusel, Balancin, Resorte, Chillido, Asiento }

    public Tipo tipo;
    public int id = -1;
    public string texto = "Usar";          // lo que dice el letrero (apagado / en reposo)
    public string textoPrendida = "";       // lo que dice cuando está prendida (abierta, encendida...)
    public Vector3 punto;                   // dónde hay que pararse cerca (en el piso)
    public float alcance = 1.5f;
    public string sonido = "";              // "descarga", "papel", "secador", "agua": sonido propio en vez del de siempre

    [Header("Bisagra, columpio, sube y baja, resorte, carrusel")]
    public Transform pieza, pieza2;        // pieza2: otra que se mueve igual (las dos puertas del refri)
    public Vector3 eje = Vector3.up;        // eje local de giro de la pieza
    public float angulo = 100f;             // bisagra: cuánto abre

    [Header("Luz")]
    public Light luz;
    public Renderer foco;
    public Renderer[] focosExtra;           // otros focos que se prenden y apagan junto con el principal
    public bool prendidaAlInicio;           // luz, agua o puerta que empieza prendida/abierta: la primera E la apaga/cierra

    [Header("Agua")]
    public GameObject[] mostrar;            // se ven sólo con el agua abierta (el agua de la fuente)
    public Vector3 chorro;                  // de dónde sale el chorro (mundo)
    public Vector3 dirChorro = Vector3.up;
    public float fuerzaChorro = 3f;

    [Header("Asiento")]
    public Vector3 asiento; public float altoOjos = 1.1f; public Vector3 mirar, pararse;

    public static readonly List<Cosa> Todas = new List<Cosa>();
    public static int Cuantas { get { int n = 0; foreach (var c in Todas) n = Mathf.Max(n, c.id + 1); return n; } }

    static int[] locales = new int[0];       // sin Mundo (pruebas): la cuenta vive aquí
    int visto = int.MinValue;
    float ang, vel;
    Quaternion rot0, rot2;
    Vector3 escala0 = Vector3.one;
    ParticleSystem agua;
    MaterialPropertyBlock mpb;
    Color emision0;
    float luz0;

    public bool EsPulso => tipo == Tipo.Columpio || tipo == Tipo.Carrusel || tipo == Tipo.Balancin || tipo == Tipo.Resorte || tipo == Tipo.Chillido;
    public bool Prendida
    {
        get
        {
            bool non = (Cuenta(id) & 1) == 1;
            return (tipo == Tipo.Luz || tipo == Tipo.Agua || tipo == Tipo.Bisagra) && prendidaAlInicio ? !non : non;
        }
    }
    public string Texto => EsPulso || tipo == Tipo.Asiento || string.IsNullOrEmpty(textoPrendida) || !Prendida ? texto : textoPrendida;

    void Awake()
    {
        Todas.Add(this);
        if (pieza) { rot0 = pieza.localRotation; escala0 = pieza.localScale; }
        if (pieza2) rot2 = pieza2.localRotation;
        if (luz) luz0 = luz.intensity;
        if (foco) { mpb = new MaterialPropertyBlock(); emision0 = foco.sharedMaterial.HasProperty("_EmissionColor") ? foco.sharedMaterial.GetColor("_EmissionColor") : Color.black; }
    }

    void OnDestroy() => Todas.Remove(this);

    static int Cuenta(int id)
    {
        var e = Mundo.I ? Mundo.I.Estado.cosas : null;
        if (e != null && id >= 0 && id < e.Length) return e[id];
        return id >= 0 && id < locales.Length ? locales[id] : 0;
    }

    // Lo pide el jugador: el host suma uno a la cuenta (o aquí mismo si no hay partida)
    public void Pedir()
    {
        if (Mundo.I && Mundo.I.Estado.cosas != null && id < Mundo.I.Estado.cosas.Length) Mundo.I.Accion("cosa " + id);
        else
        {
            if (locales.Length <= id) System.Array.Resize(ref locales, id + 1);
            locales[id]++;
        }
    }

    void Update()
    {
        int v = Cuenta(id);
        if (v != visto)
        {
            bool primera = visto == int.MinValue;
            if (!primera && v > visto && EsPulso) Empujon();
            if (!primera) Sonar();
            visto = v;
        }
        float dt = Time.deltaTime;
        switch (tipo)
        {
            case Tipo.Bisagra:
                ang = Mathf.MoveTowards(ang, Prendida ? angulo : 0f, 220f * dt);
                if (pieza) pieza.localRotation = rot0 * Quaternion.AngleAxis(ang, eje);
                if (pieza2) pieza2.localRotation = rot2 * Quaternion.AngleAxis(ang, eje);
                break;
            case Tipo.Luz:
            {
                bool p = Prendida;
                if (luz) luz.intensity = Mathf.MoveTowards(luz.intensity, p ? luz0 : 0f, luz0 * 6f * dt);
                if (mostrar != null) foreach (var g in mostrar) if (g && g.activeSelf != p) g.SetActive(p);
                if (foco)
                {
                    foco.GetPropertyBlock(mpb);
                    mpb.SetColor("_EmissionColor", p ? emision0 : emision0 * 0.05f);
                    foco.SetPropertyBlock(mpb);
                    if (focosExtra != null) foreach (var fe in focosExtra) if (fe) fe.SetPropertyBlock(mpb);
                }
                break;
            }
            case Tipo.Agua:
            {
                bool p = Prendida;
                if (mostrar != null) foreach (var g in mostrar) if (g && g.activeSelf != p) g.SetActive(p);
                if (p && !agua) agua = CrearChorro();
                if (agua)
                {
                    if (p && !agua.isEmitting) agua.Play();
                    else if (!p && agua.isEmitting) agua.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                break;
            }
            case Tipo.Columpio:
            case Tipo.Balancin:
            case Tipo.Resorte:
            {
                // Péndulo con freno: regresa solo a su lugar
                float k = tipo == Tipo.Columpio ? 9f : tipo == Tipo.Balancin ? 6f : 60f;
                float freno = tipo == Tipo.Columpio ? 0.35f : tipo == Tipo.Balancin ? 1.2f : 4f;
                vel += (-k * ang - freno * vel) * dt;
                ang += vel * dt;
                float tope = tipo == Tipo.Columpio ? 55f : tipo == Tipo.Balancin ? 14f : 18f;
                if (Mathf.Abs(ang) > tope) { ang = Mathf.Sign(ang) * tope; vel *= -0.3f; }
                if (pieza) pieza.localRotation = rot0 * Quaternion.AngleAxis(ang, eje);
                break;
            }
            case Tipo.Carrusel:
                vel = Mathf.MoveTowards(vel, 0f, 30f * dt);
                ang += vel * dt;
                if (pieza) pieza.localRotation = rot0 * Quaternion.AngleAxis(ang, eje);
                break;
            case Tipo.Chillido:
                vel = Mathf.MoveTowards(vel, 0f, 4f * dt);
                if (pieza) pieza.localScale = escala0 * (1f + 0.25f * Mathf.Sin(vel * 30f) * vel);
                break;
        }
    }

    // Decoración (los niños del parque): mueve el juego más cercano solo en esta computadora, sin mandar nada
    public static void PulsoCerca(Vector3 p, float radio)
    {
        Cosa mejor = null; float md = radio * radio;
        foreach (var c in Todas)
        {
            if (!c.EsPulso || c.tipo == Tipo.Chillido) continue;
            float d = (c.Punto - new Vector3(p.x, 0, p.z)).sqrMagnitude;
            var b = c.transform.position; float d2 = (new Vector3(b.x, 0, b.z) - new Vector3(p.x, 0, p.z)).sqrMagnitude;
            d = Mathf.Min(d, d2);
            if (d < md) { md = d; mejor = c; }
        }
        if (mejor) mejor.Empujon();
    }

    void Empujon()
    {
        switch (tipo)
        {
            case Tipo.Columpio: vel += Mathf.Sign(vel == 0 ? 1 : vel) * 75f; break;
            case Tipo.Balancin: vel += (ang > 0 ? -1f : 1f) * 60f; break;
            case Tipo.Resorte: vel += 160f; break;
            case Tipo.Carrusel: vel = Mathf.Min(vel + 140f, 420f); break;
            case Tipo.Chillido: vel = 1f; break;
        }
    }

    // Sonido sólo para quien está cerca
    void Sonar()
    {
        var son = Sonidos.I;
        var yo = Red.I && Red.I.jugador ? Red.I.jugador.transform.position : transform.position;
        if (!son || (yo - Punto).sqrMagnitude > 100f) return;
        switch (sonido)
        {
            case "descarga": Bano.I.SonarDescarga(); return;
            case "secador": Bano.I.SonarSecador(); return;
            case "agua": Bano.I.SonarAgua(); return;
            case "papel": son.Papel(); return;
        }
        switch (tipo)
        {
            case Tipo.Chillido: son.Blip(2.6f); break;
            case Tipo.Luz: son.Blip(1.6f); break;
            case Tipo.Agua: son.Papel(); break;
            default: son.Pop(); break;
        }
    }

    public Vector3 Punto => punto == Vector3.zero ? new Vector3(transform.position.x, 0, transform.position.z) : punto;

    ParticleSystem CrearChorro()
    {
        var go = new GameObject("Chorro");
        go.transform.SetParent(transform, false);
        go.transform.position = chorro == Vector3.zero ? transform.position : chorro;
        go.transform.rotation = Quaternion.LookRotation(dirChorro.normalized);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(fuerzaChorro * 0.8f, fuerzaChorro * 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
        main.startColor = new Color(0.6f, 0.85f, 1f, 0.8f);
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var em = ps.emission;
        em.rateOverTime = 70f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 8f;
        forma.radius = 0.03f;
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.4f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = VidaCocina.MaterialVapor();   // bolitas suaves; el color lo da cada gota
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
}
