using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SapoSensorSuelo))]
public class SapoAnimacion : MonoBehaviour
{
    // =========================================================
    // UMBRALES
    // =========================================================

    [Header("Umbrales")]

    [Tooltip(
        "Velocidad vertical mínima para considerar " +
        "que el sapo está subiendo."
    )]
    [SerializeField]
    private float velocidadMinimaSubida = 0.15f;

    [Tooltip(
        "Velocidad vertical máxima negativa para considerar " +
        "que el sapo está cayendo."
    )]
    [SerializeField]
    private float velocidadMinimaCaida = -0.15f;

    // =========================================================
    // COMPONENTES
    // =========================================================

    private Rigidbody2D rb;
    private Animator animator;
    private SapoSensorSuelo sensorSuelo;
    private SapoEnemy sapo;
    private bool apoyadoAntes;

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        sapo = GetComponent<SapoEnemy>();
        rb =
            GetComponent<Rigidbody2D>();

        animator =
            GetComponent<Animator>();

        sensorSuelo =
            GetComponent<SapoSensorSuelo>();
    }

    private void Update()
    {
        bool apoyado = sapo != null && sapo.ApoyadoEnTorre;
        // Controlled support can stop a hop before the controller sees its descending frame.
        // Use the existing idle clip so the formation never gets stuck in its jump pose.
        if (apoyado && !apoyadoAntes) animator.CrossFade("Sapo_Idle", 0.06f);
        apoyadoAntes = apoyado;
        bool enSuelo =
            sensorSuelo.EnSuelo || apoyado;

        float velocidadVertical =
            rb.velocity.y;

        // =====================================================
        // ESTABILIZAR VELOCIDAD VERTICAL
        // =====================================================

        /*
         * Cuando está apoyado en el suelo pueden existir
         * pequeñas velocidades producidas por la física.
         *
         * Para el Animator esas velocidades deben ser cero.
         */
        if (enSuelo)
        {
            velocidadVertical = 0f;
        }
        else
        {
            /*
             * Si está en el aire pero la velocidad se encuentra
             * entre los dos umbrales, está aproximadamente
             * en el punto más alto del salto.
             *
             * Lo convertimos en cero para impedir cambios
             * rápidos entre Jump y Fall.
             */
            bool zonaNeutra =
                velocidadVertical <=
                    velocidadMinimaSubida &&
                velocidadVertical >=
                    velocidadMinimaCaida;

            if (zonaNeutra)
            {
                velocidadVertical = 0f;
            }
        }

        // =====================================================
        // ACTUALIZAR ANIMATOR
        // =====================================================

        animator.SetBool(
            "IsGrounded",
            enSuelo
        );

        animator.SetFloat(
            "VerticalSpeed",
            velocidadVertical
        );
    }
}
