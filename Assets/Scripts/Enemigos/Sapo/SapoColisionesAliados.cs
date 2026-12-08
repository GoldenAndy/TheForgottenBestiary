using System.Collections.Generic;
using UnityEngine;

/// <summary>Frogs never provide physical support to another frog, even across teams.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(-120)]
public sealed class SapoColisionesAliados : MonoBehaviour
{
    private static readonly List<SapoColisionesAliados> activos = new List<SapoColisionesAliados>();
    private Collider2D[] cuerpos;
    private SapoEnemy sapo;
    private float siguienteRevision;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistro() { activos.Clear(); }
    private void Awake()
    {
        sapo = GetComponent<SapoEnemy>();
        var lista = new List<Collider2D>();
        foreach (var c in GetComponentsInChildren<Collider2D>(true))
            if (!c.isTrigger && c.attachedRigidbody == GetComponent<Rigidbody2D>()) lista.Add(c);
        cuerpos = lista.ToArray();
    }
    private void OnEnable() { activos.Add(this); Revisar(); }
    private void OnDisable() { activos.Remove(this); }
    private void FixedUpdate()
    {
        // Unity clears IgnoreCollision when a collider is disabled. Reapply after pooling/toggles.
        if (Time.time < siguienteRevision) return;
        siguienteRevision = Time.time + 0.12f; Revisar();
    }
    private void Revisar()
    {
        foreach (var otro in activos)
        {
            if (otro == null || otro == this) continue;
            foreach (var a in cuerpos) foreach (var b in otro.cuerpos)
                if (a != null && b != null && a.enabled && b.enabled && !Physics2D.GetIgnoreCollision(a,b))
                    Physics2D.IgnoreCollision(a,b,true);
        }
    }
    public static bool AterrizajeLibre(SapoEnemy autor, Vector2 centro, Vector2 tamano, float vuelo)
    {
        foreach (var otro in activos)
        {
            if (otro == null || otro.sapo == null || otro.sapo == autor || !otro.sapo.EstaVivo) continue;
            var b = otro.sapo.Cuerpo.bounds;
            Vector2 destino = otro.sapo.DestinoReservado;
            if (!otro.sapo.TieneReserva) destino = b.center;
            if (Mathf.Abs(centro.y - destino.y) < (tamano.y + b.size.y) * 0.5f + 0.18f &&
                Mathf.Abs(centro.x - destino.x) < (tamano.x + b.size.x) * 0.5f + 0.18f) return false;
        }
        return true;
    }
}
