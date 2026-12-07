using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

//Vida de un enemigo. Recibe los disparos del jugador (IDamageable), parpadea en rojo
//y al llegar a cero cae al suelo (animacion de muerte), suelta el arma y deja de moverse.
public class EnemyHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public Color hitColor = new Color(1f, 0.35f, 0.3f);
    [Tooltip("Segundos que el cuerpo queda en el suelo antes de desaparecer (0 = se queda)")]
    public float corpseTime = 0f;
    [Tooltip("Municion que deja su arma al caer, en cargadores (0 = no deja municion)")]
    public float ammoDropMagazines = 2f;

    public float Health { get; private set; }
    public bool IsDead { get; private set; }

    //Avisos para la IA (fase 3: reaccionar al recibir un disparo) y para otros sistemas
    public event Action<Vector3> OnDamaged;     //direccion del disparo
    public event Action OnDied;

    static readonly int DieHash = Animator.StringToHash("Morir");
    static readonly int AsleepHash = Animator.StringToHash("Dormido");

    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private Animator animator;

    void Awake()
    {
        Health = maxHealth;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (IsDead) return;
        //Se mira antes de avisar del daño: la reaccion al golpe lo despierta
        var perception = GetComponent<EnemyPerception>();
        bool wasAsleep = perception != null && perception.IsAsleep;
        Health -= amount;
        StopCoroutine(nameof(Flash));
        StartCoroutine(nameof(Flash));
        OnDamaged?.Invoke(hitDirection);
        if (Health <= 0f) Die(wasAsleep);
    }

    void Die(bool asleep)
    {
        Health = 0f;
        IsDead = true;

        //Si estaba dormido se queda tumbado; si no, cae al suelo
        if (!asleep) animator.SetTrigger(DieHash);

        //Suelta el arma (cae con fisica); el jugador puede recogerla para conseguir municion
        var equipment = GetComponent<PlayerEquipment>();
        if (equipment != null)
        {
            ItemData weapon = equipment.CurrentWeapon;
            GameObject dropped = equipment.DropWeapon();
            if (dropped != null && weapon != null && ammoDropMagazines > 0f)
            {
                var pickup = dropped.AddComponent<AmmoPickup>();
                pickup.weapon = weapon;
                //Minimo 4 balas, para que las armas de un solo tiro (mosquete, cañon) tambien den algo util
                pickup.amount = Mathf.Max(4, Mathf.RoundToInt(weapon.magazineSize * ammoDropMagazines));
            }
        }

        //Deja de moverse y de bloquear el paso / los disparos
        var agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        var controller = GetComponent<EnemyController>();
        if (controller != null) controller.enabled = false;
        //Desactivar el controlador lo despierta: el que dormia sigue tumbado
        if (asleep) animator.SetBool(AsleepHash, true);

        OnDied?.Invoke();
        if (corpseTime > 0f) Destroy(gameObject, corpseTime);
    }

    IEnumerator Flash()
    {
        block.Clear();
        block.SetColor("_BaseColor", hitColor);
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(block);
        yield return new WaitForSeconds(0.08f);
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(null);
    }
}
