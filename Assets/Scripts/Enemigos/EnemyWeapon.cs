using System.Collections;
using UnityEngine;

//Disparo de los enemigos con las mismas armas (ItemData) que el guardabosques:
//cargador y recarga con su animacion, fogonazo, trazador, impactos y sonido 3D.
//La punteria empeora con la distancia y si el jugador se mueve; hace menos daño que el jugador
//para que el combate sea justo. EnemyController le dice cuando esta apuntando al jugador.
[RequireComponent(typeof(PlayerEquipment))]
public class EnemyWeapon : MonoBehaviour
{
    [Header("Punteria")]
    [Tooltip("Segundos apuntando antes del primer disparo")]
    public float reactionTime = 0.6f;
    [Tooltip("Dispersion en grados a quemarropa")]
    public float baseSpread = 2.5f;
    [Tooltip("Dispersion extra por cada metro de distancia")]
    public float spreadPerMeter = 0.06f;
    [Tooltip("La dispersion se multiplica por esto si el jugador se esta moviendo (x2 si corre)")]
    public float movingTargetFactor = 1.4f;

    [Header("Ritmo y daño")]
    [Tooltip("Parte de la cadencia del arma que usa el enemigo (1 = tan rapido como el jugador)")]
    [Range(0.1f, 1f)] public float fireRateFactor = 0.6f;
    [Tooltip("Pausa aleatoria extra entre disparos (segundos)")]
    public float extraDelay = 0.4f;
    [Tooltip("Daño de sus disparos respecto al del arma")]
    [Range(0.1f, 1f)] public float damageFactor = 0.5f;

    [Header("Efectos")]
    public GameObject muzzleFlashPrefab;
    public GameObject impactPrefab;
    public Material tracerMaterial;
    public float tracerDuration = 0.06f;

    [Header("Sonido 3D")]
    public float soundMinDistance = 4f;
    public float soundMaxDistance = 90f;

    public bool IsReloading { get; private set; }

    private PlayerEquipment equipment;
    private WeaponAnimator weaponAnimator;
    private EnemyPerception perception;
    private ItemData weapon;
    private int magazine;
    private float nextFireTime;
    private float aimTimer;
    private AudioSource shotSource;
    private AudioSource reloadSource;
    private LineRenderer tracer;
    private float tracerTimer;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake()
    {
        equipment = GetComponent<PlayerEquipment>();
        weaponAnimator = GetComponent<WeaponAnimator>();
        perception = GetComponent<EnemyPerception>();
        shotSource = CreateSource("SonidoDisparo");
        reloadSource = CreateSource("SonidoRecarga");
        CreateTracer();
    }

    void OnEnable() { equipment.OnEquipmentChanged += HandleEquipmentChanged; }
    void OnDisable()
    {
        equipment.OnEquipmentChanged -= HandleEquipmentChanged;
        if (tracer != null) tracer.enabled = false;
    }

    void HandleEquipmentChanged()
    {
        if (equipment.CurrentWeapon == weapon) return;
        weapon = equipment.CurrentWeapon;
        magazine = weapon != null ? weapon.magazineSize : 0;
        IsReloading = false;
        StopAllCoroutines();
    }

    void Update()
    {
        if (tracer.enabled)
        {
            tracerTimer -= Time.deltaTime;
            if (tracerTimer <= 0f) tracer.enabled = false;
        }
    }

    //Lo llama EnemyController cada frame en combate: aiming = esta apuntando al jugador y lo ve
    public void Tick(bool aiming, Vector3 targetPoint, bool targetMoving, bool targetRunning)
    {
        if (weapon == null) return;
        if (!aiming)
        {
            aimTimer = 0f;
            return;
        }
        aimTimer += Time.deltaTime;
        if (IsReloading) return;
        if (magazine <= 0)
        {
            StartCoroutine(Reload());
            return;
        }
        if (aimTimer < reactionTime || Time.time < nextFireTime) return;

        float spread = baseSpread + spreadPerMeter * Vector3.Distance(transform.position, targetPoint);
        if (targetMoving) spread *= targetRunning ? movingTargetFactor * 1.5f : movingTargetFactor;
        Fire(targetPoint, spread);
    }

    void Fire(Vector3 targetPoint, float spread)
    {
        magazine--;
        nextFireTime = Time.time + 1f / Mathf.Max(weapon.fireRate * fireRateFactor, 0.01f) + Random.Range(0f, extraDelay);
        if (weaponAnimator != null) weaponAnimator.PlayFire();

        //Desde los ojos hacia el jugador, con una desviacion aleatoria dentro de un cono
        Vector3 origin = perception != null ? perception.Eye.position : transform.position + Vector3.up * 1.6f;
        Vector3 aim = (targetPoint - origin).normalized;
        Vector3 direction = Quaternion.AngleAxis(Random.Range(0f, 360f), aim) *
                            Quaternion.AngleAxis(Random.Range(0f, spread), Vector3.Cross(aim, Vector3.up).normalized) * aim;

        Vector3 endPoint = origin + direction * weapon.range;
        if (TryGetHit(origin, direction, weapon.range, out RaycastHit hit))
        {
            endPoint = hit.point;
            //Al jugador (o a objetos de la escena) les hace daño; a otros enemigos no
            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null && !(damageable is EnemyHealth))
                damageable.TakeDamage(weapon.damage * damageFactor, hit.point, direction);
            if (hit.rigidbody != null)
                hit.rigidbody.AddForceAtPosition(direction * weapon.impactForce, hit.point, ForceMode.Impulse);
            bool hitPlayer = perception != null && perception.Player != null && hit.transform.IsChildOf(perception.Player);
            if (impactPrefab != null && !hitPlayer)
                Instantiate(impactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
        }

        //Efectos desde la boca del arma
        Transform muzzle = equipment.WeaponMuzzle;
        Vector3 muzzlePos = muzzle != null ? muzzle.position : origin;
        if (muzzleFlashPrefab != null && muzzle != null)
            Instantiate(muzzleFlashPrefab, muzzlePos, Quaternion.LookRotation(endPoint - muzzlePos));
        ShowTracer(muzzlePos, endPoint);

        if (weapon.shotSound != null)
        {
            shotSource.pitch = 1f + Random.Range(-0.06f, 0.06f);
            shotSource.PlayOneShot(weapon.shotSound, weapon.shotVolume);
        }
    }

    bool TryGetHit(Vector3 origin, Vector3 direction, float range, out RaycastHit closest)
    {
        closest = default;
        float best = float.MaxValue;
        int count = Physics.RaycastNonAlloc(origin, direction, hits, range, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                closest = hits[i];
            }
        }
        return best < float.MaxValue;
    }

    IEnumerator Reload()
    {
        IsReloading = true;
        if (weaponAnimator != null) weaponAnimator.PlayReload(weapon.reloadTime);
        if (weapon.reloadSound != null)
        {
            reloadSource.clip = weapon.reloadSound;
            reloadSource.PlayDelayed(Mathf.Max(0f, weapon.reloadSoundDelay));
        }
        yield return new WaitForSeconds(weapon.reloadTime);
        magazine = weapon.magazineSize;     //los enemigos tienen municion ilimitada en reserva
        IsReloading = false;
    }

    // ---------- Utilidades ----------

    AudioSource CreateSource(string sourceName)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 1.4f;
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = soundMinDistance;
        source.maxDistance = soundMaxDistance;
        return source;
    }

    void CreateTracer()
    {
        var go = new GameObject("Trazador");
        go.transform.SetParent(transform, false);
        tracer = go.AddComponent<LineRenderer>();
        tracer.useWorldSpace = true;
        tracer.material = tracerMaterial;
        tracer.positionCount = 2;
        tracer.startWidth = 0.03f;
        tracer.endWidth = 0.01f;
        tracer.startColor = new Color(1f, 0.85f, 0.55f, 0.9f);
        tracer.endColor = new Color(1f, 0.75f, 0.4f, 0.2f);
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.enabled = false;
    }

    void ShowTracer(Vector3 from, Vector3 to)
    {
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        tracerTimer = tracerDuration;
    }
}
