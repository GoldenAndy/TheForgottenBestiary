using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(EnemigoVida), typeof(Collider2D))]
public sealed class SlimeController : MonoBehaviour
{
    private enum Estado { Patrulla, Aviso, Embestida, Recuperacion, Herido, Muerto }

    [Header("Movimiento y ataque")]
    [SerializeField] private float radioPatrulla = 2.2f;
    [SerializeField] private float velocidadPatrulla = 1.1f;
    [SerializeField] private float velocidadPersecucion = 2.1f;
    [SerializeField] private float alcanceDeteccion = 6f;
    [SerializeField] private float alcanceAtaque = 2.2f;
    [SerializeField] private float duracionAviso = 0.55f;
    [SerializeField] private float velocidadEmbestida = 7.5f;
    [SerializeField] private float duracionEmbestida = 0.42f;
    [SerializeField] private float recuperacion = 1.7f;
    [SerializeField] private LayerMask capaSuelo;

    [Header("Respuesta al golpe")]
    [SerializeField] private float velocidadRetroceso = 3.2f;
    [SerializeField] private float velocidadRebote = 4f;
    [SerializeField] private float duracionRetroceso = 0.22f;
    [SerializeField] private float duracionHerida = 0.55f;
    [SerializeField] private float intervaloParpadeo = 0.065f;

    [Header("Animaciones")]
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] quieto;
    [SerializeField] private Sprite[] caminar;
    [SerializeField] private Sprite[] atacar;
    [SerializeField] private Sprite[] herido;
    [SerializeField] private Sprite[] morir;
    [SerializeField] private float cuadrosPorSegundo = 12f;

    private Rigidbody2D cuerpo;
    private EnemigoVida vida;
    private EnemigoContacto contacto;
    private Collider2D colision;
    private Transform jugador;
    private float origenX;
    private float tiempoEstado;
    private float tiempoAnimacion;
    private float proximoAtaque;
    private int direccion = 1;
    private int direccionRetroceso;
    private bool rebotePendiente;
    private Estado estado;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        vida = GetComponent<EnemigoVida>();
        contacto = GetComponentInChildren<EnemigoContacto>(true);
        colision = GetComponent<Collider2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (contacto != null) contacto.enabled = false;
        origenX = transform.position.x;
    }

    private void OnEnable()
    {
        if (vida == null) vida = GetComponent<EnemigoVida>();
        vida.OnDanoRecibido += AlRecibirDano;
        vida.OnDerrotado += AlMorir;
    }

    private void OnDisable()
    {
        if (visual != null) visual.enabled = true;
        if (vida == null) return;
        vida.OnDanoRecibido -= AlRecibirDano;
        vida.OnDerrotado -= AlMorir;
    }

    private void Update()
    {
        tiempoEstado += Time.deltaTime;
        tiempoAnimacion += Time.deltaTime;
        if (jugador == null && estado != Estado.Muerto)
        {
            var encontrado = FindObjectOfType<PlayerMovementTest>();
            if (encontrado != null) jugador = encontrado.transform;
        }
        if (estado == Estado.Aviso && tiempoEstado >= duracionAviso) CambiarEstado(Estado.Embestida);
        else if (estado == Estado.Embestida && tiempoEstado >= duracionEmbestida) CambiarEstado(Estado.Recuperacion);
        else if (estado == Estado.Recuperacion && tiempoEstado >= recuperacion) CambiarEstado(Estado.Patrulla);
        else if (estado == Estado.Herido && tiempoEstado >= duracionHerida) CambiarEstado(Estado.Patrulla);
        Animar();
    }

    private void FixedUpdate()
    {
        if (estado == Estado.Herido)
        {
            float horizontal = tiempoEstado < duracionRetroceso ? direccionRetroceso * velocidadRetroceso : 0f;
            float vertical = rebotePendiente ? velocidadRebote : cuerpo.velocity.y;
            cuerpo.velocity = new Vector2(horizontal, vertical);
            rebotePendiente = false;
            return;
        }
        if (estado == Estado.Muerto || estado == Estado.Aviso || estado == Estado.Recuperacion)
        {
            cuerpo.velocity = new Vector2(0f, cuerpo.velocity.y);
            return;
        }
        if (estado == Estado.Embestida)
        {
            cuerpo.velocity = new Vector2(HaySueloDelante(direccion) ? direccion * velocidadEmbestida : 0f, cuerpo.velocity.y);
            return;
        }

        float distancia = jugador == null ? float.MaxValue : Mathf.Abs(jugador.position.x - transform.position.x);
        bool perseguir = distancia <= alcanceDeteccion && Mathf.Abs(jugador.position.y - transform.position.y) < 2.5f;
        if (perseguir)
        {
            direccion = jugador.position.x >= transform.position.x ? 1 : -1;
            if (distancia <= alcanceAtaque && Time.time >= proximoAtaque && EstaEnSuelo())
            {
                CambiarEstado(Estado.Aviso);
                cuerpo.velocity = new Vector2(0f, cuerpo.velocity.y);
                return;
            }
        }
        else if (Mathf.Abs(transform.position.x - origenX) >= radioPatrulla)
            direccion = transform.position.x > origenX ? -1 : 1;

        if (!HaySueloDelante(direccion)) direccion *= -1;
        float rapidez = perseguir ? velocidadPersecucion : velocidadPatrulla;
        cuerpo.velocity = new Vector2(direccion * rapidez, cuerpo.velocity.y);
        if (visual != null) visual.flipX = direccion < 0;
        if (contacto != null) contacto.transform.localPosition = new Vector3(direccion * 0.43f, 0f, 0f);
    }

    private bool EstaEnSuelo()
    {
        return Physics2D.Raycast((Vector2)transform.position + Vector2.down * 0.27f, Vector2.down, 0.2f, capaSuelo);
    }

    private bool HaySueloDelante(int sentido)
    {
        Vector2 punto = (Vector2)transform.position + new Vector2(sentido * 0.85f, 0.2f);
        return Physics2D.Raycast(punto, Vector2.down, 0.75f, capaSuelo);
    }

    private void AlRecibirDano(DamageInfo golpe)
    {
        if (vida.VidaActual <= 0) return;
        float sentido = golpe.direccion.x;
        if (Mathf.Abs(sentido) < 0.01f && golpe.atacante != null)
            sentido = transform.position.x - golpe.atacante.transform.position.x;
        direccionRetroceso = Mathf.Abs(sentido) < 0.01f ? -direccion : (sentido > 0f ? 1 : -1);
        rebotePendiente = true;
        proximoAtaque = Mathf.Max(proximoAtaque, Time.time + 1.25f);
        CambiarEstado(Estado.Herido);
    }

    private void AlMorir(DamageInfo golpe)
    {
        CambiarEstado(Estado.Muerto);
        if (contacto != null) contacto.enabled = false;
        colision.enabled = false;
        cuerpo.simulated = false;
    }

    private void CambiarEstado(Estado nuevo)
    {
        estado = nuevo;
        tiempoEstado = 0f;
        tiempoAnimacion = 0f;
        if (nuevo == Estado.Embestida) proximoAtaque = Time.time + duracionEmbestida + recuperacion + 0.5f;
        if (contacto != null)
        {
            contacto.transform.localPosition = new Vector3(direccion * 0.43f, 0f, 0f);
            contacto.enabled = nuevo == Estado.Embestida;
        }
        if (visual != null) visual.flipX = direccion < 0;
    }

    private void Animar()
    {
        if (visual == null) return;
        visual.enabled = estado != Estado.Herido || Mathf.FloorToInt(tiempoEstado / Mathf.Max(0.01f, intervaloParpadeo)) % 2 == 0;
        visual.color = estado == Estado.Herido ? new Color(1f, 0.5f, 0.5f) : Color.white;
        Sprite[] cuadros;
        switch (estado)
        {
            case Estado.Aviso:
            case Estado.Embestida: cuadros = atacar; break;
            case Estado.Herido: cuadros = herido; break;
            case Estado.Muerto: cuadros = morir; break;
            case Estado.Patrulla: cuadros = Mathf.Abs(cuerpo.velocity.x) > 0.1f ? caminar : quieto; break;
            default: cuadros = quieto; break;
        }
        if (cuadros == null || cuadros.Length == 0) return;
        int indice = Mathf.FloorToInt(tiempoAnimacion * cuadrosPorSegundo);
        if (estado == Estado.Muerto || estado == Estado.Herido) indice = Mathf.Min(indice, cuadros.Length - 1);
        else indice %= cuadros.Length;
        visual.sprite = cuadros[indice];
    }
}
