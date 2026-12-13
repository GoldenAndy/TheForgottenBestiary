using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(EnemigoVida), typeof(Collider2D))]
public sealed class MurcielagoUmbrio : MonoBehaviour
{
    private enum Estado { Descenso, Acecho, Aviso, Embestida, Ecos, Recuperacion, Herido, Muerto }
    private enum Patron { Picado, Barrido, Ecos, DoblePicado }

    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Collider2D zonaGolpe;
    [SerializeField] private EnemigoContacto contacto;
    [SerializeField] private MurcielagoEco ecoPrefab;
    [SerializeField] private Sprite[] volar;
    [SerializeField] private Sprite[] atacar;
    [SerializeField] private Sprite[] herido;
    [SerializeField] private Sprite[] morir;

    private Rigidbody2D cuerpo;
    private EnemigoVida vida;
    private LimitesHorizontalesNivel limites;
    private Transform jugador;
    private GameObject barra;
    private RectTransform relleno;
    private Estado estado;
    private Patron patron;
    private Vector2 destino;
    private Vector2 direccionAtaque;
    private Vector2 retroceso;
    private float tiempo;
    private float tiempoAnimacion;
    private int siguientePatron;
    private int cargasPendientes;
    private int oleadas;
    private float alturaLlegada;

    public void IniciarDescenso(float alturaObjetivo)
    {
        alturaLlegada = alturaObjetivo;
        if (AudioManager.Instance != null) AudioManager.Instance.ComenzarMusicaJefe(this);
        Cambiar(Estado.Descenso);
    }

    private bool Enfurecido => vida.VidaActual <= vida.VidaMaxima / 2;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        vida = GetComponent<EnemigoVida>();
        limites = FindObjectOfType<LimitesHorizontalesNivel>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        ActivarGolpe(false);
        CrearBarra();
        ActualizarBarra();
    }

    private void OnEnable()
    {
        if (vida == null) vida = GetComponent<EnemigoVida>();
        vida.OnDanoRecibido += AlRecibirDano;
        vida.OnDerrotado += AlMorir;
    }

    private void OnDisable()
    {
        vida.OnDanoRecibido -= AlRecibirDano;
        vida.OnDerrotado -= AlMorir;
        ActivarGolpe(false);
    }

    private void OnDestroy()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.FinalizarMusicaJefe(this);
        if (barra != null) Destroy(barra);
    }

    private void Update()
    {
        if (jugador == null && estado != Estado.Muerto)
        {
            var encontrado = FindObjectOfType<PlayerMovementTest>();
            if (encontrado != null) jugador = encontrado.transform;
        }

        tiempo += Time.deltaTime;
        tiempoAnimacion += Time.deltaTime;
        switch (estado)
        {
            case Estado.Descenso:
                if (cuerpo.position.y <= alturaLlegada + 0.04f) Cambiar(Estado.Acecho);
                break;
            case Estado.Acecho:
                if (jugador != null && tiempo >= (Enfurecido ? 0.9f : 1.4f)) PrepararPatron();
                break;
            case Estado.Aviso:
                if (tiempo >= (Enfurecido ? 0.52f : 0.75f)) ComenzarAtaque();
                break;
            case Estado.Embestida:
                float duracion = patron == Patron.Barrido ? 0.75f : patron == Patron.DoblePicado ? 0.45f : 0.58f;
                if (tiempo >= duracion)
                {
                    ActivarGolpe(false);
                    if (cargasPendientes > 0)
                    {
                        cargasPendientes--;
                        PrepararSegundoPicado();
                    }
                    else Cambiar(Estado.Recuperacion);
                }
                break;
            case Estado.Ecos:
                if (oleadas < 3 && tiempo >= oleadas * 0.28f)
                {
                    LanzarEcos();
                    oleadas++;
                }
                if (tiempo >= 1.05f) Cambiar(Estado.Recuperacion);
                break;
            case Estado.Recuperacion:
                if (tiempo >= (Enfurecido ? 0.72f : 1.15f)) Cambiar(Estado.Acecho);
                break;
            case Estado.Herido:
                if (tiempo >= 0.55f) Cambiar(Estado.Recuperacion);
                break;
        }
        Animar();
        ActualizarBarra();
    }

    private void FixedUpdate()
    {
        if (estado == Estado.Muerto) return;
        Vector2 actual = cuerpo.position;
        Vector2 nuevo = actual;
        if (estado == Estado.Descenso)
            nuevo = Vector2.MoveTowards(actual, new Vector2(actual.x, alturaLlegada), 1.8f * Time.fixedDeltaTime);
        else if (estado == Estado.Acecho && jugador != null)
        {
            float lado = actual.x < jugador.position.x ? -1f : 1f;
            Vector2 objetivo = (Vector2)jugador.position + new Vector2(lado * 2.8f, 2.4f);
            nuevo = Vector2.MoveTowards(actual, Limitar(objetivo), 3.2f * Time.fixedDeltaTime);
        }
        else if (estado == Estado.Aviso)
            nuevo = Vector2.MoveTowards(actual, Limitar(destino), 7f * Time.fixedDeltaTime);
        else if (estado == Estado.Embestida)
        {
            float rapidez = patron == Patron.Barrido ? 10f : 11f;
            nuevo = Limitar(actual + direccionAtaque * rapidez * (Enfurecido ? 1.18f : 1f) * Time.fixedDeltaTime);
        }
        else if (estado == Estado.Herido && tiempo < 0.24f)
            nuevo = Limitar(actual + retroceso * 3.5f * Time.fixedDeltaTime);
        cuerpo.MovePosition(nuevo);
    }

    private Vector2 Limitar(Vector2 p)
    {
        float minX = limites != null && limites.TieneLimites ? limites.MinX + 1.5f : 4f;
        float maxX = limites != null && limites.TieneLimites ? limites.MaxX - 1.5f : 179f;
        float maxY = jugador != null ? Mathf.Max(7f, jugador.position.y + 4f) : 7f;
        return new Vector2(Mathf.Clamp(p.x, minX, maxX), Mathf.Clamp(p.y, 1.2f, maxY));
    }

    private void PrepararPatron()
    {
        patron = (Patron)(siguientePatron++ % 4);
        cargasPendientes = patron == Patron.DoblePicado ? 1 : 0;
        PrepararAviso();
    }

    private void PrepararSegundoPicado() => PrepararAviso();

    private void PrepararAviso()
    {
        if (jugador == null) { Cambiar(Estado.Recuperacion); return; }
        float lado = cuerpo.position.x < jugador.position.x ? -1f : 1f;
        if (patron == Patron.Barrido)
            destino = (Vector2)jugador.position + new Vector2(lado * 3.4f, 1f);
        else if (patron == Patron.Ecos)
            destino = (Vector2)jugador.position + new Vector2(lado * 3.2f, 2.6f);
        else
            destino = (Vector2)jugador.position + new Vector2(lado * 1.5f, 3f);
        destino = Limitar(destino);
        Cambiar(Estado.Aviso);
    }

    private void ComenzarAtaque()
    {
        if (jugador == null) { Cambiar(Estado.Recuperacion); return; }
        if (patron == Patron.Ecos)
        {
            oleadas = 0;
            Cambiar(Estado.Ecos);
            return;
        }
        Vector2 objetivo = (Vector2)jugador.position + Vector2.up * 0.35f;
        direccionAtaque = patron == Patron.Barrido
            ? new Vector2(Mathf.Sign(objetivo.x - cuerpo.position.x), 0f)
            : (objetivo - cuerpo.position).normalized;
        if (direccionAtaque.sqrMagnitude < 0.01f) direccionAtaque = Vector2.down;
        Cambiar(Estado.Embestida);
        ActivarGolpe(true);
    }

    private void LanzarEcos()
    {
        if (ecoPrefab == null || jugador == null) return;
        Vector2 origen = cuerpo.position;
        Vector2 baseDireccion = ((Vector2)jugador.position + Vector2.up * 0.3f - origen).normalized;
        if (baseDireccion.sqrMagnitude < 0.01f) baseDireccion = Vector2.left;
        for (int i = -1; i <= 1; i++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, i * 19f) * baseDireccion;
            var eco = Instantiate(ecoPrefab, origen + dir * 0.6f, Quaternion.identity);
            eco.Lanzar(dir * (Enfurecido ? 6.2f : 5.2f));
        }
    }

    private void AlRecibirDano(DamageInfo golpe)
    {
        ActualizarBarra();
        if (vida.VidaActual <= 0) return;
        ActivarGolpe(false);
        retroceso = golpe.direccion.sqrMagnitude > 0.01f ? golpe.direccion.normalized : Vector2.up;
        Cambiar(Estado.Herido);
    }

    private void AlMorir(DamageInfo golpe)
    {
        ActivarGolpe(false);
        if (AudioManager.Instance != null) AudioManager.Instance.FinalizarMusicaJefe(this);
        Cambiar(Estado.Muerto);
        GetComponent<Collider2D>().enabled = false;
        cuerpo.simulated = false;
    }

    private void Cambiar(Estado nuevo)
    {
        estado = nuevo;
        tiempo = 0f;
        tiempoAnimacion = 0f;
        if (nuevo != Estado.Embestida) ActivarGolpe(false);
    }

    private void ActivarGolpe(bool activo)
    {
        if (zonaGolpe != null) zonaGolpe.enabled = activo;
        if (contacto != null) contacto.enabled = activo;
    }

    private void Animar()
    {
        if (visual == null) return;
        visual.enabled = estado != Estado.Herido || Mathf.FloorToInt(tiempo / 0.075f) % 2 == 0;
        visual.color = estado == Estado.Descenso ? new Color(0.77f, 0.57f, 1f) :
            estado == Estado.Aviso ? new Color(1f, 0.75f, 0.35f) :
            estado == Estado.Ecos ? new Color(0.73f, 0.55f, 1f) :
            estado == Estado.Herido ? new Color(1f, 0.5f, 0.5f) : Color.white;
        if (jugador != null) visual.flipX = jugador.position.x < transform.position.x;
        Sprite[] cuadros = estado == Estado.Muerto ? morir : estado == Estado.Herido ? herido :
            estado == Estado.Aviso || estado == Estado.Embestida || estado == Estado.Ecos ? atacar : volar;
        if (cuadros == null || cuadros.Length == 0) return;
        int indice = Mathf.FloorToInt(tiempoAnimacion * 12f);
        visual.sprite = cuadros[estado == Estado.Muerto || estado == Estado.Herido ? Mathf.Min(indice, cuadros.Length - 1) : indice % cuadros.Length];
    }

    private void CrearBarra()
    {
        barra = new GameObject("HUD_Murcielago_Umbrio", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = barra.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var scaler = barra.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        var marco = BarraImagen("Marco", barra.transform, new Color(0.77f, 0.58f, 0.35f, 0.98f));
        marco.anchorMin = marco.anchorMax = new Vector2(0.5f, 0f);
        marco.anchoredPosition = new Vector2(0f, 55f);
        marco.sizeDelta = new Vector2(574f, 34f);
        var fondo = BarraImagen("Fondo", marco, new Color(0.45f, 0.43f, 0.47f, 0.96f));
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = new Vector2(4f, 4f);
        fondo.offsetMax = new Vector2(-4f, -4f);
        relleno = BarraImagen("Vida", fondo, Color.black);
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = Vector2.one;
        relleno.offsetMin = relleno.offsetMax = Vector2.zero;
    }

    private static RectTransform BarraImagen(string nombre, Transform padre, Color color)
    {
        var imagen = new GameObject(nombre, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        imagen.transform.SetParent(padre, false);
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen.rectTransform;
    }

    private void ActualizarBarra()
    {
        if (relleno == null || vida == null) return;
        relleno.anchorMax = new Vector2(Mathf.Clamp01((float)vida.VidaActual / vida.VidaMaxima), 1f);
    }
}
