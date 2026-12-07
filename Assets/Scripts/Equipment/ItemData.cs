using UnityEngine;

public enum ItemType
{
    Arma,
    Accesorio
}

//Parte del cuerpo donde se coloca el objeto
public enum EquipSlot
{
    ManoDerecha,
    Cabeza,
    Espalda,
    Pecho,
    Cintura
}

//Datos de un objeto equipable (arma o accesorio).
//Para añadir uno nuevo: clic derecho en Project > Create > Guardabosque > Objeto equipable
[CreateAssetMenu(menuName = "Guardabosque/Objeto equipable", fileName = "NuevoObjeto")]
public class ItemData : ScriptableObject
{
    public string displayName;
    public ItemType type;
    public EquipSlot slot;
    public Sprite icon;
    [Tooltip("Icono de perfil para la rueda de armas (si esta vacio se usa 'icon')")]
    public Sprite wheelIcon;
    public GameObject prefab;

    [Header("Colocacion respecto al hueso del slot")]
    public Vector3 positionOffset;
    public Vector3 rotationOffset;

    [Header("Solo armas")]
    public bool twoHanded;
    [Range(0.3f, 1f)]
    public float moveSpeedMultiplier = 1f;

    [Header("Disparo")]
    public float damage = 25f;
    public float range = 80f;
    [Tooltip("Disparos por segundo")]
    public float fireRate = 2f;
    public int magazineSize = 6;
    [Tooltip("Municion de reserva al empezar")]
    public int startingReserve = 30;
    public float reloadTime = 1.5f;
    [Tooltip("Dispersion en grados sin apuntar / apuntando")]
    public float hipSpread = 4f;
    public float aimSpread = 0.5f;
    [Tooltip("Fuerza aplicada a los objetos con Rigidbody")]
    public float impactForce = 8f;
    [Tooltip("Radio de explosion (0 = sin explosion)")]
    public float explosionRadius = 0f;
    [Tooltip("Campo de vision de la camara al apuntar")]
    public float aimFov = 45f;
    [Tooltip("Retroceso: grados que sube la camara en cada disparo")]
    public float recoil = 2f;
    [Tooltip("Distancia a la que los enemigos oyen el disparo (cerca dan la alarma, lejos van a mirar)")]
    public float noiseRadius = 40f;

    [Header("Sonidos")]
    public AudioClip shotSound;
    [Tooltip("Volumen del disparo de esta arma (1 = original; mas de 1 lo amplifica, demasiado puede distorsionar)")]
    [Range(0f, 4f)] public float shotVolume = 1f;
    public AudioClip reloadSound;
    [Tooltip("Segundos desde que empieza la recarga hasta que suena (para que coincida con la animacion)")]
    public float reloadSoundDelay = 0f;

    [Header("Mira telescopica (armas de largo alcance)")]
    [Tooltip("Al apuntar se mira por el catalejo: la mira ocupa toda la pantalla")]
    public bool hasScope;
    [Tooltip("Campo de vision al entrar en la mira (menor = mas aumentos)")]
    public float scopeFov = 10f;
    [Tooltip("Limites de zoom con la rueda del raton")]
    public float scopeMinFov = 5f;
    public float scopeMaxFov = 16f;
    [Tooltip("Segundos apuntando antes de mirar por el catalejo")]
    public float scopeDelay = 0.2f;
    [Tooltip("Dispersion en grados mirando por el catalejo")]
    public float scopeSpread = 0f;
    [Tooltip("Balanceo del pulso en grados (Shift lo reduce mientras dura la respiracion)")]
    public float scopeSway = 0.35f;

    [Header("Arma blanca (cuerpo a cuerpo)")]
    [Tooltip("El clic izquierdo da una estocada en lugar de disparar: no usa municion ni se apunta. " +
             "Usa 'damage' como daño de la estocada, 'range' como alcance en metros, 'fireRate' como estocadas por segundo, " +
             "'shotSound' como silbido de la hoja y 'noiseRadius' como el ruido que hace")]
    public bool isMelee;
    [Tooltip("Segundos desde que empieza la estocada hasta que la hoja golpea (fotograma de la animacion)")]
    public float meleeHitTime = 0.3f;
    [Tooltip("Radio de la zona de golpe delante del jugador")]
    public float meleeRadius = 0.7f;
    [Tooltip("Sonido de la hoja al alcanzar a alguien")]
    public AudioClip hitSound;
    [Tooltip("Remate silencioso por la espalda (o a un enemigo dormido): animacion de la capa de brazos")]
    public AnimationClip animRemate;
    [Tooltip("Segundo del remate en el que la hoja entra y el enemigo cae")]
    public float takedownHitTime = 0.7f;

    [Header("Animaciones (solo armas)")]
    public AnimationClip animReposo;
    public AnimationClip animCaminar;
    public AnimationClip animApuntar;
    [Tooltip("El disparo ocurre poco despues del inicio del clip (fotograma 6-8)")]
    public AnimationClip animDisparar;
    [Tooltip("Se acelera o frena para que dure exactamente reloadTime")]
    public AnimationClip animRecargar;
    [Tooltip("Giro del torso (hueso Spine) respecto al personaje en la pose de apuntar. " +
             "Se calcula con el menu Guardabosque > Calcular torso de apuntado de las armas")]
    public Vector3 aimChestRotation;
}
