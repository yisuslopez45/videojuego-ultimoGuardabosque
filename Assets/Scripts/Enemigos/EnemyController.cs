using UnityEngine;
using UnityEngine.AI;

//Papel de cada enemigo dentro de la base
public enum EnemyRole
{
    Patrulla,   //recorre una ruta de puntos (fase 2)
    Guardia,    //vigila un puesto fijo
    Vigia,      //puesto fijo en lo alto de una torre
    Jefe,       //se queda en su zona de la base
    Escolta     //acompaña al jefe (fase 2)
}

//Cerebro del enemigo. En la fase 1 se queda en su puesto y mueve las animaciones segun
//la velocidad del NavMeshAgent; las fases 2-4 añaden patrulla, deteccion y combate.
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyController : MonoBehaviour
{
    public EnemyRole role = EnemyRole.Guardia;

    [Header("Movimiento")]
    public float walkSpeed = 1.6f;
    public float runSpeed = 5.5f;
    public float speedDampTime = 0.1f;
    [Tooltip("Velocidad con la que gira para mirar hacia donde vigila al llegar a su puesto")]
    public float turnSpeed = 4f;

    //Puesto: donde empieza y hacia donde mira
    public Vector3 PostPosition { get; private set; }
    public Quaternion PostRotation { get; private set; }

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

    private NavMeshAgent agent;
    private Animator animator;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        PostPosition = transform.position;
        PostRotation = transform.rotation;
    }

    void Start()
    {
        agent.speed = walkSpeed;
        //Si el puesto no esta exactamente sobre el NavMesh (por ejemplo lo alto de una torre), se ajusta
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.Warp(hit.position);
    }

    void Update()
    {
        animator.SetBool(IsGroundedHash, true);
        UpdateAnimationSpeed();

        //Quieto en el puesto: se gira poco a poco hacia donde tiene que vigilar
        if (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.05f && agent.velocity.sqrMagnitude < 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, PostRotation, turnSpeed * Time.deltaTime);
        }
    }

    //Blend Tree del guardabosques: 0 = reposo, 1 = caminar, 2 = correr
    void UpdateAnimationSpeed()
    {
        float velocity = agent.velocity.magnitude;
        float animSpeed = velocity <= walkSpeed
            ? velocity / walkSpeed
            : 1f + (velocity - walkSpeed) / Mathf.Max(runSpeed - walkSpeed, 0.01f);
        animator.SetFloat(SpeedHash, animSpeed, speedDampTime, Time.deltaTime);
    }

    //Vuelve a su puesto caminando (lo usaran la patrulla y la busqueda en las siguientes fases)
    public void ReturnToPost()
    {
        if (!agent.isOnNavMesh) return;
        agent.speed = walkSpeed;
        agent.SetDestination(PostPosition);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 p = Application.isPlaying ? PostPosition : transform.position;
        Gizmos.DrawWireSphere(p, 0.4f);
        Gizmos.DrawRay(p + Vector3.up * 1.6f, (Application.isPlaying ? PostRotation : transform.rotation) * Vector3.forward * 1.5f);
    }
}
