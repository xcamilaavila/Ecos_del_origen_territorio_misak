using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hace crecer todas las semillas del cultivo, una tras otra con un pequeño desfase,
// y espera a que todas terminen.
public class CrecimientoCultivo : MonoBehaviour
{
    [Tooltip("Si la lista queda vacía, se toman automáticamente todas las SemillaPlanta hijas de este objeto.")]
    [SerializeField] private List<SemillaPlanta> semillas = new List<SemillaPlanta>();
    [SerializeField] private float retrasoEntreSemillas = 0.2f;

    private void Awake()
    {
        if (semillas.Count == 0)
        {
            semillas.AddRange(GetComponentsInChildren<SemillaPlanta>(true));
        }
    }

    public IEnumerator CrecerTodas()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        int pendientes = semillas.Count;

        foreach (SemillaPlanta s in semillas)
        {
            if (s == null) { pendientes--; continue; }
            StartCoroutine(CrecerYContar(s, () => pendientes--));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoEntreSemillas));
        }

        while (pendientes > 0) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
    }

    // Deja todas las plantas crecidas al instante (se usa al saltar la intro).
    public void CrecerTodasYa()
    {
        StopAllCoroutines();
        foreach (SemillaPlanta s in semillas)
        {
            if (s != null) s.CrecerYa();
        }
    }

    private IEnumerator CrecerYContar(SemillaPlanta semilla, System.Action alTerminar)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(semilla.Crecer());
        alTerminar();
    }
}
