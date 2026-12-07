using UnityEngine;
using UnityEngine.AI;

//Papel de cada enemigo dentro de la base
public enum EnemyRole
{
    Patrulla,   //recorre una ruta de puntos
    Guardia,    //vigila un puesto fijo
    Vigia,      //puesto fijo en lo alto de una torre
    Jefe,       //se mueve despacio por su zona de la base
    Escolta     //acompaña al jefe
}

//Lo que esta haciendo el enemigo ahora
public enum EnemyState
{
    Vigilando,      //quieto en su puesto mirando alrededor
    Patrullando,    //recorriendo su ruta
    Escoltando,     //siguiendo al jefe
    Investigando,   //vio u oyo algo: va a mirar
    Combate,        //ha detectado al jugador: lo persigue y le apunta (la fase 4 añade el disparo)
    Buscando,       //perdio al jugador: revisa el ultimo sitio donde lo vio
    Durmiendo       //de noche, tumbado en su sitio de dormir
}

//Cerebro del enemigo: patrulla su ruta, vigila su puesto o escolta al jefe,
//y mueve las animaciones del guardabosques segun la velocidad del NavMeshAgent.
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyController : MonoBehaviour
{
    public EnemyRole role = EnemyRole.Guardia;

    [Header("Movimiento")]
    public float walkSpeed = 1.3f;
    public float runSpeed = 4.5f;
    public float speedDampTime = 0.15f;
    [Tooltip("Grados por segundo al girarse estando quieto")]
    public float turnSpeed = 120f;
    [Tooltip("Velocidad a la que las animaciones de caminar y correr no patinan (m/s); se acelera o frena la animacion para igualarla")]
    public float walkAnimSpeed = 1.08f;
    public float runAnimSpeed = 2.64f;

    [Header("Patrulla")]
    [Tooltip("Ruta a recorrer. Sin ruta, el enemigo vigila desde su puesto")]
    public PatrolRoute route;

    [Header("Vigilar (mirar alrededor)")]
    [Tooltip("Grados que gira a cada lado de su direccion de vigilancia")]
    public float scanAngle = 45f;
    [Tooltip("Segundos que mira en cada direccion (minimo y maximo)")]
    public Vector2 scanPause = new Vector2(2.5f, 5f);

    [Header("Escolta")]
    [Tooltip("Enemigo al que acompaña. Vacio = busca al jefe mas cercano")]
    public EnemyController leader;
    [Tooltip("Posicion respecto al jefe (x = derecha, z = delante)")]
    public Vector3 followOffset = new Vector3(-1.4f, 0f, -1.2f);
    [Tooltip("A partir de esta distancia de su sitio corre para alcanzarlo")]
    public float catchUpDistance = 4f;

    [Header("Alerta y busqueda")]
    [Tooltip("Distancia a la que se para a apuntar si te ve (mas lejos, se acerca)")]
    public float engageDistance = 14f;
    [Tooltip("No se aleja mas que esto de su puesto persiguiendote")]
    public float leashDistance = 45f;
    [Tooltip("Segundos sin verte antes de pasar a buscarte")]
    public float loseSightTime = 5f;
    [Tooltip("Segundos que pasa buscando antes de volver a su ruta o puesto")]
    public float searchTime = 12f;
    [Tooltip("Radio alrededor del ultimo sitio donde te vio en el que busca")]
    public float searchRadius = 7f;

    //Puesto: donde empieza y hacia donde mira
    public Vector3 PostPosition { get; private set; }
    public Quaternion PostRotation { get; private set; }
    public EnemyState State { get; private set; }
    public bool IsMoving => agent != null && agent.velocity.sqrMagnitude > 0.04f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int AsleepHash = Animator.StringToHash("Dormido");

    private NavMeshAgent agent;
    private Animator animator;
    private EnemyHealth leaderHealth;
    private EnemyPerception perception;
    private EnemyHealth health;
    private WeaponAnimator weaponAnimator;
    private EnemyWeapon weapon;

    //Estado al que vuelve cuando se calma (vigilar, patrullar o escoltar)
    private EnemyState dutyState;
    private Vector3 investigatePoint;
    private float investigateLookTimer;
    private float stateTimer;
    private int searchPointsLeft;
    private bool lyingDown;

    [Header("Noche")]
    [Tooltip("Duerme de noche (de dia vuelve a su ruta o puesto)")]
    public bool sleepsAtNight;
    [Tooltip("Donde duerme (vacio = en su puesto). Su eje Z azul marca hacia donde queda tumbado")]
    public Transform sleepSpot;

    private int routeIndex;
    private int routeDirection = 1;
    private bool waiting;
    private float waitTimer;
    private float baseYaw;          //direccion que vigila ahora mismo
    private float lookYaw;          //direccion a la que esta girando para mirar
    private float scanTimer;
    private float repathTimer;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        perception = GetComponent<EnemyPerception>();
        health = GetComponent<EnemyHealth>();
        weaponAnimator = GetComponent<WeaponAnimator>();
        weapon = GetComponent<EnemyWeapon>();
        PostPosition = transform.position;
        PostRotation = transform.rotation;
    }

    void OnEnable()
    {
        if (perception != null)
        {
            perception.OnSuspicious += HandleSuspicious;
            perception.OnAlerted += HandleAlerted;
        }
        if (health != null) health.OnDamaged += HandleDamaged;
    }

    void Start()
    {
        agent.speed = walkSpeed;
        //Si el puesto no esta exactamente sobre el NavMesh (por ejemplo lo alto de una torre), se ajusta
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        if (role == EnemyRole.Escolta && leader == null) leader = FindLeader();
        if (leader != null && leader != this)
        {
            leaderHealth = leader.GetComponent<EnemyHealth>();
            State = EnemyState.Escoltando;
        }
        else if (route != null && route.Count > 0)
        {
            State = EnemyState.Patrullando;
            routeIndex = route.Closest(transform.position);
            //Cada enemigo empieza en un momento distinto para que no vayan sincronizados
            StartWaiting(Random.Range(0.5f, 3f), transform.eulerAngles.y);
        }
        else
        {
            State = EnemyState.Vigilando;
            StartWaiting(0f, PostRotation.eulerAngles.y);
        }
        dutyState = State;
    }

    void OnDisable()
    {
        //Al morir se desactiva: la animacion de muerte a velocidad normal y sin apuntar
        if (animator != null) animator.speed = 1f;
        if (animator != null) animator.SetBool(AsleepHash, false);   //para que no vuelva a la pose de dormir tras morir
        if (weaponAnimator != null) weaponAnimator.SetAiming(false);
        if (perception != null)
        {
            perception.OnSuspicious -= HandleSuspicious;
            perception.OnAlerted -= HandleAlerted;
        }
        if (health != null) health.OnDamaged -= HandleDamaged;
    }

    void Update()
    {
        animator.SetBool(IsGroundedHash, true);
        UpdateNightRoutine();
        if (agent.isOnNavMesh)
        {
            switch (State)
            {
                case EnemyState.Vigilando: UpdateGuard(); break;
                case EnemyState.Patrullando: UpdatePatrol(); break;
                case EnemyState.Escoltando: UpdateEscort(); break;
                case EnemyState.Investigando: UpdateInvestigate(); break;
                case EnemyState.Combate: UpdateCombat(); break;
                case EnemyState.Buscando: UpdateSearch(); break;
                case EnemyState.Durmiendo: UpdateSleep(); break;
            }
        }
        if (State != EnemyState.Combate)
        {
            if (weaponAnimator != null) weaponAnimator.SetAiming(false);
            if (weapon != null) weapon.Tick(false, Vector3.zero, false, false);   //reinicia el tiempo de reaccion
        }
        UpdateAnimation();
    }

    // ---------- Reacciones a los sentidos ----------

    bool IsOnDuty => State == EnemyState.Vigilando || State == EnemyState.Patrullando || State == EnemyState.Escoltando;
    bool CanMove => role != EnemyRole.Vigia;

    //Algo le hace sospechar (te vio un momento, oyo pasos o un disparo lejano): va a mirar
    void HandleSuspicious(Vector3 point)
    {
        if (State == EnemyState.Durmiendo) WakeUp(false);
        if (!enabled || (!IsOnDuty && State != EnemyState.Investigando)) return;
        State = EnemyState.Investigando;
        investigatePoint = point;
        investigateLookTimer = 1f;      //primero se gira a mirar un momento
        stateTimer = 0f;
        waiting = false;
        if (agent.isOnNavMesh) agent.ResetPath();
    }

    //Te ha detectado (o le han avisado): pasa a combate
    void HandleAlerted(Vector3 point)
    {
        if (!enabled) return;
        if (State == EnemyState.Durmiendo) WakeUp(false);
        State = EnemyState.Combate;
        waiting = false;
        repathTimer = 0f;
    }

    //Le han disparado: sabe de donde viene el disparo y da la alarma
    void HandleDamaged(Vector3 direction)
    {
        if (perception == null || perception.Player == null) return;
        perception.Alert(perception.Player.position, true);
    }

    // ---------- Dormir (de noche) ----------

    //Al anochecer los que duermen se van a su sitio; al amanecer se levantan y vuelven a lo suyo
    void UpdateNightRoutine()
    {
        if (!sleepsAtNight || DayNightCycle.Instance == null) return;
        bool night = DayNightCycle.Instance.IsNight;
        if (night && IsOnDuty && perception != null && !perception.IsSuspicious) StartSleeping();
        else if (!night && State == EnemyState.Durmiendo) WakeUp(true);
    }

    void StartSleeping()
    {
        State = EnemyState.Durmiendo;
        lyingDown = false;
        waiting = false;
        Vector3 spot = sleepSpot != null ? sleepSpot.position : PostPosition;
        if (agent.isOnNavMesh && NavMesh.SamplePosition(spot, out NavMeshHit hit, 2f, NavMesh.AllAreas)) GoTo(hit.position, walkSpeed);
    }

    void UpdateSleep()
    {
        if (lyingDown) return;
        if (agent.pathPending || (agent.hasPath && !HasArrived())) return;

        //Ha llegado: se tumba mirando hacia donde marca su sitio de dormir
        if (agent.hasPath) agent.ResetPath();
        Quaternion rotation = sleepSpot != null ? Quaternion.Euler(0f, sleepSpot.eulerAngles.y, 0f) : PostRotation;
        transform.rotation = rotation;
        lyingDown = true;
        animator.SetBool(AsleepHash, true);
        if (weaponAnimator != null) weaponAnimator.Lowered = true;
        if (perception != null) perception.IsAsleep = true;
    }

    //Se despierta: de dia vuelve a su ruta o puesto; si le ha despertado un ruido, reacciona (investigar o alerta)
    void WakeUp(bool returnToDuty)
    {
        lyingDown = false;
        animator.SetBool(AsleepHash, false);
        if (weaponAnimator != null) weaponAnimator.Lowered = false;
        if (perception != null) perception.IsAsleep = false;
        State = dutyState;
        if (returnToDuty) ReturnToDuty();
    }

    // ---------- Investigar ----------

    void UpdateInvestigate()
    {
        //Primero se gira hacia lo que ha notado
        if (investigateLookTimer > 0f)
        {
            investigateLookTimer -= Time.deltaTime;
            FaceTowards(investigatePoint, 2f);
            if (investigateLookTimer <= 0f && CanMove)
            {
                Vector3 target = investigatePoint;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas)) target = hit.position;
                if ((target - PostPosition).magnitude <= leashDistance) GoTo(target, walkSpeed);
            }
            return;
        }

        //Luego va hasta alli (si puede) y mira alrededor unos segundos
        if (!agent.hasPath || HasArrived())
        {
            if (agent.hasPath) agent.ResetPath();
            if (stateTimer <= 0f)
            {
                stateTimer = 5f;
                StartWaiting(0f, YawTowards(investigatePoint));
                scanTimer = 1f;
            }
            LookAround();
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                perception.Calm(0.15f);
                ReturnToDuty();
            }
        }
    }

    // ---------- Combate (la fase 4 añade el disparo) ----------

    void UpdateCombat()
    {
        Vector3 target = perception.LastKnownPosition;
        bool sees = perception.CanSeePlayer;
        float distance = Vector3.Distance(transform.position, target);

        bool engaging = sees && (distance <= engageDistance || !CanMove);
        if (engaging)
        {
            //Le ve y esta a tiro: se para, le encara, le apunta y dispara
            if (agent.hasPath) agent.ResetPath();
            FaceTowards(target, 4f);
            AimAtPlayer();
        }
        if (weapon != null)
        {
            //Solo dispara si ya esta casi de cara al jugador
            bool facing = Vector3.Angle(transform.forward, Flat(target - transform.position)) < 20f;
            weapon.Tick(engaging && facing, perception.PlayerPoint(0.6f), perception.PlayerIsMoving, perception.PlayerIsRunning);
        }
        if (!engaging)
        {
            if (weaponAnimator != null) weaponAnimator.SetAiming(false);
            if (CanMove)
            {
                //Se acerca a donde le vio por ultima vez, corriendo, sin alejarse demasiado de su puesto
                repathTimer -= Time.deltaTime;
                if (repathTimer <= 0f)
                {
                    repathTimer = 0.3f;
                    Vector3 destination = target;
                    Vector3 fromPost = destination - PostPosition;
                    if (fromPost.magnitude > leashDistance) destination = PostPosition + fromPost.normalized * leashDistance;
                    if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 3f, NavMesh.AllAreas)) GoTo(hit.position, runSpeed);
                }
            }
            else FaceTowards(target, 3f);
        }

        if (perception.TimeSinceSeen > loseSightTime) StartSearch();
    }

    void AimAtPlayer()
    {
        if (weaponAnimator == null) return;
        weaponAnimator.SetAiming(true);
        Vector3 from = perception.Eye.position;
        Vector3 to = perception.PlayerPoint(0.6f);
        Vector3 dir = (to - from).normalized;
        //Mismo convenio que la camara del jugador: positivo = mirar hacia abajo
        weaponAnimator.AimPitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
    }

    // ---------- Buscar ----------

    void StartSearch()
    {
        State = EnemyState.Buscando;
        stateTimer = searchTime;
        searchPointsLeft = 3;
        waiting = false;
        perception.Calm(0.6f);
        if (CanMove && NavMesh.SamplePosition(perception.LastKnownPosition, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            GoTo(hit.position, runSpeed * 0.7f);
    }

    void UpdateSearch()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f || !CanMove)
        {
            if (!CanMove && stateTimer > 0f)
            {
                //El vigia no baja de la torre: mira alrededor desde su puesto
                if (!waiting) StartWaiting(0f, YawTowards(perception.LastKnownPosition));
                LookAround();
                return;
            }
            perception.Calm(0.15f);
            ReturnToDuty();
            return;
        }

        if (waiting)
        {
            LookAround();
            waitTimer -= Time.deltaTime;
            if (waitTimer > 0f) return;
            waiting = false;
            if (searchPointsLeft-- > 0 && RandomPointNear(perception.LastKnownPosition, searchRadius, out Vector3 next))
                GoTo(next, walkSpeed * 1.3f);
            return;
        }

        if (!agent.pathPending && (!agent.hasPath || HasArrived()))
        {
            StartWaiting(Random.Range(1.5f, 3f), transform.eulerAngles.y);
            scanTimer = 0.5f;
        }
    }

    bool RandomPointNear(Vector3 center, float radius, out Vector3 point)
    {
        for (int i = 0; i < 6; i++)
        {
            Vector2 r = Random.insideUnitCircle * radius;
            Vector3 candidate = center + new Vector3(r.x, 0f, r.y);
            if ((candidate - PostPosition).magnitude > leashDistance) continue;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }
        point = center;
        return false;
    }

    //Vuelve a lo que estaba haciendo antes (su ruta, su puesto o escoltar al jefe)
    void ReturnToDuty()
    {
        State = dutyState;
        waiting = false;
        if (State == EnemyState.Patrullando)
        {
            routeIndex = route.Closest(transform.position);
            GoTo(route.GetPoint(routeIndex).position, walkSpeed);
        }
        else if (State == EnemyState.Vigilando)
        {
            StartWaiting(0f, PostRotation.eulerAngles.y);
        }
    }

    void FaceTowards(Vector3 point, float speedMultiplier)
    {
        Quaternion target = Quaternion.Euler(0f, YawTowards(point), 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * speedMultiplier * Time.deltaTime);
    }

    float YawTowards(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        dir.y = 0f;
        return dir.sqrMagnitude < 0.0001f ? transform.eulerAngles.y : Quaternion.LookRotation(dir).eulerAngles.y;
    }

    // ---------- Vigilar ----------

    void UpdateGuard()
    {
        //Si se ha movido de su puesto, vuelve; al llegar, vigila mirando alrededor
        if ((transform.position - PostPosition).sqrMagnitude > 0.5f * 0.5f)
        {
            if (!agent.hasPath || (agent.destination - PostPosition).sqrMagnitude > 0.25f) GoTo(PostPosition, walkSpeed);
            return;
        }
        if (agent.hasPath) agent.ResetPath();
        LookAround();
    }

    // ---------- Patrulla ----------

    void UpdatePatrol()
    {
        if (waiting)
        {
            LookAround();
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                routeIndex = route.Next(routeIndex, ref routeDirection);
                GoTo(route.GetPoint(routeIndex).position, walkSpeed);
            }
            return;
        }

        if (HasArrived())
        {
            Transform point = route.GetPoint(routeIndex);
            StartWaiting(Random.Range(route.waitTime.x, route.waitTime.y), point.eulerAngles.y);
        }
    }

    // ---------- Escolta ----------

    void UpdateEscort()
    {
        //Si el jefe muere, se queda vigilando donde esta
        if (leader == null || !leader.isActiveAndEnabled || (leaderHealth != null && leaderHealth.IsDead))
        {
            PostPosition = transform.position;
            PostRotation = transform.rotation;
            State = EnemyState.Vigilando;
            dutyState = EnemyState.Vigilando;
            StartWaiting(0f, transform.eulerAngles.y);
            return;
        }

        //Si el jefe entra en combate, su escolta tambien
        if (leader.State == EnemyState.Combate && perception != null && leader.perception != null)
        {
            perception.Alert(leader.perception.LastKnownPosition, false);
            return;
        }

        Vector3 slot = leader.transform.position + leader.transform.rotation * followOffset;
        if (NavMesh.SamplePosition(slot, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) slot = hit.position;
        float distance = Vector3.Distance(Flat(transform.position), Flat(slot));

        repathTimer -= Time.deltaTime;
        if (distance > 0.6f)
        {
            if (repathTimer <= 0f)
            {
                repathTimer = 0.25f;
                float speed = distance > catchUpDistance ? runSpeed : Mathf.Max(walkSpeed, leader.agent.velocity.magnitude * 1.1f);
                GoTo(slot, speed);
            }
            waiting = false;
            return;
        }

        //En su sitio: mira hacia donde mira el jefe (girado un poco hacia su lado) y vigila
        if (agent.hasPath) agent.ResetPath();
        if (!waiting) StartWaiting(0f, leader.transform.eulerAngles.y + Mathf.Sign(followOffset.x) * 25f);
        baseYaw = leader.transform.eulerAngles.y + Mathf.Sign(followOffset.x) * 25f;
        LookAround();
    }

    EnemyController FindLeader()
    {
        EnemyController best = null;
        float bestDistance = float.MaxValue;
        foreach (EnemyController e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (e == this || e.role != EnemyRole.Jefe) continue;
            float d = (e.transform.position - transform.position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = e;
            }
        }
        return best;
    }

    // ---------- Utilidades ----------

    void GoTo(Vector3 destination, float speed)
    {
        agent.speed = speed;
        agent.SetDestination(destination);
    }

    bool HasArrived()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
    }

    //Empieza a esperar en el sitio mirando hacia 'yaw'
    void StartWaiting(float duration, float yaw)
    {
        waiting = true;
        waitTimer = duration;
        baseYaw = yaw;
        lookYaw = yaw;
        scanTimer = Random.Range(scanPause.x, scanPause.y);
    }

    //Quieto: gira despacio para mirar a un lado y a otro de la direccion que vigila
    void LookAround()
    {
        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = Random.Range(scanPause.x, scanPause.y);
            //A veces vuelve a mirar al frente
            lookYaw = baseYaw + (Random.value < 0.3f ? 0f : Random.Range(-scanAngle, scanAngle));
        }
        Quaternion target = Quaternion.Euler(0f, lookYaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * 0.5f * Time.deltaTime);
    }

    //Blend Tree del guardabosques: 0 = reposo, 1 = caminar, 2 = correr.
    //La animacion se acelera o frena para que los pies no patinen a la velocidad real del enemigo.
    void UpdateAnimation()
    {
        float velocity = agent.velocity.magnitude;
        float animSpeed = velocity <= walkSpeed
            ? velocity / walkSpeed
            : 1f + (velocity - walkSpeed) / Mathf.Max(runSpeed - walkSpeed, 0.01f);
        animator.SetFloat(SpeedHash, animSpeed, speedDampTime, Time.deltaTime);

        float blend = Mathf.Clamp(animator.GetFloat(SpeedHash), 0f, 2f);
        if (blend < 0.1f)
        {
            animator.speed = 1f;
            return;
        }
        float natural = blend <= 1f ? walkAnimSpeed * blend : Mathf.Lerp(walkAnimSpeed, runAnimSpeed, blend - 1f);
        animator.speed = Mathf.Clamp(velocity / Mathf.Max(natural, 0.01f), 0.7f, 1.8f);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    //Vuelve a su puesto caminando (lo usara la busqueda en las siguientes fases)
    public void ReturnToPost()
    {
        if (!agent.isOnNavMesh) return;
        GoTo(PostPosition, walkSpeed);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 p = Application.isPlaying ? PostPosition : transform.position;
        Gizmos.DrawWireSphere(p, 0.4f);
        Gizmos.DrawRay(p + Vector3.up * 1.6f, (Application.isPlaying ? PostRotation : transform.rotation) * Vector3.forward * 1.5f);
        if (route != null)
        {
            Gizmos.color = route.gizmoColor;
            Gizmos.DrawLine(transform.position + Vector3.up, route.GetPoint(0).position + Vector3.up * 0.1f);
        }
    }
}
