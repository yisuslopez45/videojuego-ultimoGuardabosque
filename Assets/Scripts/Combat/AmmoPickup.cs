using UnityEngine;

//Municion que se puede recoger: va en el arma que suelta un enemigo al morir.
//Al acercarse el guardabosques, suma balas de reserva para ese tipo de arma y desaparece.
public class AmmoPickup : MonoBehaviour
{
    public ItemData weapon;
    public int amount = 6;
    [Tooltip("Distancia a la que se recoge al pasar")]
    public float pickupRadius = 1.6f;

    private static WeaponShooter shooter;

    void Update()
    {
        if (weapon == null) return;
        if (shooter == null) shooter = FindFirstObjectByType<WeaponShooter>();
        if (shooter == null || shooter.player == null) return;

        Vector3 delta = shooter.player.transform.position - transform.position;
        delta.y *= 0.5f;    //algo de margen en altura (el arma esta en el suelo y el jugador de pie)
        if (delta.magnitude > pickupRadius) return;

        shooter.AddReserveAmmo(weapon, amount);
        HudUI.ShowMessage("+" + amount + " munición de " + weapon.displayName);
        Destroy(gameObject);
    }
}
