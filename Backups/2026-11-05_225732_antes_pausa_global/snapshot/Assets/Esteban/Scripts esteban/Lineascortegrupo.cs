using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Muestra u oculta todas las líneas de corte que haya dentro de este objeto.
// Ponlo en "cultivo": encuentra solas las LineaCorte de todas las plantas.
public class LineasCorteGrupo : MonoBehaviour
{
    [SerializeField] private float retrasoEntreLineas = 0.1f;

    private readonly List<LineaCorte> lineas = new List<LineaCorte>();

    private void Awake()
    {
        lineas.AddRange(GetComponentsInChildren<LineaCorte>(true));
    }

    public IEnumerator MostrarTodas()
    {
        foreach (LineaCorte l in lineas)
        {
            if (l == null) continue;
            l.Mostrar();
            if (retrasoEntreLineas > 0f) yield return new WaitForSeconds(retrasoEntreLineas);
        }
    }

    public void OcultarTodas()
    {
        foreach (LineaCorte l in lineas)
        {
            if (l != null) l.Ocultar();
        }
    }
}
