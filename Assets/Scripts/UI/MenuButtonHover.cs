using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Button button;
    private Vector3 originalScale;
    private bool hovered;

    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        // Some menu buttons tint a transparent Image while their visible art is a child.
        if (button.targetGraphic == null || button.targetGraphic.color.a < 0.05f)
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image.color.a < 0.05f || image.GetComponentInParent<Button>() != button)
                    continue;
                button.targetGraphic = image;
                break;
            }
        }

        if (button.targetGraphic == null) return;

        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.88f, 0.62f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.82f, 0.68f, 0.44f, 1f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.IsInteractable()) hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    private void Update()
    {
        var target = originalScale * (hovered ? 1.06f : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * 14f);
    }

    private void OnDisable()
    {
        hovered = false;
        transform.localScale = originalScale;
    }
}

public static class MenuButtonHoverBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= AddHoverToSceneButtons;
        SceneManager.sceneLoaded += AddHoverToSceneButtons;
    }

    private static void AddHoverToSceneButtons(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<MenuButtonHover>() == null)
                    button.gameObject.AddComponent<MenuButtonHover>();
            }
        }
    }
}
