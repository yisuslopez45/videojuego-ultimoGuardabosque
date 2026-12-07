using System;
using System.Collections.Generic;
using UnityEngine;

//Sentidos del enemigo: vista (cono con linea de vision), oido (pasos y disparos) y aviso a los compañeros.
//La "sospecha" (Awareness, 0-1) sube mientras ve al jugador: rapido de cerca, despacio de lejos,
//mas despacio si el jugador va agachado y mas rapido si corre. Al llegar a 1 el enemigo da la alarma.
public class EnemyPerception : MonoBehaviour
{
    //Todos los enemigos activos (para el ruido, los avisos y el HUD)
    public static readonly List<EnemyPerception> All = new List<EnemyPerception>();

    [Header("Vista")]
    public float viewDistance = 25f;
    [Tooltip("Angulo total del cono de vision")]
    public float viewAngle = 110f;
    [Tooltip("Si el jugador va agachado, la distancia de vision se multiplica por esto")]
    [Range(0.1f, 1f)] public float crouchViewFactor = 0.6f;
    [Tooltip("Segundos entre comprobaciones de vista")]
    public float checkInterval = 0.1f;

    [Header("Deteccion")]
    [Tooltip("Segundos de verte para dar la alarma estando cerca / en el limite de su vista")]
    public float detectTimeNear = 0.7f;
    public float detectTimeFar = 4f;
    [Tooltip("A esta distancia te detecta al instante si te ve")]
    public float instantDistance = 2.5f;
    [Range(0.1f, 1f)] public float crouchDetectFactor = 0.5f;
    [Range(1f, 3f)] public float runDetectFactor = 1.5f;
    [Tooltip("A partir de esta sospecha va a investigar")]
    [Range(0.05f, 0.95f)] public float suspiciousThreshold = 0.35f;
    [Tooltip("Cuanto baja la sospecha por segundo cuando deja de verte")]
    public float forgetRate = 0.12f;

    [Header("Oido")]
    [Tooltip("Distancia a la que oye tus pasos corriendo / caminando (agachado no hace ruido)")]
    public float runNoiseRadius = 9f;
    public float walkNoiseRadius = 3.5f;

    [Header("Noche")]
    [Tooltip("De noche, si el jugador no esta iluminado, la distancia de vision se multiplica por esto")]
    [Range(0.1f, 1f)] public float nightViewFactor = 0.4f;
    [Tooltip("De noche, si el jugador no esta iluminado, la sospecha sube a esta velocidad (1 = igual que de dia)")]
    [Range(0.1f, 1f)] public float nightDetectFactor = 0.6f;
    [Tooltip("Dormido: oye los pasos a esta parte de la distancia normal")]
    [Range(0f, 1f)] public float asleepHearingFactor = 0.35f;

    [Header("Aviso a compañeros")]
    [Tooltip("Al dar la alarma avisa a los compañeros a esta distancia")]
    public float alertRadius = 18f;

    public float Awareness { get; private set; }
    public bool IsAlerted { get; private set; }
    public bool IsSuspicious { get; private set; }
    public bool CanSeePlayer { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    public float TimeSinceSeen { get; private set; } = Mathf.Infinity;
    public Transform Player => playerTransform;
    public Transform Eye => eye;
    public bool IsDead => health != null && health.IsDead;
    //Lo pone EnemyController cuando el enemigo duerme: no ve nada y oye menos
    public bool IsAsleep { get; set; }
    //Luz sobre el jugador (0 = a oscuras, 1 = de dia o junto a una antorcha)
    public float PlayerLight { get; private set; } = 1f;

    //Avisos para EnemyController
    public event Action<Vector3> OnSuspicious;
    public event Action<Vector3> OnAlerted;

    private static playerController cachedPlayer;
    private playerController player;
    private Transform playerTransform;
    private Collider playerCollider;
    private PlayerHealth playerHealth;
    private Transform eye;
    private EnemyHealth health;
    private float checkTimer;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        Animator animator = GetComponentInChildren<Animator>();
        eye = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : transform;
        //Cada enemigo comprueba en un momento distinto para repartir el trabajo
        checkTimer = UnityEngine.Random.Range(0f, checkInterval);
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<playerController>();
        player = cachedPlayer;
        if (player != null)
        {
            playerTransform = player.transform;
            playerCollider = player.GetComponent<Collider>();
            playerHealth = player.GetComponent<PlayerHealth>();
        }
    }

    //El jugador esta caido: no se le puede ver ni disparar
    public bool PlayerIsDown => playerHealth != null && playerHealth.IsDead;
    //Para la punteria: es mas dificil acertar a un blanco en movimiento
    public bool PlayerIsMoving => player != null && player.MoveAmount > 0.2f;
    public bool PlayerIsRunning => player != null && player.IsRunning;

    void Update()
    {
        if (player == null || IsDead) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = checkInterval;
            float distance = 0f, range = 0f;
            PlayerLight = LightSource.PlayerVisibility(playerTransform.position);
            CanSeePlayer = !PlayerIsDown && !IsAsleep && CheckVision(out distance, out range);
            if (CanSeePlayer)
            {
                LastKnownPosition = playerTransform.position;
                if (distance <= instantDistance) Awareness = 1f;
                float detectTime = Mathf.Lerp(detectTimeNear, detectTimeFar, Mathf.Clamp01(distance / Mathf.Max(range, 0.01f)));
                float stance = player.IsCrouching ? crouchDetectFactor : (player.IsRunning ? runDetectFactor : 1f);
                stance *= Mathf.Lerp(nightDetectFactor, 1f, PlayerLight);   //a oscuras cuesta mas reconocerte
                Awareness += checkInterval / Mathf.Max(detectTime, 0.05f) * stance;
            }
        }

        if (CanSeePlayer) TimeSinceSeen = 0f;
        else
        {
            TimeSinceSeen += Time.deltaTime;
            ListenToFootsteps();
            if (!IsAlerted) Awareness -= forgetRate * Time.deltaTime;
        }
        Awareness = Mathf.Clamp01(Awareness);

        if (Awareness >= 1f && !IsAlerted) Alert(LastKnownPosition, true);
        else if (!IsAlerted && !IsSuspicious && Awareness >= suspiciousThreshold) BecomeSuspicious(LastKnownPosition);
        else if (IsSuspicious && !IsAlerted && Awareness <= 0.01f) IsSuspicious = false;
    }

    // ---------- Vista ----------

    bool CheckVision(out float distance, out float range)
    {
        range = viewDistance * (player.IsCrouching ? crouchViewFactor : 1f);
        //De noche solo te ve de lejos si estas iluminado (antorchas, fogata)
        range *= Mathf.Lerp(nightViewFactor, 1f, PlayerLight);
        Vector3 from = eye.position;
        Vector3 chest = PlayerPoint(0.55f);
        Vector3 toPlayer = chest - from;
        distance = toPlayer.magnitude;
        if (distance > range) return false;

        //Dentro del cono (solo en horizontal: desde una torre tambien ve hacia abajo).
        //Muy cerca te nota aunque estes a su espalda, salvo que vayas agachado: asi se le puede
        //sorprender por detras con el cuchillo
        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
        bool feelsYou = distance <= 1.5f && !player.IsCrouching;
        if (!feelsYou && Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

        //Linea de vision al pecho o a la cabeza
        return ClearLine(from, chest) || ClearLine(from, PlayerPoint(0.9f));
    }

    //Punto del jugador a una altura relativa de su capsula (0 = pies, 1 = cabeza)
    public Vector3 PlayerPoint(float height)
    {
        if (playerCollider == null) return playerTransform.position + Vector3.up * height * 1.7f;
        Bounds b = playerCollider.bounds;
        return new Vector3(b.center.x, b.min.y + b.size.y * height, b.center.z);
    }

    bool ClearLine(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float length = dir.magnitude;
        if (length < 0.01f) return true;
        int count = Physics.RaycastNonAlloc(from, dir / length, hits, length + 0.3f, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        bool nearestIsPlayer = false;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                nearestIsPlayer = hits[i].transform.IsChildOf(playerTransform);
            }
        }
        return nearest == float.MaxValue || nearestIsPlayer;
    }

    // ---------- Oido ----------

    void ListenToFootsteps()
    {
        if (IsAlerted || PlayerIsDown || !player.IsGrounded || player.MoveAmount < 0.2f || player.IsCrouching) return;
        float radius = (player.IsRunning ? runNoiseRadius : walkNoiseRadius) * (IsAsleep ? asleepHearingFactor : 1f);
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance > radius) return;
        //Oye algo cerca: la sospecha sube poco a poco y mira hacia el ruido
        LastKnownPosition = playerTransform.position;
        Awareness += Time.deltaTime * (player.IsRunning ? 0.5f : 0.3f);
    }

    //Un ruido fuerte (disparo): cerca da la alarma, lejos le hace sospechar y va a mirar
    public void HearNoise(Vector3 position, float radius)
    {
        if (IsDead) return;
        float distance = Vector3.Distance(transform.position, position);
        if (distance > radius) return;
        LastKnownPosition = position;
        if (IsAlerted) return;
        if (distance < radius * 0.45f) Alert(position, true);
        else
        {
            Awareness = Mathf.Max(Awareness, 0.6f);
            BecomeSuspicious(position);
        }
    }

    // ---------- Estados ----------

    void BecomeSuspicious(Vector3 position)
    {
        IsSuspicious = true;
        OnSuspicious?.Invoke(position);
    }

    //Da la alarma; si propagate, avisa a los compañeros cercanos de donde esta el jugador
    public void Alert(Vector3 position, bool propagate)
    {
        if (IsDead) return;
        bool wasAlerted = IsAlerted;
        IsAlerted = true;
        IsSuspicious = true;
        Awareness = 1f;
        LastKnownPosition = position;
        //La posicion que le pasan (o el disparo que oye) cuenta como recien vista:
        //asi va hacia alli en vez de pasar directamente a buscar
        if (!CanSeePlayer) TimeSinceSeen = 0f;
        if (!wasAlerted) OnAlerted?.Invoke(position);

        if (!propagate) return;
        foreach (EnemyPerception other in All)
        {
            if (other == this || other.IsDead || other.IsAlerted) continue;
            if (Vector3.Distance(transform.position, other.transform.position) <= alertRadius) other.Alert(position, false);
        }
    }

    //Vuelve a la calma (tras investigar o buscar sin encontrar nada)
    public void Calm(float remainingAwareness = 0.2f)
    {
        IsAlerted = false;
        IsSuspicious = false;
        Awareness = Mathf.Min(remainingAwareness, suspiciousThreshold - 0.05f);
    }

    //Disparo u otro ruido fuerte del jugador: lo oyen todos los enemigos dentro del radio
    public static void ReportNoise(Vector3 position, float radius)
    {
        for (int i = All.Count - 1; i >= 0; i--) All[i].HearNoise(position, radius);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * 1.6f;
        Gizmos.color = new Color(1f, 0.9f, 0.2f);
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.DrawRay(origin, left * viewDistance);
        Gizmos.DrawRay(origin, right * viewDistance);
        Gizmos.color = new Color(1f, 0.3f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, alertRadius);
    }
}
