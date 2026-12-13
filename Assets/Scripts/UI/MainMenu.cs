
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void Jugar()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SonidoSeleccionar();
        BestiaryProgress.BeginNewRun();
        SceneManager.LoadScene("Nivel_1");
    }

    public void Salir()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SonidoSeleccionar();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

