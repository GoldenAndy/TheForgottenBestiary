using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class MurcielagoUmbrioBuilder
{
    private const string SpriteFolder = "Assets/Recursos Externos/Monsters Creatures Fantasy 2/Sprites/Bat/";
    private const string EchoSpritePath = "Assets/Sprites/Enemigos/Murciélago/volando/bat-fly1.png";
    private const string BossPath = "Assets/Prefabs/Enemigos/MurcielagoUmbrio.prefab";
    private const string EchoPath = "Assets/Prefabs/Enemigos/MurcielagoEco.prefab";
    private const string Level2Path = "Assets/Scenes/Nivel_2.unity";

    [MenuItem("Tools/The Forgotten Bestiary/Crear murciélago umbrío")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Crea el jefe fuera de Play Mode.");

        var volar = Frames("fly");
        var atacar = Frames("attack");
        var herido = Frames("hurt");
        var morir = Frames("death");

        var proyectil = new GameObject("MurcielagoEco");
        proyectil.layer = 8;
        var rbEco = proyectil.AddComponent<Rigidbody2D>();
        rbEco.bodyType = RigidbodyType2D.Kinematic;
        rbEco.gravityScale = 0f;
        rbEco.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var hitEco = proyectil.AddComponent<CircleCollider2D>();
        hitEco.isTrigger = true;
        hitEco.radius = 0.12f;
        var visualEco = proyectil.AddComponent<SpriteRenderer>();
        visualEco.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(EchoSpritePath);
        if (visualEco.sprite == null) throw new FileNotFoundException("Falta el sprite morado del murciélago común.");
        visualEco.color = Color.white;
        visualEco.sortingOrder = 14;
        proyectil.transform.localScale = Vector3.one;
        proyectil.AddComponent<MurcielagoEco>();
        try { PrefabUtility.SaveAsPrefabAsset(proyectil, EchoPath); }
        finally { UnityEngine.Object.DestroyImmediate(proyectil); }

        var jefe = new GameObject("MurcielagoUmbrio");
        jefe.layer = 8;
        var rb = jefe.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var cuerpo = jefe.AddComponent<CapsuleCollider2D>();
        cuerpo.isTrigger = true;
        cuerpo.direction = CapsuleDirection2D.Horizontal;
        cuerpo.size = new Vector2(1.55f, 0.78f);
        var contactoCuerpo = jefe.AddComponent<EnemigoContacto>();
        Set(contactoCuerpo, "capasObjetivo", (LayerMask)(1 << 6));
        Set(contactoCuerpo, "dano", 1);
        var vida = jefe.AddComponent<EnemigoVida>();
        Set(vida, "vidaMaxima", 5);
        Set(vida, "retrasoDestruccion", 1.3f);

        var zona = new GameObject("Zona_Golpe_Cercana");
        zona.layer = 8;
        zona.transform.SetParent(jefe.transform, false);
        var hit = zona.AddComponent<BoxCollider2D>();
        hit.isTrigger = true;
        hit.size = new Vector2(1.25f, 0.62f);
        hit.enabled = false;
        var contacto = zona.AddComponent<EnemigoContacto>();
        contacto.enabled = false;
        Set(contacto, "capasObjetivo", (LayerMask)(1 << 6));
        Set(contacto, "dano", 1);

        var arte = new GameObject("Visual");
        arte.layer = 8;
        arte.transform.SetParent(jefe.transform, false);
        arte.transform.localScale = Vector3.one * 3.5f;
        var visual = arte.AddComponent<SpriteRenderer>();
        visual.sprite = volar[0];
        visual.sortingOrder = 12;

        var aura = new GameObject("Aura_Umbria");
        aura.transform.SetParent(jefe.transform, false);
        var luz = aura.AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Point;
        luz.color = new Color(0.73f, 0.49f, 1f);
        luz.intensity = 1.45f;
        luz.pointLightInnerRadius = 0.6f;
        luz.pointLightOuterRadius = 2.8f;

        var ai = jefe.AddComponent<MurcielagoUmbrio>();
        Set(ai, "visual", visual);
        Set(ai, "zonaGolpe", hit);
        Set(ai, "contacto", contacto);
        Set(ai, "ecoPrefab", AssetDatabase.LoadAssetAtPath<MurcielagoEco>(EchoPath));
        Set(ai, "volar", volar);
        Set(ai, "atacar", atacar);
        Set(ai, "herido", herido);
        Set(ai, "morir", morir);
        try { PrefabUtility.SaveAsPrefabAsset(jefe, BossPath); }
        finally { UnityEngine.Object.DestroyImmediate(jefe); }

        var scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Additive);
        try
        {
            var bossPrefab = AssetDatabase.LoadAssetAtPath<MurcielagoUmbrio>(BossPath);
            var invocador = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<InvocadorMurcielagoUmbrio>(true)).FirstOrDefault();
            if (invocador == null)
            {
                var host = new GameObject("Invocador_Murcielago_Umbrio");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, scene);
                invocador = host.AddComponent<InvocadorMurcielagoUmbrio>();
            }
            Set(invocador, "jefePrefab", bossPrefab);
            Set(invocador, "derrotasNecesarias", 10);

            var murcielago = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemigos/Murcielago.prefab");
            if (murcielago == null) throw new FileNotFoundException("Falta el prefab del murciélago común.");
            for (int i = 0; i < 11; i++)
            {
                string nombre = "Murcielago_Nivel_2_" + (i + 1).ToString("00");
                bool existe = scene.GetRootGameObjects().Any(r => r.name == nombre);
                if (existe) continue;
                var instancia = (GameObject)PrefabUtility.InstantiatePrefab(murcielago, scene);
                instancia.name = nombre;
                instancia.transform.position = new Vector3(24f + 14f * i, 3.5f, 0f);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
        AssetDatabase.SaveAssets();
        Debug.Log("Murciélago umbrío, 11 murciélagos comunes e invocador listos en Nivel_2.");
    }

    private static Sprite[] Frames(string name)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + name + ".png")
            .OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (frames.Length == 0) throw new FileNotFoundException("Faltan cuadros de " + name);
        return frames;
    }

    private static void Set(UnityEngine.Object target, string field, object value)
    {
        var data = new SerializedObject(target);
        var property = data.FindProperty(field);
        if (property == null) throw new MissingFieldException(target.GetType().Name, field);
        if (value is int number) property.intValue = number;
        else if (value is LayerMask mask) property.intValue = mask.value;
        else if (value is UnityEngine.Object reference) property.objectReferenceValue = reference;
        else if (value is Sprite[] sprites)
        {
            property.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
