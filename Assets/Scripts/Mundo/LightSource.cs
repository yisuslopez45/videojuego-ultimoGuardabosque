using System.Collections.Generic;
using UnityEngine;

//Fuego que da luz (antorcha, fogata). Se enciende al anochecer, parpadea, y sirve para el sigilo:
//de noche los enemigos solo te ven bien si estas cerca de una luz encendida (PlayerVisibility).
public class LightSource : MonoBehaviour
{
    //Todas las luces activas de la escena
    public static readonly List<LightSource> All = new List<LightSource>();

    [Tooltip("Solo encendida de noche (antorchas). Si no, siempre encendida (fogata)")]
    public bool onlyAtNight = true;
    [Tooltip("Distancia a la que ilumina al jugador lo suficiente para que le vean")]
    public float revealRadius = 7f;
    [Tooltip("Intensidad de la luz encendida")]
    public float intensity = 3f;
    [Tooltip("Cuanto varia la intensidad al parpadear (0 = luz fija)")]
    [Range(0f, 1f)] public float flicker = 0.25f;

    public bool IsLit { get; private set; }

    private Light lightComponent;
    private ParticleSystem[] flames;
    private float noiseSeed;

    void Awake()
    {
        lightComponent = GetComponentInChildren<Light>();
        flames = GetComponentsInChildren<ParticleSystem>();
        noiseSeed = Random.value * 100f;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        var cycle = DayNightCycle.Instance;
        float darkness = cycle != null ? cycle.Darkness : 0f;
        bool lit = !onlyAtNight || darkness > 0.2f;
        if (lit != IsLit) SetLit(lit);
        if (!IsLit || lightComponent == null) return;

        //De dia la luz casi no se nota; de noche a pleno. Parpadeo suave con ruido
        float flick = 1f - flicker + flicker * Mathf.PerlinNoise(noiseSeed, Time.time * 6f) * 2f;
        lightComponent.intensity = intensity * Mathf.Lerp(0.35f, 1f, darkness) * flick;
    }

    void SetLit(bool lit)
    {
        IsLit = lit;
        if (lightComponent != null) lightComponent.enabled = lit;
        foreach (var ps in flames)
        {
            if (lit) ps.Play();
            else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    //Cuanto ilumina este fuego un punto (0-1)
    public float Exposure(Vector3 position)
    {
        if (!IsLit) return 0f;
        float d = Vector3.Distance(transform.position, position);
        return 1f - Mathf.Clamp01((d - revealRadius * 0.5f) / (revealRadius * 0.5f));
    }

    //Visibilidad del jugador (0-1): luz del dia o la del fuego mas cercano
    public static float PlayerVisibility(Vector3 position)
    {
        var cycle = DayNightCycle.Instance;
        float daylight = cycle != null ? 1f - cycle.Darkness : 1f;
        float best = daylight;
        foreach (var source in All) best = Mathf.Max(best, source.Exposure(position));
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, revealRadius);
    }
}
