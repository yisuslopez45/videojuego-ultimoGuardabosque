using System.Collections;
using UnityEngine;
using UnityEngine.AI;

//Ataques con arma blanca (el cuchillo).
// · Estocada: clic izquierdo; golpea lo que tenga delante a corta distancia. Hace muy poco ruido.
// · Remate silencioso: si hay un enemigo de espaldas que no te ha descubierto (o dormido) a menos de
//   'takedownDistance', el clic lo elimina de un golpe sin que los demas se enteren. El HUD avisa cuando se puede.
//WeaponShooter le pasa el clic cuando el arma en la mano es un arma blanca (ItemData.isMelee).
public class MeleeAttack : MonoBehaviour
{
    public PlayerEquipment equipment;
    public WeaponAnimator weaponAnimator;
    public playerController player;
    public CamaraController cameraController;
    public LayerMask hitMask = ~0;

    [Header("Remate silencioso")]
    [Tooltip("Distancia maxima al enemigo para poder rematarlo")]
    public float takedownDistance = 1.8f;
    [Tooltip("Angulo maximo entre la espalda del enemigo y el jugador (0 = justo detras)")]
    public float takedownBackAngle = 75f;
    [Tooltip("Angulo maximo entre hacia donde mira la camara y el enemigo")]
    public float takedownViewAngle = 75f;
    [Tooltip("Distancia a la que se coloca el jugador detras de la victima")]
    public float takedownOffset = 0.42f;
    [Tooltip("Segundos que dura el remate (el jugador no se puede mover mientras)")]
    public float takedownDuration = 1.9f;

    [Header("Sonido")]
    [Range(0f, 1f)] public float volume = 0.9f;

    //Se lanza en cada eliminacion silenciosa (la mision lo cuenta para el resumen final)
    public static event System.Action OnTakedown;

    public bool IsBusy { get; private set; }
    //Enemigo al que se puede rematar ahora mismo (el HUD muestra el aviso)
    public EnemyHealth TakedownTarget { get; private set; }
    //El objetivo esta dormido (el aviso cambia de texto)
    public bool TargetAsleep { get; private set; }

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    private AudioSource source;
    private CharacterController body;
    private float nextAttackTime;
    private readonly Collider[] overlap = new Collider[32];

    void Start()
    {
        var go = new GameObject("SonidoCuchillo");
        go.transform.SetParent(player.transform, false);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        body = player.GetComponent<CharacterController>();
    }

    //Pies del jugador: el pivote del jugador esta en el centro de su capsula, no en el suelo
    Vector3 Feet()
    {
        Vector3 p = player.transform.position;
        if (body != null) p.y = body.bounds.min.y;
        return p;
    }

    void Update()
    {
        ItemData weapon = equipment.CurrentWeapon;
        bool ready = weapon != null && weapon.isMelee && !IsBusy && !player.AnyInputBlocked;
        bool asleep = false;
        TakedownTarget = ready ? FindTakedownTarget(out asleep) : null;
        TargetAsleep = TakedownTarget != null && asleep;
    }

    // ---------- Ataque (lo llama WeaponShooter con el clic) ----------

    //Devuelve true si empezo una estocada (WeaponShooter gira al jugador hacia la camara)
    public bool Attack(ItemData weapon)
    {
        if (IsBusy || Time.time < nextAttackTime) return false;
        if (TakedownTarget != null)
        {
            StartCoroutine(Takedown(weapon, TakedownTarget, TargetAsleep));
            return false;
        }
        nextAttackTime = Time.time + 1f / Mathf.Max(weapon.fireRate, 0.01f);
        weaponAnimator.PlayFire();
        Play(weapon.shotSound, 0.8f);
        StartCoroutine(StabHit(weapon));
        return true;
    }

    IEnumerator StabHit(ItemData weapon)
    {
        yield return new WaitForSeconds(weapon.meleeHitTime);
        if (equipment.CurrentWeapon != weapon || player.ControlsLocked) yield break;

        Transform pt = player.transform;
        Vector3 origin = Feet() + Vector3.up * 1.1f;
        Vector3 forward = pt.forward;
        Vector3 center = origin + forward * (weapon.range * 0.55f);
        float radius = Mathf.Max(weapon.meleeRadius, weapon.range * 0.5f);
        int count = Physics.OverlapSphereNonAlloc(center, radius, overlap, hitMask, QueryTriggerInteraction.Ignore);

        IDamageable best = null;
        Collider bestCollider = null;
        Vector3 bestPoint = center;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider c = overlap[i];
            if (c.transform.IsChildOf(pt)) continue;
            var damageable = c.GetComponentInParent<IDamageable>();
            if (damageable == null) continue;
            Vector3 point = c is MeshCollider mesh && !mesh.convex ? c.bounds.ClosestPoint(origin) : c.ClosestPoint(origin);
            Vector3 toPoint = point - origin;
            float distance = toPoint.magnitude;
            if (distance > weapon.range) continue;
            Vector3 flat = Vector3.ProjectOnPlane(toPoint, Vector3.up);
            if (flat.sqrMagnitude > 0.01f && Vector3.Angle(forward, flat) > 70f) continue;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = damageable;
                bestCollider = c;
                bestPoint = point;
            }
        }
        if (best == null) yield break;

        best.TakeDamage(weapon.damage, bestPoint, forward);
        if (bestCollider.attachedRigidbody != null)
            bestCollider.attachedRigidbody.AddForceAtPosition(forward * weapon.impactForce, bestPoint, ForceMode.Impulse);
        Play(weapon.hitSound, 1f);
        //Un golpe se oye solo muy cerca
        EnemyPerception.ReportNoise(pt.position, weapon.noiseRadius);
    }

    // ---------- Remate silencioso ----------

    EnemyHealth FindTakedownTarget(out bool asleep)
    {
        asleep = false;
        Transform pt = player.transform;
        Vector3 view = Vector3.ProjectOnPlane(cameraController.transform.forward, Vector3.up).normalized;
        EnemyHealth best = null;
        float bestDistance = takedownDistance;

        Vector3 feet = Feet();
        foreach (EnemyPerception enemy in EnemyPerception.All)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead) continue;
            Vector3 to = enemy.transform.position - feet;
            if (Mathf.Abs(to.y) > 1.2f) continue;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > bestDistance || distance < 0.05f) continue;
            Vector3 dir = to / distance;
            if (Vector3.Angle(view, dir) > takedownViewAngle) continue;

            bool sleeping = enemy.IsAsleep;
            if (!sleeping)
            {
                //Solo si no te ha descubierto y estas a su espalda
                if (enemy.IsAlerted || enemy.CanSeePlayer) continue;
                Vector3 enemyForward = Vector3.ProjectOnPlane(enemy.transform.forward, Vector3.up).normalized;
                if (Vector3.Angle(enemyForward, dir) > takedownBackAngle) continue;
            }

            var health = enemy.GetComponent<EnemyHealth>();
            if (health == null || health.IsDead) continue;
            best = health;
            bestDistance = distance;
            asleep = sleeping;
        }
        return best;
    }

    IEnumerator Takedown(ItemData weapon, EnemyHealth victim, bool asleep)
    {
        IsBusy = true;
        TakedownTarget = null;
        player.InputBlocked = true;
        //El remate por la espalda se hace de pie; al que duerme se le apuñala agachado si se llega agachado
        player.ForceStand = !asleep;

        //La victima se queda quieta y deja de vigilar (los demas no se enteran)
        var perception = victim.GetComponent<EnemyPerception>();
        if (perception != null) perception.enabled = false;
        if (!asleep)
        {
            var controller = victim.GetComponent<EnemyController>();
            if (controller != null) controller.enabled = false;
            var victimAnimator = victim.GetComponentInChildren<Animator>();
            if (victimAnimator != null) victimAnimator.SetFloat(SpeedHash, 0f);
        }
        var agent = victim.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        foreach (Collider c in victim.GetComponents<Collider>()) c.enabled = false;

        //El jugador se coloca a su espalda (o junto al que duerme) mirandolo
        Transform pt = player.transform;
        Transform vt = victim.transform;
        Vector3 targetPos = pt.position;
        Quaternion targetRot;
        if (asleep)
        {
            Vector3 to = vt.position - pt.position;
            to.y = 0f;
            targetRot = Quaternion.LookRotation(to.sqrMagnitude > 0.001f ? to : pt.forward);
        }
        else
        {
            Vector3 back = Vector3.ProjectOnPlane(vt.forward, Vector3.up).normalized;
            targetPos = vt.position - back * takedownOffset;
            targetPos.y = pt.position.y;
            targetRot = Quaternion.LookRotation(back);
        }
        var cc = player.GetComponent<CharacterController>();
        Vector3 startPos = pt.position;
        Quaternion startRot = pt.rotation;
        const float approach = 0.2f;
        for (float t = 0f; t < approach; t += Time.deltaTime)
        {
            float k = t / approach;
            Vector3 p = Vector3.Lerp(startPos, targetPos, k);
            Vector3 delta = p - pt.position;
            delta.y = 0f;
            if (cc != null && cc.enabled) cc.Move(delta);
            else pt.position += delta;
            pt.rotation = Quaternion.Slerp(startRot, targetRot, k);
            yield return null;
        }
        pt.rotation = targetRot;

        if (asleep) weaponAnimator.PlayFire();
        else weaponAnimator.PlayTakedown();
        Play(weapon.shotSound, 0.5f);

        float hitTime = asleep ? weapon.meleeHitTime : weapon.takedownHitTime;
        float duration = asleep ? Mathf.Max(hitTime + 0.5f, 0.9f) : takedownDuration;
        bool killed = false;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            pt.rotation = targetRot;
            if (!killed && t >= hitTime)
            {
                killed = true;
                Play(weapon.hitSound, 1f);
                Kill(victim, targetRot);
            }
            yield return null;
        }
        if (!killed) Kill(victim, targetRot);

        player.ForceStand = false;
        player.InputBlocked = false;
        IsBusy = false;
    }

    //Muerte silenciosa: sin el controlador activo el golpe no da la alarma a los demas
    //(se desactiva justo antes para que el que duerme no llegue a levantarse)
    static void Kill(EnemyHealth victim, Quaternion rot)
    {
        var controller = victim.GetComponent<EnemyController>();
        if (controller != null) controller.enabled = false;
        Transform vt = victim.transform;
        victim.TakeDamage(victim.Health + 1f, vt.position + Vector3.up * 1.1f, rot * Vector3.forward);
        OnTakedown?.Invoke();
    }

    void Play(AudioClip clip, float gain)
    {
        if (clip == null || source == null) return;
        source.pitch = 1f + Random.Range(-0.06f, 0.06f);
        source.PlayOneShot(clip, volume * gain);
    }
}
