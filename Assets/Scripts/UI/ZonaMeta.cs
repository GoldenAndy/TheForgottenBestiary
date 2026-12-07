using UnityEngine;

public class ZonaMeta : MonoBehaviour
{
    private bool yaTermino = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (yaTermino) return;

        Debug.Log($"Entro al trigger con: {collision.gameObject.name} (Tag: {collision.tag})");

        if (collision.CompareTag("Player"))
        {
            yaTermino = true;
            Debug.Log("Nivel completado! Activando victoria...");

            GestorJuego gestor = FindObjectOfType<GestorJuego>();
            if (gestor != null)
            {
                gestor.ActivarVictoria();
            }
            else
            {
                Debug.LogError("No se encontro el GestorJuego en la escena.");
            }
        }
    }
}