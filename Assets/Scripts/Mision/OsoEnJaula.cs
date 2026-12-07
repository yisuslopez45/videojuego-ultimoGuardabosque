using System.Collections;
using UnityEngine;
using UnityEngine.AI;

//Oso encerrado en una jaula del fuerte. Mientras esta dentro se sienta, se levanta, se gira y ruge de vez
//en cuando. Al abrir la jaula sale por la puerta, corre hasta el punto de huida (fuera del fuerte) y, cuando
//el jugador ya no lo ve, vuelve a la zona de los osos como un oso salvaje mas (OsoController).
//El NavMeshAgent y el OsoController deben estar desactivados en el prefab: este script los activa al liberarlo.
[RequireComponent(typeof(OsoController))]
public class OsoEnJaula : MonoBehaviour
{
    [HideInInspector] public JaulaOsos jaula;

    [Header("Dentro de la jaula")]
    [Tooltip("Segundos minimo y maximo entre cambios de postura (sentado / de pie)")]
    public Vector2 posturaIntervalo = new Vector2(6f, 14f);
    [Tooltip("Segundos minimo y maximo entre rugidos")]
    public Vector2 rugidoIntervalo = new Vector2(14f, 32f);
    [Tooltip("Velocidad de giro cuando se da la vuelta dentro de la jaula (grados/s)")]
    public float velocidadGiro = 50f;

    [Header("Huida")]
    [Tooltip("Si el jugador esta mas cerca que esto (o lo esta mirando) espera antes de volver al bosque")]
    public float distanciaParaDesaparecer = 30f;

    public bool Liberado { get; private set; }

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int SentadoHash = Animator.StringToHash("Sentado");

    private OsoController controller;
    private NavMeshAgent agent;
    private Animator animator;
    private AudioSource audioSource;
    private Renderer[] renderers;
    private Transform player;

    private float posturaTimer, rugidoTimer;
    private float yawObjetivo;
    private float lastRoar = -100f;

    void Awake()
    {
        controller = GetComponent<OsoController>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();
        renderers = GetComponentsInChildren<Renderer>();
        controller.enabled = false;
        agent.enabled = false;
    }

    void Start()
    {
        var p = FindFirstObjectByType<playerController>();
        if (p != null) player = p.transform;
        yawObjetivo = transform.eulerAngles.y;
        posturaTimer = Random.Range(0f, posturaIntervalo.y);
        rugidoTimer = Random.Range(rugidoIntervalo.x, rugidoIntervalo.y);
        animator.SetBool(SentadoHash, Random.value < 0.6f);
    }

    void Update()
    {
        if (Liberado) return;

        //Cambia de postura y a veces se da la vuelta, siempre sin salir de su sitio
        posturaTimer -= Time.deltaTime;
        if (posturaTimer <= 0f)
        {
            posturaTimer = Random.Range(posturaIntervalo.x, posturaIntervalo.y);
            bool sentado = Random.value < 0.55f;
            animator.SetBool(SentadoHash, sentado);
            if (!sentado) yawObjetivo = transform.eulerAngles.y + Random.Range(-70f, 70f);
        }
        float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, yawObjetivo, velocidadGiro * Time.deltaTime);
        bool girando = Mathf.Abs(Mathf.DeltaAngle(yaw, yawObjetivo)) > 1f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        animator.SetFloat(SpeedHash, girando ? 0.4f : 0f, 0.2f, Time.deltaTime);

        rugidoTimer -= Time.deltaTime;
        if (rugidoTimer <= 0f)
        {
            rugidoTimer = Random.Range(rugidoIntervalo.x, rugidoIntervalo.y);
            Roar();
        }
    }

    // ---------- Liberacion ----------

    public void Liberar(Vector3 salida, Vector3 huida)
    {
        if (Liberado) return;
        Liberado = true;
        StartCoroutine(Huir(salida, huida));
    }

    IEnumerator Huir(Vector3 salida, Vector3 huida)
    {
        animator.SetBool(SentadoHash, false);
        yield return new WaitForSeconds(0.5f);
        Roar();

        //Se gira hacia la puerta
        Vector3 to = salida - transform.position;
        to.y = 0f;
        Quaternion mirar = Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : transform.forward);
        while (Quaternion.Angle(transform.rotation, mirar) > 3f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, mirar, 160f * Time.deltaTime);
            animator.SetFloat(SpeedHash, 0.5f, 0.15f, Time.deltaTime);
            yield return null;
        }

        //Sale caminando por la puerta (fuera del NavMesh, la jaula no esta horneada por dentro)
        Vector3 suelo = salida;
        if (NavMesh.SamplePosition(salida, out NavMeshHit hit, 2f, NavMesh.AllAreas)) suelo = hit.position;
        Vector3 inicio = transform.position;
        float distancia = Vector3.Distance(Flat(inicio), Flat(suelo));
        float velocidad = controller.walkSpeed * 1.3f;
        for (float d = 0f; d < distancia; d += velocidad * Time.deltaTime)
        {
            transform.position = Vector3.Lerp(inicio, suelo, d / distancia);
            transform.rotation = mirar;
            animator.SetFloat(SpeedHash, 1.1f, 0.15f, Time.deltaTime);
            yield return null;
        }

        //Fuera de la jaula: corre por el NavMesh del fuerte hasta el punto de huida
        agent.enabled = true;
        agent.Warp(suelo);
        agent.speed = controller.runSpeed;
        agent.SetDestination(huida);
        float limite = 60f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            UpdateRunAnimation();
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 1.5f) break;
            yield return null;
        }

        //Llega al bosque: cuando el jugador no lo ve, vuelve a la zona de los osos
        agent.ResetPath();
        float espera = 0f;
        while (Cerca() || (Visible() && espera < 25f))
        {
            espera += Time.deltaTime;
            animator.SetFloat(SpeedHash, 0f, 0.2f, Time.deltaTime);
            yield return null;
        }
        VolverAlBosque();
    }

    void VolverAlBosque()
    {
        var zona = controller.zona != null ? controller.zona : FindFirstObjectByType<ZonaOsos>();
        if (zona != null && zona.RandomPoint(out Vector3 punto))
        {
            agent.Warp(punto);
            controller.zona = zona;
            controller.enabled = true;  //desde aqui se comporta como cualquier oso salvaje
            enabled = false;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    bool Cerca() => player != null && Vector3.Distance(player.position, transform.position) < distanciaParaDesaparecer;

    //Lo esta viendo alguna camara (si tarda mucho en dejar de verse, se va igualmente)
    bool Visible()
    {
        foreach (var r in renderers) if (r != null && r.isVisible) return true;
        return false;
    }

    void UpdateRunAnimation()
    {
        float v = agent.velocity.magnitude;
        float w = controller.walkSpeed, r = controller.runSpeed;
        float anim = v <= w ? v / w : 1f + (v - w) / (r - w);
        animator.SetFloat(SpeedHash, anim, 0.1f, Time.deltaTime);
    }

    void Roar()
    {
        if (controller.rugido == null || audioSource == null || Time.time - lastRoar < 4f) return;
        lastRoar = Time.time;
        audioSource.pitch = 1f + Random.Range(-controller.pitchVariation, controller.pitchVariation);
        audioSource.PlayOneShot(controller.rugido);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
