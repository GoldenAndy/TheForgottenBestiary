using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SlimeBuilder
{
    private const string SpriteFolder = "Assets/Recursos Externos/Monsters Creatures Fantasy 2/Sprites/Slime/";
    private const string PrefabPath = "Assets/Prefabs/Enemigos/Slime.prefab";

    [MenuItem("Tools/The Forgotten Bestiary/Crear slime y ubicarlo en Nivel 1")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Crea el slime fuera de Play Mode.");

        var idle = Frames("idle");
        var walk = Frames("walk");
        var attack = Frames("attack");
        var hurt = Frames("hurt");
        var death = Frames("death");

        var root = new GameObject("Slime");
        root.layer = 10;
        var body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 3f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1.3f, 0.55f);
        var life = root.AddComponent<EnemigoVida>();
        Set(life, "vidaMaxima", 3);
        Set(life, "retrasoDestruccion", 1f);
        var attackZone = new GameObject("Zona_Dano_Embestida");
        attackZone.layer = root.layer;
        attackZone.transform.SetParent(root.transform, false);
        attackZone.transform.localPosition = new Vector3(0.43f, 0f, 0f);
        var attackCollider = attackZone.AddComponent<BoxCollider2D>();
        attackCollider.isTrigger = true;
        attackCollider.size = new Vector2(0.86f, 0.42f);
        var contact = attackZone.AddComponent<EnemigoContacto>();
        contact.enabled = false;
        Set(contact, "capasObjetivo", (LayerMask)(1 << 6));
        Set(contact, "dano", 1);
        var tracker = root.AddComponent<BestiaryEnemy>();
        Set(tracker, "species", (int)BestiarySpecies.Slime);
        var ai = root.AddComponent<SlimeController>();
        Set(ai, "capaSuelo", (LayerMask)(1 << 3));
        Set(ai, "velocidadRetroceso", 3.2f);
        Set(ai, "velocidadRebote", 4f);
        Set(ai, "duracionRetroceso", 0.22f);
        Set(ai, "duracionHerida", 0.55f);
        Set(ai, "intervaloParpadeo", 0.065f);

        var art = new GameObject("Visual");
        art.layer = root.layer;
        art.transform.SetParent(root.transform, false);
        art.transform.localScale = Vector3.one * 4f;
        var renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = idle[0];
        renderer.sortingOrder = 10;
        Set(ai, "visual", renderer);
        Set(ai, "quieto", idle);
        Set(ai, "caminar", walk);
        Set(ai, "atacar", attack);
        Set(ai, "herido", hurt);
        Set(ai, "morir", death);

        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        BestiaryBuilder.Build();

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Nivel_1") throw new InvalidOperationException("Abre Nivel_1 para colocar el slime.");
        var existing = UnityEngine.Object.FindObjectsOfType<SlimeController>()
            .FirstOrDefault(enemy => enemy.gameObject.scene == scene);
        if (existing == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            placed.name = "Slime_Final_Nivel_1";
            placed.transform.position = new Vector3(180.2f, 0.36f, 0f);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Slime creado, registrado en el bestiario y colocado cerca de la meta de Nivel_1.");
    }

    private static Sprite[] Frames(string animation)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + animation + ".png")
            .OfType<Sprite>()
            .OrderBy(sprite => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (frames.Length == 0) throw new FileNotFoundException("Faltan cuadros de " + animation);
        return frames;
    }

    private static void Set(UnityEngine.Object target, string field, object value)
    {
        var data = new SerializedObject(target);
        var property = data.FindProperty(field);
        if (property == null) throw new MissingFieldException(target.GetType().Name, field);
        if (value is int number)
        {
            if (property.propertyType == SerializedPropertyType.Enum) property.enumValueIndex = number;
            else property.intValue = number;
        }
        else if (value is float scalar) property.floatValue = scalar;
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
