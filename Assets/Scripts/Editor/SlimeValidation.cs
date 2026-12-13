using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SlimeValidation
{
    private const string Pending = "TFB.Slime.Validation.Pending";
    private const string Result = "TFB.Slime.Validation.Result";
    private static PlayerMovementTest player;
    private static SlimeController slime;
    private static EnemigoContacto attack;
    private static float phaseStart;
    private static float healthAfterHit;
    private static Vector3 startPosition;
    private static bool sawHorizontalBounce, sawVerticalBounce, sawBlink;
    private static float maxBounceX, maxBounceY;
    private static float firstHitAt;
    private static bool previousRunInBackground, backgroundOverride;
    private static int phase;

    static SlimeValidation() { EditorApplication.playModeStateChanged += OnPlayModeChanged; }

    [MenuItem("Tools/The Forgotten Bestiary/Validar combate del slime")]
    public static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Inicia la prueba fuera de Play Mode.");
        SessionState.SetBool(Pending, true);
        SessionState.SetString(Result, "RUNNING");
        EditorApplication.isPlaying = true;
    }

    public static string LastResult => SessionState.GetString(Result, "No se ha ejecutado la prueba.");

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
        EditorApplication.delayCall += Setup;
    }

    private static void Setup()
    {
        try
        {
            player = UnityEngine.Object.FindObjectOfType<PlayerMovementTest>();
            slime = UnityEngine.Object.FindObjectsOfType<SlimeController>().FirstOrDefault(s => s.name == "Slime_Final_Nivel_1");
            Check(player != null && slime != null, "Faltan el jugador o el slime del final.");
            foreach (var enemy in UnityEngine.Object.FindObjectsOfType<EnemigoVida>())
                if (enemy.gameObject != slime.gameObject) enemy.gameObject.SetActive(false);
            var goal = GameObject.Find("ZonaMeta");
            if (goal != null) goal.GetComponent<Collider2D>().enabled = false;
            previousRunInBackground = Application.runInBackground;
            backgroundOverride = true;
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            player.transform.position = slime.transform.position + new Vector3(-1.8f, 0.43f, 0f);
            player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
            Physics2D.SyncTransforms();
            int before = slime.GetComponent<EnemigoVida>().VidaActual;
            startPosition = slime.transform.position;
            sawHorizontalBounce = sawVerticalBounce = sawBlink = false;
            maxBounceX = maxBounceY = 0f;
            firstHitAt = -1f;
            player.ActivarEspadaHitbox();
            phaseStart = (float)EditorApplication.timeSinceStartup;
            healthAfterHit = before;
            phase = 0;
            EditorApplication.update += Tick;
        }
        catch (Exception error) { Complete("FAIL: " + error); }
    }

    private static void Tick()
    {
        try
        {
            float now = (float)EditorApplication.timeSinceStartup;
            if (phase == 0)
            {
                if (slime.GetComponent<EnemigoVida>().VidaActual < healthAfterHit)
                {
                    if (firstHitAt < 0f) firstHitAt = now;
                    maxBounceX = Mathf.Max(maxBounceX, slime.transform.position.x - startPosition.x);
                    maxBounceY = Mathf.Max(maxBounceY, slime.transform.position.y - startPosition.y);
                    sawHorizontalBounce |= maxBounceX > 0.12f;
                    sawVerticalBounce |= maxBounceY > 0.04f;
                    sawBlink |= !slime.GetComponentInChildren<SpriteRenderer>().enabled;
                }
                Check(now - phaseStart < 1.2f || firstHitAt >= 0f, "La espada no alcanzó al slime.");
                if (firstHitAt < 0f || now - firstHitAt < 0.35f) return;
                int after = slime.GetComponent<EnemigoVida>().VidaActual;
                Check(after == (int)healthAfterHit - 1, "La espada no redujo la vida del slime exactamente una vez. Vida: " + after);
                Check(sawHorizontalBounce && sawVerticalBounce, "El golpe no produjo un rebote visible. Horizontal=" + maxBounceX + " vertical=" + maxBounceY + " inicio=" + startPosition + " final=" + slime.transform.position + " estado=" + slime.enabled + " tiempo=" + Time.timeScale + " pausa=" + EditorApplication.isPaused + " fisica=" + slime.GetComponent<Rigidbody2D>().simulated + " velocidad=" + slime.GetComponent<Rigidbody2D>().velocity);
                Check(sawBlink, "El slime no parpadeó al recibir daño.");
                player.DesactivarEspadaHitbox();
                slime.gameObject.SetActive(false);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemigos/Slime.prefab");
                var fresh = UnityEngine.Object.Instantiate(prefab, startPosition, Quaternion.identity);
                slime = fresh.GetComponent<SlimeController>();
                attack = fresh.GetComponentInChildren<EnemigoContacto>(true);
                Check(attack != null && !attack.enabled, "La zona de daño debe comenzar desactivada.");
                player.transform.position = startPosition + new Vector3(-2f, 0.43f, 0f);
                player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
                Physics2D.SyncTransforms();
                healthAfterHit = player.GetComponent<PlayerStats>().Health;
                phaseStart = now;
                phase = 1;
            }
            else if (phase == 1)
            {
                if (player.GetComponent<PlayerStats>().Health < healthAfterHit)
                {
                    Check(attack.enabled, "El slime causó daño fuera de la embestida.");
                    healthAfterHit = player.GetComponent<PlayerStats>().Health;
                    phaseStart = now;
                    phase = 2;
                }
                else Check(now - phaseStart < 5f, "La embestida no alcanzó al jugador.");
            }
            else if (phase == 2 && now - phaseStart >= 0.75f)
            {
                Check(!attack.enabled, "La zona de daño siguió activa después de la embestida.");
                Check(Mathf.Abs(slime.GetComponent<Rigidbody2D>().velocity.x) < 0.2f, "El slime no se detuvo para descansar.");
                phaseStart = now;
                phase = 3;
            }
            else if (phase == 3 && now - phaseStart >= 0.65f)
            {
                Check(!attack.enabled, "El slime volvió a atacar durante el descanso.");
                Complete("PASS: la espada causa 1 de daño, empuja y hace parpadear al slime; la embestida alcanza al jugador y el slime descansa al menos 1.4 s.");
            }
        }
        catch (Exception error) { Complete("FAIL: " + error); }
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }

    private static void Complete(string report)
    {
        EditorApplication.update -= Tick;
        if (backgroundOverride) Application.runInBackground = previousRunInBackground;
        backgroundOverride = false;
        SessionState.SetString(Result, report);
        SessionState.SetBool(Pending, false);
        Debug.Log("SlimeValidation: " + report);
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
    }
}
