using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Nivel2FondoYLimitesBuilder
{
    private const string Nivel1 = "Assets/Scenes/Nivel_1.unity";
    private const string Nivel2 = "Assets/Scenes/Nivel_2.unity";
    private const string BossPath = "Assets/Prefabs/Enemigos/MurcielagoUmbrio.prefab";

    [MenuItem("Tools/The Forgotten Bestiary/Completar fondo y limites nivel 2")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Edita los niveles fuera de Play Mode.");
        Editar(Nivel1, false);
        Editar(Nivel2, true);
        Debug.Log("Fondo de montañas extendido, límite izquierdo del nivel 2 alineado con el suelo e invocador disponible en ambos niveles.");
    }

    private static void Editar(string path, bool completarFondo)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool abiertaAqui = !scene.isLoaded;
        if (abiertaAqui) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            AsegurarInvocador(scene);
            if (completarFondo)
            {
                ExtenderFondo(scene);
                AlinearLimiteIzquierdo(scene);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (abiertaAqui) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Transform Buscar(Scene scene, string name) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(item => item.name == name);

    private static void ExtenderFondo(Scene scene)
    {
        var original = Buscar(scene, "Mountains 1");
        if (original == null) throw new InvalidOperationException("Falta Mountains 1 en Nivel_2.");
        var imagen = original.GetComponent<SpriteRenderer>();
        if (imagen == null || imagen.sprite == null) throw new InvalidOperationException("Falta el sprite de Mountains 1.");

        var continuacion = Buscar(scene, "Mountains 1 - Continuacion");
        if (continuacion == null)
        {
            var copia = UnityEngine.Object.Instantiate(original.gameObject);
            copia.name = "Mountains 1 - Continuacion";
            SceneManager.MoveGameObjectToScene(copia, scene);
            continuacion = copia.transform;
        }
        // La copia reflejada une los mismos píxeles en el borde de cada capa.
        continuacion.position = original.position + Vector3.right * imagen.bounds.size.x;
        var escala = original.localScale;
        continuacion.localScale = new Vector3(-Mathf.Abs(escala.x), escala.y, escala.z);

        var limite = Buscar(scene, "Limite_Derecho_Nivel");
        if (limite != null && continuacion.GetComponent<SpriteRenderer>().bounds.max.x < limite.position.x)
            throw new InvalidOperationException("El fondo todavía no cubre el final del nivel.");
    }

    private static void AlinearLimiteIzquierdo(Scene scene)
    {
        var suelo = Buscar(scene, "Suelo_Principal");
        var punto = Buscar(scene, "PuntoCamara");
        var limites = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LimitesHorizontalesNivel>(true)).FirstOrDefault();
        if (suelo == null || punto == null || limites == null)
            throw new InvalidOperationException("Falta suelo, PuntoCamara o LimitesHorizontalesNivel.");
        var collider = suelo.GetComponent<CompositeCollider2D>();
        if (collider == null) throw new InvalidOperationException("Falta el collider del suelo principal.");
        var posicion = punto.position;
        punto.position = new Vector3(collider.bounds.min.x + 0.16f, posicion.y, posicion.z);
        limites.ActualizarBarreras();
    }

    private static void AsegurarInvocador(Scene scene)
    {
        var jefe = AssetDatabase.LoadAssetAtPath<MurcielagoUmbrio>(BossPath);
        if (jefe == null) throw new InvalidOperationException("Falta el prefab MurcielagoUmbrio.");
        var invocador = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<InvocadorMurcielagoUmbrio>(true)).FirstOrDefault();
        if (invocador == null)
        {
            var host = new GameObject("Invocador_Murcielago_Umbrio");
            SceneManager.MoveGameObjectToScene(host, scene);
            invocador = host.AddComponent<InvocadorMurcielagoUmbrio>();
        }
        var serializado = new SerializedObject(invocador);
        serializado.FindProperty("jefePrefab").objectReferenceValue = jefe;
        serializado.FindProperty("derrotasNecesarias").intValue = 10;
        serializado.ApplyModifiedPropertiesWithoutUndo();
    }
}
