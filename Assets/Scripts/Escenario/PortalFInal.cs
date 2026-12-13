using UnityEngine;
using UnityEngine.SceneManagement;

public class PortalFinal : MonoBehaviour
{
    public string nombreEscena;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (SceneManager.GetActiveScene().name == "Nivel_1" && nombreEscena == "Nivel_2")
                BestiaryProgress.CommitLevel1();
            SceneManager.LoadScene(nombreEscena);
        }
    }
}
