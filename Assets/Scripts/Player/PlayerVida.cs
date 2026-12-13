using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerVida : MonoBehaviour, IDamageable
{
    [Header("Invulnerabilidad")]
    [SerializeField] private float duracionInvulnerabilidad = 2f;
    [SerializeField] private float intervaloParpadeo = 0.1f;

    [Header("Pantalla de Game Over")]
    [Tooltip("Tiempo que se espera después de morir antes de mostrar el Game Over.")]
    [SerializeField] private float tiempoAntesDeGameOver = 2f;

    [Tooltip("Si está activo, carga directamente la escena de Game Over en lugar de usar PanelDerrota.")]
    [SerializeField] private bool forzarEscenaGameOver = false;

    [Tooltip("Nombre de la escena de Game Over si no hay PanelDerrota o si se fuerza la escena.")]
    [SerializeField] private string nombreEscenaGameOver = "MenuPerder";

    [Header("Reacción al daño")]
    [Tooltip("Tiempo durante el cual el jugador no podrá controlar el movimiento.")]
    [SerializeField] private float duracionBloqueoMovimiento = 0.25f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoDano;
    [SerializeField] private AudioClip sonidoMuerte;

    private bool esInvulnerable;
    private bool estaMuerto;

    private SpriteRenderer spriteRenderer;
    private PlayerMovementTest movimiento;
    private PlayerStats playerStats;

    private Coroutine coroutineInvulnerabilidad;

    public bool EsInvulnerable => esInvulnerable;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        movimiento = GetComponent<PlayerMovementTest>();
        playerStats = GetComponent<PlayerStats>();

        if (playerStats == null)
        {
            playerStats = PlayerStats.Instance;
        }

        if (playerStats == null)
        {
            Debug.LogError(
                "No se encontró PlayerStats. El jugador no podrá recibir daño.",
                this
            );
        }
    }

    // =========================================================
    // RECIBIR DAÑO
    // =========================================================

    public void RecibirDano(DamageInfo damageInfo)
    {
        if (estaMuerto)
            return;

        if (esInvulnerable)
            return;

        if (damageInfo.dano <= 0)
            return;

        if (playerStats == null)
            return;

        playerStats.TakeDamage(damageInfo.dano);

        Debug.Log(
            $"{gameObject.name} recibió {damageInfo.dano} de daño. " +
            $"Vida actual: {playerStats.Health}/{playerStats.MaxHealth}"
        );

        // =====================================================
        // MUERTE
        // =====================================================

        if (playerStats.Health <= 0f)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SonidoJugadorMuerte(sonidoMuerte);

            Morir();
            return;
        }

        // =====================================================
        // DAÑO NORMAL
        // =====================================================

        if (AudioManager.Instance != null)
            AudioManager.Instance.SonidoJugadorDano(sonidoDano);

        if (movimiento != null)
        {
            movimiento.RecibirImpacto(
                damageInfo.direccion,
                damageInfo.fuerzaEmpuje,
                duracionBloqueoMovimiento
            );
        }

        if (coroutineInvulnerabilidad != null)
        {
            StopCoroutine(coroutineInvulnerabilidad);
        }

        coroutineInvulnerabilidad = StartCoroutine(ActivarInvulnerabilidad());
    }

    // =========================================================
    // INVULNERABILIDAD
    // =========================================================

    private IEnumerator ActivarInvulnerabilidad()
    {
        esInvulnerable = true;
        float tiempoTranscurrido = 0f;

        while (tiempoTranscurrido < duracionInvulnerabilidad)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempoTranscurrido += intervaloParpadeo;
        }

        spriteRenderer.enabled = true;
        esInvulnerable = false;
        coroutineInvulnerabilidad = null;
    }

    // =========================================================
    // MUERTE
    // =========================================================

    private void Morir()
    {
        if (estaMuerto)
            return;

        estaMuerto = true;
        esInvulnerable = true;

        // =====================================================
        // DETENER PARPADEO
        // =====================================================

        if (coroutineInvulnerabilidad != null)
        {
            StopCoroutine(coroutineInvulnerabilidad);
            coroutineInvulnerabilidad = null;
        }

        spriteRenderer.enabled = true;

        // =====================================================
        // REPRODUCIR ANIMACIÓN DE MUERTE
        // =====================================================

        if (movimiento != null)
        {
            movimiento.ReproducirMuerte();
        }

        Debug.Log("El jugador se quedó sin vida.");

        // =====================================================
        // ESPERAR ANTES DEL GAME OVER
        // =====================================================

        StartCoroutine(MostrarGameOver());
    }

    // =========================================================
    // MOSTRAR GAME OVER
    // =========================================================

    private IEnumerator MostrarGameOver()
    {
        yield return new WaitForSecondsRealtime(tiempoAntesDeGameOver);

        if (!forzarEscenaGameOver)
        {
            GestorJuego gestor = FindFirstObjectByType<GestorJuego>();
            if (gestor != null)
            {
                gestor.ActivarDerrota();
                yield break;
            }
        }

        if (!string.IsNullOrWhiteSpace(nombreEscenaGameOver) &&
            Application.CanStreamedLevelBeLoaded(nombreEscenaGameOver))
        {
            BestiaryProgress.RollbackAfterDeath(SceneManager.GetActiveScene().name);
            Time.timeScale = 1f;
            SceneManager.LoadScene(nombreEscenaGameOver);
        }
        else
        {
            Debug.LogWarning(
                $"No se encontró GestorJuego ni una escena válida llamada '{nombreEscenaGameOver}' en Build Settings.",
                this
            );
        }
    }

    // =========================================================
    // ON DISABLE
    // =========================================================

    private void OnDisable()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
    }
}
