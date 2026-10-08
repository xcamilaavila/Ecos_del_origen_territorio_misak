using UnityEngine;
using System.Collections.Generic;

public class EtapaOveja : MonoBehaviour
{
    public GameManagerOveja manager;

    private List<LineaSegmentos> lineas = new List<LineaSegmentos>();
    private int completadas = 0;
    private bool terminada = false;

    void Awake()
    {
        lineas.Clear();
        lineas.AddRange(GetComponentsInChildren<LineaSegmentos>(true));
    }

    void OnEnable()
    {
        completadas = 0;
        terminada = false;
    }

    public void LineaCompletada(LineaSegmentos l)
    {
        if (terminada) return;
        completadas++;
        if (completadas >= lineas.Count)
        {
            terminada = true;
            if (manager) manager.EtapaCompletada(this);
        }
    }
}