using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Nivel2YDerrotaBuilder
{
    private const string Base = "Assets/Recursos Externos/Material de SunnyLand/Environment/props/";
    private const string UiBase = "Assets/Recursos Externos/Pixel Adventure BookUI_Fantasy RPG Kit_v1.1/UI/";
    private const string Nivel1 = "Assets/Scenes/Nivel_1.unity";
    private const string Nivel2 = "Assets/Scenes/Nivel_2.unity";
    private const float EscalaHorizontalPlataforma = 0.85f;
    private const float EscalaVerticalPlataforma = 0.36f;
    private const float AlturaMaximaPlataforma = 3.5f;

    [MenuItem("Tools/The Forgotten Bestiary/Decorar nivel 2 y renovar derrota")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Ejecuta esta herramienta fuera de Play Mode.");
        EditarEscena(Nivel1, false);
        EditarEscena(Nivel2, true);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 2 decorado y pantallas de derrota renovadas en ambos niveles.");
    }

    [MenuItem("Tools/The Forgotten Bestiary/Afinar plataformas del nivel 2")]
    public static void AfinarPlataformasNivel2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Ajusta las plataformas fuera de Play Mode.");
        Scene scene = SceneManager.GetSceneByPath(Nivel2);
        bool abiertaAqui = !scene.isLoaded;
        if (abiertaAqui) scene = EditorSceneManager.OpenScene(Nivel2, OpenSceneMode.Additive);
        try
        {
            var escenario = Buscar(scene, "Escenario_Bosque_Umbrio");
            if (escenario == null) throw new InvalidOperationException("Falta el escenario del nivel 2.");
            int ajustadas = 0;
            foreach (var plataforma in escenario.GetComponentsInChildren<PlatformEffector2D>(true))
            {
                if (!plataforma.name.StartsWith("Plataforma_", StringComparison.Ordinal)) continue;
                var cuerpo = plataforma.GetComponent<BoxCollider2D>();
                if (cuerpo == null) continue;
                Transform t = plataforma.transform;
                float alturaAnterior = t.localScale.y;
                if (alturaAnterior <= 4f) continue; // Ya ajustada.
                float alturaNueva = Mathf.Min(AlturaMaximaPlataforma, alturaAnterior * EscalaVerticalPlataforma);
                float superficieLocal = cuerpo.offset.y + cuerpo.size.y * 0.5f;
                t.position += Vector3.up * ((alturaAnterior - alturaNueva) * superficieLocal);
                t.localScale = new Vector3(t.localScale.x * EscalaHorizontalPlataforma, alturaNueva, 1f);
                ajustadas++;
            }
            if (ajustadas > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("Plataformas afinadas en Nivel_2: " + ajustadas + ".");
        }
        finally
        {
            if (abiertaAqui) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void EditarEscena(string path, bool decorar)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool abiertaAqui = !scene.isLoaded;
        if (abiertaAqui) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            RenovarDerrota(scene);
            if (decorar) DecorarNivel2(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (abiertaAqui) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Transform Buscar(Scene scene, string nombre) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == nombre);

    private static void RenovarDerrota(Scene scene)
    {
        Transform panel = Buscar(scene, "PanelDerrota");
        if (panel == null) throw new InvalidOperationException("Falta PanelDerrota en " + scene.name);
        Transform anterior = Buscar(scene, "CanvasDerrota");
        if (anterior == null)
        {
            var raiz = new GameObject("CanvasDerrota", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(raiz, scene);
            anterior = raiz.transform;
        }
        var canvas = anterior.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 700;
        var scaler = anterior.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        panel.SetParent(anterior, false);
        var fondo = (RectTransform)panel;
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = fondo.offsetMax = Vector2.zero;
        fondo.localScale = Vector3.one;
        var fondoImagen = panel.GetComponent<Image>();
        fondoImagen.sprite = null;
        fondoImagen.type = Image.Type.Simple;
        fondoImagen.color = new Color(0.035f, 0.025f, 0.075f, 0.88f);
        fondoImagen.raycastTarget = true;

        var cuadro = panel.Find("CuadroMuerte");
        var panelImagen = cuadro.GetComponent<Image>();
        panelImagen.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiBase + "Panels/UI_Pane_Popup.png");
        panelImagen.type = Image.Type.Simple;
        panelImagen.color = Color.white;
        var rect = (RectTransform)cuadro;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(700f, 460f);
        rect.localScale = Vector3.one;

        var tituloObjeto = panel.Find("Murte") ?? cuadro.Find("Murte");
        tituloObjeto.SetParent(cuadro, false);
        var titulo = tituloObjeto.GetComponent<TextMeshProUGUI>();
        ConfigurarTexto(titulo, "HAS MUERTO", new Vector2(0f, 178f), new Vector2(560f, 66f),
            44f, new Color(1f, 0.9f, 0.64f));
        titulo.fontStyle = FontStyles.Bold;

        var subtitulo = cuadro.Find("MensajeDerrota");
        if (subtitulo == null)
        {
            subtitulo = new GameObject("MensajeDerrota", typeof(RectTransform), typeof(TextMeshProUGUI)).transform;
            subtitulo.SetParent(cuadro, false);
        }
        var mensaje = subtitulo.GetComponent<TextMeshProUGUI>();
        mensaje.font = titulo.font;
        ConfigurarTexto(mensaje, "La aventura aún no termina.\n¡Vuelve a intentarlo!", new Vector2(0f, 18f),
            new Vector2(570f, 130f), 29f, new Color(0.32f, 0.14f, 0.19f));
        mensaje.fontStyle = FontStyles.Normal;

        var reiniciar = panel.Find("BotonReiniciar") ?? cuadro.Find("BotonReiniciar");
        var menu = panel.Find("BotonMN") ?? cuadro.Find("BotonMN");
        reiniciar.SetParent(cuadro, false);
        menu.SetParent(cuadro, false);
        ConfigurarBoton(reiniciar, "Reintentar", new Vector2(-137f, -163f));
        ConfigurarBoton(menu, "Menú principal", new Vector2(137f, -163f));
    }

    private static void ConfigurarTexto(TextMeshProUGUI texto, string contenido, Vector2 posicion,
        Vector2 tamano, float fuente, Color color)
    {
        texto.text = contenido;
        texto.fontSize = fuente;
        texto.enableAutoSizing = false;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = color;
        texto.raycastTarget = false;
        var rect = texto.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        rect.localScale = Vector3.one;
    }

    private static void ConfigurarBoton(Transform boton, string etiqueta, Vector2 posicion)
    {
        var rect = (RectTransform)boton;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(245f, 68f);
        rect.localScale = Vector3.one;
        var imagen = boton.GetComponent<Image>();
        imagen.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiBase + "Buttons/UI_Common_Btn.png");
        imagen.type = Image.Type.Simple;
        imagen.color = Color.white;
        var texto = boton.GetComponentInChildren<TextMeshProUGUI>(true);
        ConfigurarTexto(texto, etiqueta, Vector2.zero, Vector2.zero, 25f, new Color(1f, 0.94f, 0.75f));
        texto.fontStyle = FontStyles.Bold;
        texto.rectTransform.anchorMin = Vector2.zero;
        texto.rectTransform.anchorMax = Vector2.one;
        texto.rectTransform.offsetMin = texto.rectTransform.offsetMax = Vector2.zero;
    }

    private static void DecorarNivel2(Scene scene)
    {
        Transform viejo = Buscar(scene, "Escenario_Bosque_Umbrio");
        if (viejo != null) UnityEngine.Object.DestroyImmediate(viejo.gameObject);
        var raiz = new GameObject("Escenario_Bosque_Umbrio");
        SceneManager.MoveGameObjectToScene(raiz, scene);
        var decoracion = Grupo(raiz.transform, "Decoracion_Bosque");
        var plataformas = Grupo(raiz.transform, "Rutas_Elevadas");
        var secretos = Grupo(raiz.transform, "Secretos");
        var recompensas = Grupo(raiz.transform, "Gemas_y_Cerezas");

        // El sendero principal sigue el suelo; los ramales dan acceso a los enemigos y tesoros.
        Bosque(decoracion, 14f, 48f, 1);
        Bosque(decoracion, 51f, 83f, 2);
        Bosque(decoracion, 86f, 115f, 3);
        Bosque(decoracion, 118f, 148f, 4);
        Bosque(decoracion, 151f, 179f, 5);

        Plataforma(plataformas, 27f, 1.3f, 9f);
        Plataforma(plataformas, 31f, 2.6f, 9f);
        Plataforma(plataformas, 36f, 3.8f, 11f);
        Plataforma(plataformas, 59f, 1.4f, 9f);
        Plataforma(plataformas, 63f, 2.7f, 10f);
        Plataforma(plataformas, 69f, 3.6f, 11f);
        Plataforma(plataformas, 88f, 1.3f, 9f);
        Plataforma(plataformas, 92f, 2.7f, 10f);
        Plataforma(plataformas, 97f, 4.0f, 10f);
        Plataforma(secretos, 102f, 5.2f, 12f);
        Plataforma(plataformas, 124f, 1.3f, 9f);
        Plataforma(plataformas, 129f, 2.6f, 10f);
        Plataforma(plataformas, 135f, 3.7f, 10f);
        Plataforma(plataformas, 152f, 1.3f, 9f);
        Plataforma(plataformas, 157f, 2.6f, 10f);
        Plataforma(secretos, 162f, 4.0f, 12f);

        // Tres gemas coinciden con ContadorGemas. Los dos últimos ramales son opcionales.
        Recompensa(recompensas, "Gema_01_Copa", "Assets/Prefabs/Coleccionables/Gema.prefab", 36f, 5.5f, 4f);
        Recompensa(secretos, "Gema_02_Casa_Secreta", "Assets/Prefabs/Coleccionables/Gema.prefab", 102f, 6.9f, 4f);
        Recompensa(secretos, "Gema_03_Nido_Secreto", "Assets/Prefabs/Coleccionables/Gema.prefab", 162f, 5.6f, 4f);
        Recompensa(recompensas, "Cereza_01_Sendero", "Assets/Prefabs/Coleccionables/Cereza.prefab", 46f, 0.9f, 3.2f);
        Recompensa(recompensas, "Cereza_02_Ruinas", "Assets/Prefabs/Coleccionables/Cereza.prefab", 69f, 5.2f, 3.2f);
        Recompensa(secretos, "Cereza_03_Casa_Secreta", "Assets/Prefabs/Coleccionables/Cereza.prefab", 104f, 6.9f, 3.2f);
        Recompensa(recompensas, "Cereza_04_Risco", "Assets/Prefabs/Coleccionables/Cereza.prefab", 136f, 5.3f, 3.2f);
        Recompensa(recompensas, "Cereza_05_Final", "Assets/Prefabs/Coleccionables/Cereza.prefab", 174f, 0.9f, 3.2f);

        Decorar(secretos, "Casa_entre_las_copas", "tree-house", 107f, 2.2f, 5.1f, 1);
        Decorar(secretos, "Marca_del_secreto", "sign", 89f, 0.65f, 5f, 2);
        Decorar(secretos, "Nido_de_calaveras", "skulls", 163f, 4.75f, 8f, 4);
        Decorar(secretos, "Marca_del_nido", "sign", 151f, 0.65f, 5f, 2);

        // Una paleta nocturna distingue este bosque del primer nivel.
        var montanas = Buscar(scene, "Mountains 1");
        if (montanas != null)
            foreach (var r in montanas.GetComponentsInChildren<SpriteRenderer>(true))
                r.color = r.name == "Sky" ? new Color(0.43f, 0.52f, 0.78f) :
                    r.name == "Mountains 4" ? new Color(0.53f, 0.48f, 0.69f) :
                    new Color(0.62f, 0.53f, 0.75f);
        var back = Buscar(scene, "back");
        if (back != null && back.GetComponent<SpriteRenderer>() != null)
            back.GetComponent<SpriteRenderer>().color = new Color(0.48f, 0.46f, 0.68f);
    }

    private static Transform Grupo(Transform padre, string nombre)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        return go.transform;
    }

    private static void Bosque(Transform padre, float inicio, float fin, int sector)
    {
        for (float x = inicio; x <= fin; x += 7f)
        {
            float alterna = Mathf.Sin(x * 1.7f + sector);
            Decorar(padre, "Pino_" + sector + "_" + Mathf.RoundToInt(x),
                sector % 2 == 0 ? "tree-2" : "pine", x, 1.3f,
                sector % 2 == 0 ? 3.9f : 3.4f, 1);
            Decorar(padre, "Arbusto_" + Mathf.RoundToInt(x), "bush", x + 2.4f, 0.28f, 2.7f, 1);
            if (alterna > 0f)
                Decorar(padre, "Roca_" + Mathf.RoundToInt(x),
                    sector % 2 == 0 ? "rock-1" : "rock-2", x + 4.1f, 0.3f, 2.1f, 1);
            else
                Decorar(padre, "Hongos_" + Mathf.RoundToInt(x), "shrooms", x + 3.6f, 0.16f, 3.5f, 2);
        }
    }

    private static void Decorar(Transform padre, string nombre, string sprite, float x, float y,
        float escala, int orden)
    {
        var imagen = AssetDatabase.LoadAssetAtPath<Sprite>(Base + sprite + ".png");
        if (imagen == null) throw new InvalidOperationException("Falta el sprite " + sprite);
        var go = new GameObject(nombre, typeof(SpriteRenderer));
        go.transform.SetParent(padre, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * escala;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = imagen;
        sr.sortingOrder = orden;
        sr.color = sprite == "pine" || sprite == "tree-2" ?
            new Color(0.82f, 0.77f, 0.95f) : Color.white;
    }

    private static void Plataforma(Transform padre, float x, float y, float escala)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Base + "platform-long.png");
        var go = new GameObject("Plataforma_" + Mathf.RoundToInt(x), typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(PlatformEffector2D));
        go.transform.SetParent(padre, false);
        float altura = Mathf.Min(AlturaMaximaPlataforma, escala * EscalaVerticalPlataforma);
        go.transform.position = new Vector3(x, y + (escala - altura) * 0.074f, 0f);
        go.transform.localScale = new Vector3(escala * EscalaHorizontalPlataforma, altura, 1f);
        go.layer = LayerMask.NameToLayer("Suelo");
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 3;
        sr.color = new Color(0.9f, 0.82f, 1f);
        var collider = go.GetComponent<BoxCollider2D>();
        collider.size = new Vector2(0.31f, 0.022f);
        collider.offset = new Vector2(0f, 0.063f);
        collider.usedByEffector = true;
        var efector = go.GetComponent<PlatformEffector2D>();
        efector.useOneWay = true;
        efector.surfaceArc = 160f;
    }

    private static void Recompensa(Transform padre, string nombre, string path, float x, float y, float escala)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Falta " + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre;
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * escala;
    }
}
