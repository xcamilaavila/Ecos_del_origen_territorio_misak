using UnityEngine;

// Mueve la luna del Punto A al Punto B durante el juego: es el tiempo del reto.
// Cuando llega al Punto B, se acabó el tiempo.
// Opcional: en la parte final del recorrido el cielo va amaneciendo.
// IMPORTANTE: PuntoA, PuntoB y la Luna deben tener el MISMO padre en la Hierarchy.
public class LunaRecorrido : MonoBehaviour
{
    [Header("Recorrido")]
    [SerializeField] private Transform puntoA;
    [SerializeField] private Transform puntoB;
    [Tooltip("Segundos que tiene el jugador para cortar todo.")]
    [SerializeField] private float duracion = 45f;
    [Tooltip("Qué tanto sube la luna en la mitad del camino (curva). 0 = línea recta.")]
    [SerializeField] private float alturaCurva = 60f;

    [Header("Amanecer (opcional)")]
    [SerializeField] private DayNightTransition diaNoche;
    [Tooltip("En qué parte del recorrido empieza a amanecer (0.75 = en el último cuarto).")]
    [Range(0f, 1f)] [SerializeField] private float empezarAmanecerEn = 0.75f;

    public bool EnCurso { get; private set; }
    public bool Llego { get; private set; }
    public float Progreso { get; private set; }            // 0 a 1
    public float SegundosRestantes => (1f - Progreso) * duracion;

    private float tiempo;

    // Pone la luna en el punto A sin moverla todavía
    public void Preparar()
    {
        tiempo = 0f;
        Progreso = 0f;
        Llego = false;
        EnCurso = false;
        Colocar(0f);
    }

    public void Iniciar()
    {
        Preparar();
        EnCurso = true;
    }

    public void Detener() => EnCurso = false;

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!EnCurso) return;

        tiempo += Time.deltaTime;
        Progreso = Mathf.Clamp01(tiempo / duracion);
        Colocar(Progreso);

        if (diaNoche != null && Progreso >= empezarAmanecerEn)
        {
            float amanecer = Mathf.InverseLerp(empezarAmanecerEn, 1f, Progreso);
            diaNoche.PonerValor(1f - amanecer);
        }

        if (Progreso >= 1f)
        {
            EnCurso = false;
            Llego = true;
        }
    }

    private void Colocar(float p)
    {
        if (puntoA == null || puntoB == null) return;

        Vector3 pos = Vector3.Lerp(puntoA.localPosition, puntoB.localPosition, p);
        pos.y += Mathf.Sin(p * Mathf.PI) * alturaCurva;
        transform.localPosition = pos;
    }
}
