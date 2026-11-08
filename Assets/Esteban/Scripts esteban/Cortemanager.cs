using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Controla el corte de los yatules. Va en el objeto "cultivo".
// Al empezar elige AL AZAR qué plantas hay que cortar (distintas en cada partida)
// y durante el juego les va mostrando la línea de corte una por una.
public class CorteManager : MonoBehaviour
{
    [SerializeField] private Tijeras tijeras;

    [Header("Plantas a cortar")]
    [Tooltip("Cuántas plantas hay que cortar. 0 = todas las que tienen línea.")]
    [SerializeField] private int cantidadACortar = 5;

    [Header("Aparición de las marcas")]
    [Tooltip("Segundos mínimos entre una marca y la siguiente.")]
    [SerializeField] private float intervaloMinimo = 2.5f;
    [Tooltip("Segundos máximos entre una marca y la siguiente.")]
    [SerializeField] private float intervaloMaximo = 4f;
    [Tooltip("Si el jugador ya cortó todas las marcas visibles, la siguiente sale a los pocos segundos en vez de esperar todo el intervalo.")]
    [SerializeField] private float esperaSiNoHayMarcas = 0.8f;

    [Header("Error")]
    [Tooltip("Si está activo, cortar una planta SIN marca hace perder el reto. Si no, la planta solo se sacude.")]
    [SerializeField] private bool perderAlCortarIncorrecto = true;

    [Header("Al cortar todas")]
    public UnityEvent alCortarTodas;
    public event Action OnTodosCortados;

    public bool Activo { get; private set; }
    public int Total => objetivos.Count;
    public int Cortados { get; private set; }
    public int Faltan => Total - Cortados;
    public bool TodosCortados => Total > 0 && Cortados >= Total;
    public bool HuboCorteIncorrecto { get; private set; }

    private readonly List<YatulCortable> objetivos = new List<YatulCortable>();
    private int marcadas;
    private Coroutine rutinaMarcas;

    private void Awake()
    {
        ElegirObjetivos();
    }

    // Elige al azar las plantas que hay que cortar en esta partida
    private void ElegirObjetivos()
    {
        List<YatulCortable> candidatas = new List<YatulCortable>();
        foreach (YatulCortable y in GetComponentsInChildren<YatulCortable>(true))
        {
            if (y.PuedeSerObjetivo) candidatas.Add(y);
        }

        // Mezclar (Fisher-Yates)
        for (int i = candidatas.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (candidatas[i], candidatas[j]) = (candidatas[j], candidatas[i]);
        }

        int cantidad = cantidadACortar <= 0 ? candidatas.Count : Mathf.Min(cantidadACortar, candidatas.Count);
        objetivos.Clear();
        objetivos.AddRange(candidatas.GetRange(0, cantidad));

        if (objetivos.Count == 0)
        {
            Debug.LogWarning("[Corte] No hay plantas para cortar: cada Planta necesita YatulCortable y una LineaCorte como hija.");
        }
    }

    // Muestra la primera marca como ejemplo mientras el guía explica
    public void MostrarPrimera()
    {
        if (marcadas == 0 && objetivos.Count > 0) MarcarSiguiente();
    }

    // Desde aquí el jugador puede cortar y las demás marcas van saliendo con el tiempo
    public void Activar()
    {
        Activo = true;
        MostrarPrimera();
        if (rutinaMarcas != null) StopCoroutine(rutinaMarcas);
        rutinaMarcas = StartCoroutine(RutinaMarcas());
        Debug.Log($"[Corte] A cortar: {Total} yatules");
    }

    public void Desactivar()
    {
        Activo = false;
        if (rutinaMarcas != null) StopCoroutine(rutinaMarcas);
        rutinaMarcas = null;
    }

    public void Reiniciar()
    {
        Desactivar();
        foreach (YatulCortable yatul in GetComponentsInChildren<YatulCortable>(true))
            yatul.Reiniciar();
        Cortados = 0;
        HuboCorteIncorrecto = false;
        marcadas = 0;
        ElegirObjetivos();
    }

    public IEnumerator EsperarTodos()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (!TodosCortados) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
    }

    private IEnumerator RutinaMarcas()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (marcadas < objetivos.Count)
        {
            float espera = UnityEngine.Random.Range(intervaloMinimo, intervaloMaximo);
            float t = 0f;
            while (t < espera)
            {
                // Si ya no hay marcas pendientes de cortar, no hacer esperar al jugador
                if (MarcasVisibles() == 0 && t >= esperaSiNoHayMarcas) break;
                t += Time.deltaTime;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            MarcarSiguiente();
        }
        rutinaMarcas = null;
    }

    private void MarcarSiguiente()
    {
        if (marcadas >= objetivos.Count) return;
        objetivos[marcadas].Marcar();
        marcadas++;
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Marca);
    }

    private int MarcasVisibles()
    {
        int n = 0;
        for (int i = 0; i < marcadas; i++)
        {
            if (!objetivos[i].Cortado) n++;
        }
        return n;
    }

    public void IntentarCortar(YatulCortable yatul)
    {
        if (!Activo || yatul == null || yatul.Cortado) return;

        // Sin tijeras en la mano no se corta
        if (tijeras != null && !tijeras.Tomadas) return;

        if (tijeras != null) tijeras.AnimarCorte();

        if (!yatul.Marcado)
        {
            SonidosNivel.Reproducir(SonidosNivel.Sonido.CorteMalo);
            if (perderAlCortarIncorrecto)
            {
                yatul.Cortar();
                HuboCorteIncorrecto = true;
                Desactivar();
                Debug.Log("[Corte] Cortó un yatul que no tenía marca");
            }
            else
            {
                yatul.Rechazar();
                Debug.Log("[Corte] Esa planta no tiene marca");
            }
            return;
        }

        yatul.Cortar();
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Corte);
        Cortados++;
        Debug.Log($"[Corte] Cortado {Cortados}/{Total}");

        if (TodosCortados)
        {
            Desactivar();
            alCortarTodas?.Invoke();
            OnTodosCortados?.Invoke();
        }
    }
}
