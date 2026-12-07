using System;
using System.Collections;
using UnityEngine;

//Vida del guardabosques. Recibe los disparos de los enemigos (IDamageable), se regenera poco a poco
//si pasa un rato sin recibir daño y, al llegar a cero, cae, espera unos segundos y reaparece.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    [Tooltip("Segundos sin recibir daño antes de empezar a recuperar vida")]
    public float regenDelay = 6f;
    [Tooltip("Vida que recupera por segundo")]
    public float regenRate = 8f;
    [Tooltip("Segundos en el suelo antes de reaparecer")]
    public float respawnDelay = 3f;
    [Tooltip("Sacudida de la camara al recibir un disparo (grados)")]
    public float hitShake = 1.5f;

    public float Health { get; private set; }
    public bool IsDead { get; private set; }

    //Avisos para el HUD
    public event Action<float> OnDamaged;   //daño recibido
    public event Action OnDied;
    public event Action OnRespawned;

    static readonly int DieHash = Animator.StringToHash("Morir");
    static readonly int LocomotionHash = Animator.StringToHash("BaseAnimation");

    private playerController player;
    private Animator animator;
    private CamaraController cameraController;
    private float lastDamageTime = -999f;

    void Awake()
    {
        Health = maxHealth;
        player = GetComponent<playerController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        cameraController = FindFirstObjectByType<CamaraController>();
    }

    void Update()
    {
        if (IsDead || Health >= maxHealth) return;
        if (Time.time - lastDamageTime >= regenDelay)
            Health = Mathf.Min(maxHealth, Health + regenRate * Time.deltaTime);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (IsDead || amount <= 0f) return;
        Health = Mathf.Max(0f, Health - amount);
        lastDamageTime = Time.time;
        if (cameraController != null) cameraController.AddRecoil(hitShake);
        OnDamaged?.Invoke(amount);
        if (Health <= 0f) StartCoroutine(DieAndRespawn());
    }

    IEnumerator DieAndRespawn()
    {
        IsDead = true;
        //Sin moverse, saltar, agacharse ni disparar hasta reaparecer; se cierran la rueda y el inventario
        if (player != null) player.ControlsLocked = true;
        var wheel = FindFirstObjectByType<WeaponWheelUI>();
        if (wheel != null && wheel.IsOpen) wheel.Close(false);
        var inventory = FindFirstObjectByType<InventoryUI>();
        if (inventory != null && inventory.IsOpen) inventory.Close();
        animator.SetTrigger(DieHash);
        OnDied?.Invoke();

        yield return new WaitForSeconds(respawnDelay);

        //Reaparece en su punto de inicio, de pie y con la vida llena
        if (player != null) player.Die();
        animator.ResetTrigger(DieHash);
        animator.Play(LocomotionHash, 0, 0f);
        Health = maxHealth;
        IsDead = false;
        if (player != null) player.ControlsLocked = false;
        OnRespawned?.Invoke();
    }
}
