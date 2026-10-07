using UnityEngine;
using System.Collections.Generic;

public class RutaDeCorte : MonoBehaviour
{
    [HideInInspector] public List<PuntoDeCorte> puntos = new List<PuntoDeCorte>();
    public SheepManager sheepManager;
    private int puntosCortados = 0;

    private void Start()
    {
        // Recolecta automáticamente todos los puntos hijos
        foreach (PuntoDeCorte punto in GetComponentsInChildren<PuntoDeCorte>())
        {
            punto.rutaPadre = this;
            puntos.Add(punto);
        }
    }

    public void RegistrarCorte(PuntoDeCorte punto)
    {
        puntosCortados++;

        // Si se cortaron todos los puntos de esta línea
        if (puntosCortados >= puntos.Count)
        {
            sheepManager.RutaCompletada();
        }
    }
}