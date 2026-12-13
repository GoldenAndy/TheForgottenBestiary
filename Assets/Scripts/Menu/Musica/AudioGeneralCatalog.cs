using UnityEngine;

[CreateAssetMenu(menuName = "The Forgotten Bestiary/Audio general")]
public sealed class AudioGeneralCatalog : ScriptableObject
{
    [Header("Musica")]
    public AudioClip musicaMenu;
    public AudioClip musicaNivel1;
    public AudioClip musicaNivel2;
    public AudioClip musicaJefe;

    [Header("Jugador y combate")]
    public AudioClip espadaAire;
    public AudioClip espadaImpacto;
    public AudioClip jugadorSalto;
    public AudioClip jugadorDano;
    public AudioClip jugadorMuerte;
    public AudioClip enemigoDano;
    public AudioClip enemigoMuerte;

    [Header("Objetos e interfaz")]
    public AudioClip recogerGema;
    public AudioClip recogerCereza;
    public AudioClip abrirBestiario;
    public AudioClip seleccionarMenu;
    public AudioClip victoria;
}
