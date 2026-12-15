using UnityEngine;

[DisallowMultipleComponent]
public sealed class FinalDemoTrasAguilas : MonoBehaviour
{
    [SerializeField] private EnemigoVida primeraAguila;
    [SerializeField] private EnemigoVida segundaAguila;
    [SerializeField] private GestorJuego gestorJuego;

    private bool primeraDerrotada;
    private bool segundaDerrotada;
    private bool finalMostrado;

    private void OnEnable()
    {
        if (primeraAguila != null) primeraAguila.OnDerrotado += AlDerrotarPrimera;
        if (segundaAguila != null) segundaAguila.OnDerrotado += AlDerrotarSegunda;
    }

    private void Start()
    {
        primeraDerrotada = primeraAguila != null && primeraAguila.EstaMuerto;
        segundaDerrotada = segundaAguila != null && segundaAguila.EstaMuerto;
    }

    private void OnDisable()
    {
        if (primeraAguila != null) primeraAguila.OnDerrotado -= AlDerrotarPrimera;
        if (segundaAguila != null) segundaAguila.OnDerrotado -= AlDerrotarSegunda;
    }

    private void AlDerrotarPrimera(DamageInfo _) { primeraDerrotada = true; }
    private void AlDerrotarSegunda(DamageInfo _) { segundaDerrotada = true; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerVida>() != null)
            RevisarFinal();
    }

    private void RevisarFinal()
    {
        if (finalMostrado || !primeraDerrotada || !segundaDerrotada) return;
        finalMostrado = true;
        if (gestorJuego != null) gestorJuego.ActivarVictoria();
        else Debug.LogError("El final de la demo no tiene un GestorJuego asignado.", this);
    }
}
