using UnityEngine;

//Fogata donde descansar: al acercarse aparece "[E] Descansar junto al fuego" y se puede esperar
//hasta la noche o hasta el dia. El menu y el fundido a negro los muestra TimeHud.
public class RestPoint : MonoBehaviour
{
    [Tooltip("Distancia para poder descansar")]
    public float radius = 2.8f;
    [Tooltip("Hora a la que se despierta al esperar la noche / el dia")]
    public float nightHour = 21f;
    public float dayHour = 8f;

    private static playerController player;

    //Fogata junto a la que esta el jugador ahora (o null)
    public static RestPoint Current { get; private set; }

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<playerController>();
        if (player == null) return;

        bool near = Vector3.Distance(player.transform.position, transform.position) <= radius;
        if (near) Current = this;
        else if (Current == this) Current = null;
    }

    void OnDisable()
    {
        if (Current == this) Current = null;
    }

    //No se puede descansar con enemigos buscandote
    public static bool EnemiesAlerted()
    {
        foreach (var e in EnemyPerception.All)
        {
            if (!e.IsDead && e.IsAlerted) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.7f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
