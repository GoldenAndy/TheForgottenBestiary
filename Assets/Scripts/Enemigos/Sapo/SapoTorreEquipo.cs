using System.Collections.Generic;
using UnityEngine;

/// <summary>A cancellable, five-member formation. Travel is ballistic; support is explicit.</summary>
public sealed class SapoTorreEquipo
{
    public enum Etapa { Inactiva, Retirada, Montaje, Anticipacion }
    private sealed class Plaza
    {
        public SapoEnemy sapo;
        public Rigidbody2D rb;
        public Vector2 destino;
        public bool viajando, colocado;
        public float salida;
    }
    private readonly List<Plaza> plazas = new List<Plaza>();
    private Transform jugador;
    private float inicio, desdeEtapa, sueloY, centroX, siguienteMontaje;
    private int montados;
    public Etapa Fase { get; private set; }
    public bool Activa => Fase != Etapa.Inactiva;
    public bool Anticipando => Fase == Etapa.Anticipacion;
    public int Lanzamientos { get; private set; }
    public int Cancelaciones { get; private set; }

    public bool IntentarIniciar(IList<SapoEnemy> miembros, Transform objetivo)
    {
        if (Activa || miembros.Count != 5 || objetivo == null) return false;
        float promedio = 0f;
        foreach (var s in miembros)
        {
            if (s == null || !s.EstaVivo || s.EnTorre || !s.EnSuelo ||
                s.EstadoActual == SapoEnemy.EstadoSapo.Herido || s.AtaqueEnCurso || s.Gravedad <= 0.1f) return false;
            promedio += s.transform.position.x / 5f;
        }
        float lado = Mathf.Sign(promedio - objetivo.position.x);
        if (Mathf.Abs(promedio - objetivo.position.x) < 0.4f) lado = Random.value < 0.5f ? -1f : 1f;
        centroX = objetivo.position.x + lado * Mathf.Clamp(Mathf.Abs(promedio - objetivo.position.x) + 1.3f, 3.5f, 4.8f);
        var primero = miembros[0];
        var piso = Physics2D.Raycast(new Vector2(centroX, primero.Cuerpo.bounds.min.y + 0.7f), Vector2.down, 1.4f, primero.Suelo);
        if (piso.collider == null || piso.collider.isTrigger || piso.normal.y < 0.9f) return false;
        sueloY = piso.point.y;
        if (Mathf.Abs(objetivo.position.y - sueloY) > 1.8f) return false;
        // All staging pads and the whole column must fit on flat, unobstructed terrain.
        float altura = 0f;
        foreach (var s in miembros) altura += s.Cuerpo.bounds.size.y + 0.035f;
        var filtro = new ContactFilter2D(); filtro.SetLayerMask(primero.Suelo); filtro.useTriggers = false;
        var encontrados = new Collider2D[8];
        if (Physics2D.OverlapBox(new Vector2(centroX, sueloY + altura * 0.5f + 0.08f),
                new Vector2(4.3f, altura), 0f, filtro, encontrados) > 0) return false;
        for (int i = -2; i <= 2; i++)
        {
            var p = Physics2D.Raycast(new Vector2(centroX + i * 0.82f, sueloY + 0.4f), Vector2.down, 0.8f, primero.Suelo);
            if (p.collider == null || p.collider.isTrigger || Mathf.Abs(p.point.y - sueloY) > 0.08f) return false;
        }
        plazas.Clear(); jugador = objetivo;
        foreach (var s in miembros) plazas.Add(new Plaza { sapo = s, rb = s.GetComponent<Rigidbody2D>() });
        for (int i = plazas.Count - 1; i > 0; i--)
        { int j = Random.Range(0, i + 1); var p = plazas[i]; plazas[i] = plazas[j]; plazas[j] = p; }
        var impulsos = new Vector2[5];
        var posiciones = new List<Plaza>(plazas);
        posiciones.Sort((a,b)=>a.rb.position.x.CompareTo(b.rb.position.x));
        for (int i = 0; i < 5; i++)
        {
            var p = plazas[i];
            int puesto = posiciones.IndexOf(p);
            p.destino = PosicionCuerpo(p, centroX + (puesto - 2) * 0.82f, sueloY);
            if (!CalcularArco(p, p.destino, 2.5f, out impulsos[i])) { plazas.Clear(); return false; }
        }
        Fase = Etapa.Retirada; inicio = desdeEtapa = Time.time; montados = 0;
        for (int i = 0; i < 5; i++)
        {
            plazas[i].sapo.TomarControlTorre(this);
            Saltar(plazas[i], impulsos[i]);
        }
        return true;
    }
    private static Vector2 PosicionCuerpo(Plaza p, float x, float piesY)
    {
        Bounds b = p.sapo.Cuerpo.bounds;
        Vector2 desfase = (Vector2)b.center - p.rb.position;
        return new Vector2(x - desfase.x, piesY + b.extents.y - desfase.y);
    }
    private static bool CalcularArco(Plaza p, Vector2 destino, float alturaExtra, out Vector2 impulso)
    {
        impulso = Vector2.zero;
        float g = p.sapo.Gravedad;
        if (g < 0.1f) return false;
        float dy = destino.y - p.rb.position.y;
        float vy = Mathf.Sqrt(2f * g * (Mathf.Max(0f, dy) + alturaExtra));
        if (vy > p.sapo.SaltoMaximoVertical + 0.01f) return false;
        float t = (vy + Mathf.Sqrt(vy * vy - 2f * g * dy)) / g;
        float vx = (destino.x - p.rb.position.x) / t;
        if (Mathf.Abs(vx) > p.sapo.SaltoMaximoHorizontal) return false;
        var b = p.sapo.Cuerpo.bounds;
        Vector2 anterior = b.center;
        for (int i = 1; i <= 12; i++)
        {
            float dt = t * i / 13f;
            Vector2 siguiente = (Vector2)b.center + new Vector2(vx * dt, vy * dt - 0.5f * g * dt * dt);
            var tramo = siguiente - anterior;
            var hit = Physics2D.BoxCast(anterior, (Vector2)b.size * 0.82f, 0f, tramo.normalized, tramo.magnitude, p.sapo.Suelo);
            if (hit.collider != null && !hit.collider.isTrigger) return false;
            anterior = siguiente;
        }
        impulso = new Vector2(vx, vy); return true;
    }
    private static void Saltar(Plaza p, Vector2 impulso)
    {
        p.viajando = true; p.colocado = false; p.salida = Time.time;
        p.sapo.SaltarEnTorre(impulso);
    }
    public void Tick()
    {
        if (!Activa) return;
        if (jugador == null || Time.time - inicio > 12f || Mathf.Abs(jugador.position.x - centroX) > 11f)
        { Cancelar(); return; }
        foreach (var p in plazas)
        {
            if (p.sapo == null || !p.sapo.EstaVivo || !p.sapo.isActiveAndEnabled ||
                !p.sapo.GetComponent<SapoCoordinacionGrupo>().isActiveAndEnabled || !p.rb.simulated)
            { Cancelar(); return; }
            if (p.viajando)
            {
                float proximaY = p.rb.position.y + p.rb.velocity.y * Time.fixedDeltaTime;
                if (Time.time - p.salida > 0.12f && p.rb.velocity.y <= 0f &&
                    proximaY <= p.destino.y + 0.025f && Mathf.Abs(p.rb.position.x - p.destino.x) < 0.16f)
                {
                    p.sapo.ApoyarEnTorre(p.destino); p.viajando = false; p.colocado = true;
                }
                else if (Time.time - p.salida > 2.5f || p.rb.position.y < sueloY - 0.5f)
                { Cancelar(); return; }
            }
            // A push/displacement breaks the controlled support rather than leaving floating frogs.
            else if (p.colocado && Vector2.Distance(p.rb.position, p.destino) > 0.22f)
            { Cancelar(); return; }
        }
        if (Fase == Etapa.Retirada)
        {
            foreach (var p in plazas) if (!p.colocado) return;
            if (Time.time - desdeEtapa < 1.3f) return;
            Fase = Etapa.Montaje; siguienteMontaje = Time.time + 0.25f;
        }
        if (Fase == Etapa.Montaje)
        {
            if (montados > 0 && !plazas[montados - 1].colocado) return;
            if (montados == 5) { Fase = Etapa.Anticipacion; desdeEtapa = Time.time; return; }
            if (Time.time < siguienteMontaje) return;
            float pies = sueloY;
            for (int i = 0; i < montados; i++) pies += plazas[i].sapo.Cuerpo.bounds.size.y + 0.025f;
            var p = plazas[montados]; p.destino = PosicionCuerpo(p, centroX, pies);
            // Supported members have gravity temporarily off; restore it for the actual hop.
            p.sapo.SaltarEnTorre(Vector2.zero);
            Vector2 impulso;
            if (!CalcularArco(p, p.destino, montados == 0 ? 0.25f : 0.32f, out impulso)) { Cancelar(); return; }
            Saltar(p, impulso); montados++; siguienteMontaje = Time.time + 0.2f;
        }
        else if (Fase == Etapa.Anticipacion && Time.time - desdeEtapa >= 0.85f) LanzarTodos();
    }
    private void LanzarTodos()
    {
        var impulsos = new Vector2[5];
        for (int i = 0; i < 5; i++)
        {
            var p = plazas[i]; p.sapo.SaltarEnTorre(Vector2.zero);
            float x = jugador.position.x + (i - 2) * 0.85f;
            var piso = Physics2D.Raycast(new Vector2(x, sueloY + 1f), Vector2.down, 2.2f, p.sapo.Suelo);
            if (piso.collider == null || piso.collider.isTrigger || piso.normal.y < 0.7f) { Cancelar(); return; }
            var destino = PosicionCuerpo(p, x, piso.point.y);
            p.sapo.ReservarDestinoTorre(new Vector2(x, piso.point.y + p.sapo.Cuerpo.bounds.extents.y));
            if (!CalcularArco(p, destino, 2.6f, out impulsos[i])) { Cancelar(); return; }
        }
        Fase = Etapa.Inactiva; Lanzamientos++;
        for (int i = 0; i < 5; i++) plazas[i].sapo.LiberarTorre(true, impulsos[i]);
        plazas.Clear();
    }
    public void Cancelar()
    {
        if (!Activa) return;
        Fase = Etapa.Inactiva; Cancelaciones++;
        foreach (var p in plazas) if (p.sapo != null) p.sapo.LiberarTorre(false, Vector2.zero);
        plazas.Clear();
    }
}
