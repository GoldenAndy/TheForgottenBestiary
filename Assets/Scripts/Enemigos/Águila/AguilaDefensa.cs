using UnityEngine;

/// <summary>Each connected sword swing deals damage; EspadaHitbox deduplicates it.</summary>
[RequireComponent(typeof(AguilaEnemy)), RequireComponent(typeof(EnemigoVida))]
public class AguilaDefensa : MonoBehaviour, IFiltroDanoRecibido
{
    private AguilaEnemy aguila;
    private EnemigoVida vida;
    private void Awake() { aguila = GetComponent<AguilaEnemy>(); vida = GetComponent<EnemigoVida>(); }
    private void OnEnable() { vida.OnDanoRecibido += ManejarDanoReal; }
    private void OnDisable() { if (vida != null) vida.OnDanoRecibido -= ManejarDanoReal; }
    public bool PuedeRecibirDano(DamageInfo dano)
    {
        return aguila != null && aguila.EstaViva && dano.dano > 0;
    }
    private void ManejarDanoReal(DamageInfo dano) { aguila.RegistrarGolpeRecibido(dano); }
}
