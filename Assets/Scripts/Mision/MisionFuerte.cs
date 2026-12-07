using System;
using System.Collections.Generic;
using UnityEngine;

//Mision del fuerte: acabar con los cazadores y liberar a los osos de las jaulas.
//Empieza al aceptar la carta del buzon (MisionUI.OnAceptada). Lleva la cuenta de los objetivos y de como
//se ha jugado (eliminaciones silenciosas, alarmas, si fue de noche) para la pantalla final (MisionHud).
public class MisionFuerte : MonoBehaviour
{
    public static MisionFuerte Instance { get; private set; }

    [Tooltip("Mision del buzon que activa estos objetivos (vacio = cualquiera)")]
    public MisionData mision;
    [Tooltip("Cazadores que hay que eliminar. Vacio = todos los enemigos de la escena")]
    public List<EnemyHealth> cazadores = new List<EnemyHealth>();
    [Tooltip("Jaulas que hay que abrir. Vacio = todas las de la escena")]
    public List<JaulaOsos> jaulas = new List<JaulaOsos>();
    [Tooltip("Segundos entre cumplir el ultimo objetivo y mostrar la pantalla de mision cumplida")]
    public float retrasoResultado = 3f;

    public bool Accepted { get; private set; }
    public bool Completed { get; private set; }
    public int HuntersKilled { get; private set; }
    public int HuntersTotal => cazadores.Count;
    public int BearsFreed { get; private set; }
    public int BearsTotal => jaulas.Count;
    //Para el resumen final
    public int SilentKills { get; private set; }
    public int Alarms { get; private set; }
    public int NightActions { get; private set; }
    public int Actions { get; private set; }
    public float Duration => (Completed ? completedTime : Time.time) - acceptedTime;
    public float CompletedHour { get; private set; }

    public bool HuntersDone => HuntersKilled >= HuntersTotal;
    public bool BearsDone => BearsFreed >= BearsTotal;

    public event Action OnChanged;
    public event Action OnAccepted;
    public event Action OnCompleted;
    //Mensajes cortos para el HUD (cazador eliminado, oso liberado...)
    public event Action<string> OnProgress;

    private float acceptedTime, completedTime;
    private bool anyAlerted;
    private float resultTimer = -1f;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (cazadores.Count == 0)
            cazadores.AddRange(FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None));
        if (jaulas.Count == 0)
            jaulas.AddRange(FindObjectsByType<JaulaOsos>(FindObjectsSortMode.None));

        foreach (var h in cazadores)
        {
            if (h == null) continue;
            if (h.IsDead) HuntersKilled++;
            else h.OnDied += HandleHunterDied;
        }
        foreach (var j in jaulas) if (j != null && j.IsOpen) BearsFreed++;

        JaulaOsos.OnOpened += HandleCageOpened;
        MisionUI.OnAceptada += HandleAccepted;
        MeleeAttack.OnTakedown += HandleTakedown;
    }

    void OnDisable()
    {
        JaulaOsos.OnOpened -= HandleCageOpened;
        MisionUI.OnAceptada -= HandleAccepted;
        MeleeAttack.OnTakedown -= HandleTakedown;
        foreach (var h in cazadores) if (h != null) h.OnDied -= HandleHunterDied;
    }

    void Update()
    {
        //Una alarma = el momento en que algun cazador pasa a estar alerta (aunque luego avise a los demas)
        bool alerted = false;
        foreach (var p in EnemyPerception.All)
            if (p != null && !p.IsDead && p.IsAlerted) { alerted = true; break; }
        if (alerted && !anyAlerted && Accepted && !Completed) Alarms++;
        anyAlerted = alerted;

        if (resultTimer > 0f)
        {
            resultTimer -= Time.deltaTime;
            if (resultTimer <= 0f) OnCompleted?.Invoke();
        }
    }

    // ---------- Eventos ----------

    void HandleAccepted(MisionData data)
    {
        if (Accepted || (mision != null && data != mision)) return;
        Accepted = true;
        acceptedTime = Time.time;
        OnAccepted?.Invoke();
        OnChanged?.Invoke();
        CheckCompleted();
    }

    void HandleHunterDied()
    {
        HuntersKilled++;
        CountAction();
        if (Accepted && !Completed)
        {
            OnProgress?.Invoke(HuntersDone
                ? "¡No queda ningún cazador en pie!"
                : "Cazador eliminado  " + HuntersKilled + " / " + HuntersTotal);
        }
        OnChanged?.Invoke();
        CheckCompleted();
    }

    void HandleCageOpened(JaulaOsos jaula)
    {
        if (!jaulas.Contains(jaula)) return;
        BearsFreed++;
        CountAction();
        if (!Completed)
            OnProgress?.Invoke(BearsDone ? "¡Todos los osos son libres!" : "¡Oso liberado!  " + BearsFreed + " / " + BearsTotal);
        OnChanged?.Invoke();
        CheckCompleted();
    }

    void HandleTakedown()
    {
        if (!Completed) SilentKills++;
    }

    //Cuantas de las acciones de la mision se hicieron de noche (para el resumen)
    void CountAction()
    {
        if (Completed) return;
        Actions++;
        if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight) NightActions++;
    }

    void CheckCompleted()
    {
        if (!Accepted || Completed || !HuntersDone || !BearsDone) return;
        Completed = true;
        completedTime = Time.time;
        CompletedHour = DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;
        OnChanged?.Invoke();
        resultTimer = Mathf.Max(0.01f, retrasoResultado);
    }
}
