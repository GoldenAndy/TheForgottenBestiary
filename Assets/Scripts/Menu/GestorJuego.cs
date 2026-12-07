using UnityEngine;
using UnityEngine.SceneManagement;

public class GestorJuego : MonoBehaviour
{
    [SerializeField] private GameObject panelDerrota;
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private GameObject panelPausa;

    private bool estaPausado = false;

    private void Start()
    {
        // Aseguramos que los paneles estén ocultos al empezar
        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelPausa != null) panelPausa.SetActive(false);

        Time.timeScale = 1f; // Asegura que el juego corra a velocidad normal
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (estaPausado)
                ReanudarJuego();
            else
                PausarJuego();
        }
    }

    public void PausarJuego()
    {
        if (panelPausa != null)
        {
            estaPausado = true;
            panelPausa.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    public void ReanudarJuego()
    {
        estaPausado = false;
        if (panelPausa != null) panelPausa.SetActive(false);
        Time.timeScale = 1f;
    }

    public void IrAMenuPrincipal()
    {
        estaPausado = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void ActivarDerrota()
    {
        if (panelDerrota != null)
        {
            panelDerrota.SetActive(true);
            Time.timeScale = 0f; // Pausa el tiempo del juego
        }
    }

    public void ActivarVictoria()
    {
        if (panelVictoria != null)
        {
            panelVictoria.SetActive(true);
            Time.timeScale = 0f; // Pausa el tiempo del juego
        }
    }

    public void ReiniciarJuego()
    {
        Time.timeScale = 1f; // Reactiva el tiempo antes de recargar
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void CargarSiguienteNivel(string nombreEscena)
    {
        Time.timeScale = 1f; // Reactiva el tiempo antes de cambiar de nivel
        SceneManager.LoadScene(nombreEscena);
    }
}