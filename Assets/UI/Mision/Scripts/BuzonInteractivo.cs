using UnityEngine;

//Buzon con la carta de mision: al acercarse aparece "E: Leer el correo" y con E se abre la carta.
//Necesita un collider marcado como trigger que marque la distancia para interactuar.
public class BuzonInteractivo : MonoBehaviour
{
    public MisionData mision;
    [Tooltip("Si esta vacio se busca en la escena al empezar")]
    public MisionUI misionUI;

    private bool jugadorCerca;

    void Start()
    {
        if (misionUI == null) misionUI = FindFirstObjectByType<MisionUI>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!EsJugador(other)) return;
        jugadorCerca = true;
        if (misionUI != null) misionUI.MostrarAviso(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!EsJugador(other)) return;
        jugadorCerca = false;
        if (misionUI != null) misionUI.MostrarAviso(false);
    }

    void Update()
    {
        if (!jugadorCerca || misionUI == null || MisionUI.IsReading || PausaUI.IsPaused || MisionHud.ResultOpen) return;

        //Al cerrar la carta el aviso vuelve a aparecer mientras el jugador siga cerca
        misionUI.MostrarAviso(true);

        //No se abre con la misma E del frame en que se cerro la carta
        var interact = misionUI.InteractAction;
        if (interact != null && interact.WasPressedThisFrame() && MisionUI.ClosedFrame != Time.frameCount)
        {
            misionUI.Abrir(mision);
        }
    }

    static bool EsJugador(Collider other)
    {
        return other.GetComponentInParent<playerController>() != null;
    }
}
