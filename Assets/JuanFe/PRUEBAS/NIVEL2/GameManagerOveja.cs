using UnityEngine;

public class GameManagerOveja : MonoBehaviour
{
    [Header("Oveja")]
    public SpriteRenderer ovejaRenderer;
    public Sprite[] etapasOveja;       // 3 sprites: lana, corte, pelona

    [Header("Etapas con líneas")]
    public EtapaOveja[] etapas;        // Etapa0, Etapa1 (Etapa2 no hace falta)

    private int etapaActual = -1;

    void Start() => IniciarEtapa(0);

    void IniciarEtapa(int idx)
    {
        etapaActual = idx;

        if (idx < etapasOveja.Length && ovejaRenderer)
            ovejaRenderer.sprite = etapasOveja[idx];

        for (int i = 0; i < etapas.Length; i++)
            if (etapas[i]) etapas[i].gameObject.SetActive(i == idx);
    }

    public void EtapaCompletada(EtapaOveja e)
    {
        int sig = etapaActual + 1;
        if (sig < etapasOveja.Length)
            Invoke(nameof(Avanzar), 0.5f);
        else
            Debug.Log("¡Oveja esquilada por completo!");
    }

    void Avanzar() => IniciarEtapa(etapaActual + 1);
}