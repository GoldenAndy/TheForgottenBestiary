using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class MurcielagoEco : MonoBehaviour
{
    private Rigidbody2D cuerpo;
    private Vector2 velocidad;
    private float tiempo;
    private bool consumido;

    private void Awake() { cuerpo = GetComponent<Rigidbody2D>(); }

    public void Lanzar(Vector2 nuevaVelocidad)
    {
        velocidad = nuevaVelocidad;
        transform.right = nuevaVelocidad.normalized;
    }

    private void FixedUpdate()
    {
        cuerpo.MovePosition(cuerpo.position + velocidad * Time.fixedDeltaTime);
        tiempo += Time.fixedDeltaTime;
        if (tiempo >= 3f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (consumido) return;
        if (otro.GetComponentInParent<EspadaHitbox>() != null) return;
        var jugador = otro.GetComponentInParent<PlayerVida>();
        if (jugador == null) return;
        consumido = true;
        Vector2 direccion = velocidad.normalized;
        jugador.RecibirDano(new DamageInfo(1, gameObject, otro.ClosestPoint(transform.position), direccion, 4f));
        Destroy(gameObject);
    }
}
