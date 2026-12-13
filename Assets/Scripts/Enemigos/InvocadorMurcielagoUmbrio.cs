using System.Collections;
using UnityEngine;

public sealed class InvocadorMurcielagoUmbrio : MonoBehaviour
{
    [SerializeField] private MurcielagoUmbrio jefePrefab;
    [SerializeField, Min(1)] private int derrotasNecesarias = 10;
    [SerializeField] private float demoraInvocacion = 1.3f;
    private bool invocado;
    private Coroutine invocacion;

    private void OnEnable() { BestiaryProgress.DefeatRecorded += AlRegistrarDerrota; }

    private void Start() { RevisarUmbral(); }

    private void OnDisable()
    {
        BestiaryProgress.DefeatRecorded -= AlRegistrarDerrota;
        if (invocacion != null) StopCoroutine(invocacion);
        invocacion = null;
    }

    private void AlRegistrarDerrota(BestiarySpecies especie, int total)
    {
        if (especie == BestiarySpecies.Murcielago && total >= derrotasNecesarias) RevisarUmbral();
    }

    private void RevisarUmbral()
    {
        if (invocado || invocacion != null || jefePrefab == null ||
            BestiaryProgress.Count(BestiarySpecies.Murcielago) < derrotasNecesarias) return;
        invocacion = StartCoroutine(Invocar());
    }

    private IEnumerator Invocar()
    {
        yield return new WaitForSeconds(demoraInvocacion);
        invocacion = null;
        if (invocado || FindObjectOfType<MurcielagoUmbrio>() != null) yield break;
        var jugador = FindObjectOfType<PlayerMovementTest>();
        if (jugador == null || jugador.GetComponent<PlayerStats>() == null ||
            jugador.GetComponent<PlayerStats>().Health <= 0f) yield break;
        var limites = FindObjectOfType<LimitesHorizontalesNivel>();
        float minX = limites != null && limites.TieneLimites ? limites.MinX : 0f;
        float maxX = limites != null && limites.TieneLimites ? limites.MaxX : 184f;
        Vector3 p = jugador.transform.position;
        p.x = Mathf.Clamp(p.x + (p.x > (minX + maxX) * 0.5f ? -5f : 5f), minX + 1.5f, maxX - 1.5f);
        float alturaCombate = Mathf.Max(2.8f, p.y + 2.7f);
        p.y = alturaCombate + 6f;
        p.z = 0f;
        var jefe = Instantiate(jefePrefab, p, Quaternion.identity);
        jefe.IniciarDescenso(alturaCombate);
        invocado = true;
    }
}
