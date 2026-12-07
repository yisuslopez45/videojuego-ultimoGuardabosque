using System;
using UnityEngine;

//Ciclo de dia y noche. Mueve una sola luz direccional que hace de sol de dia y de luna de noche,
//y cambia el cielo, la luz ambiente y la niebla segun la hora.
//Otros sistemas consultan DayNightCycle.Instance: los enemigos ven menos de noche, las antorchas se encienden...
public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    [Header("Hora")]
    [Tooltip("Hora al empezar la partida (0-24)")]
    [Range(0f, 24f)] public float startHour = 16f;
    [Tooltip("Minutos reales que dura un dia completo de 24 horas")]
    public float dayLengthMinutes = 24f;
    [Tooltip("Empieza la noche a esta hora")]
    public float nightStartHour = 20f;
    [Tooltip("Termina la noche a esta hora")]
    public float nightEndHour = 6f;

    [Header("Luz")]
    [Tooltip("Luz direccional de la escena (sol de dia, luna de noche)")]
    public Light sunLight;
    [Tooltip("Orientacion horizontal del sol (grados)")]
    public float sunYaw = 330f;
    public float sunIntensity = 2f;
    public float moonIntensity = 0.35f;
    public Color moonColor = new Color(0.55f, 0.66f, 1f);

    [Header("Ambiente (cielo / horizonte / suelo)")]
    public Color daySky = new Color(0.62f, 0.67f, 0.75f);
    public Color dayEquator = new Color(0.50f, 0.50f, 0.47f);
    public Color dayGround = new Color(0.28f, 0.25f, 0.20f);
    public Color sunsetEquator = new Color(0.62f, 0.42f, 0.30f);
    public Color nightSky = new Color(0.07f, 0.09f, 0.18f);
    public Color nightEquator = new Color(0.05f, 0.06f, 0.11f);
    public Color nightGround = new Color(0.02f, 0.02f, 0.035f);

    [Header("Cielo y niebla")]
    [Tooltip("Material del cielo (Skybox/Procedural). Vacio = se crea una copia del actual")]
    public Material skyMaterial;
    public float dayExposure = 1.3f;
    public float nightExposure = 0.06f;
    public Color dayFog = new Color(0.62f, 0.68f, 0.74f);
    public Color nightFog = new Color(0.03f, 0.04f, 0.08f);
    public float dayFogDensity = 0.002f;
    public float nightFogDensity = 0.012f;

    //Hora actual (0-24)
    public float Hour { get; private set; }
    //0 = pleno dia, 1 = noche cerrada (cambia suave al amanecer y al anochecer)
    public float Darkness { get; private set; }
    public bool IsNight => Darkness > 0.5f;
    //Avisa cuando empieza o termina la noche (true = noche)
    public event Action<bool> OnNightChanged;

    private bool wasNight;

    void Awake()
    {
        Instance = this;
        Hour = Mathf.Repeat(startHour, 24f);
        if (sunLight == null) sunLight = RenderSettings.sun;

        //Copia del cielo para poder cambiarlo sin tocar el material original
        if (skyMaterial == null && RenderSettings.skybox != null) skyMaterial = new Material(RenderSettings.skybox);
        if (skyMaterial != null) RenderSettings.skybox = skyMaterial;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        Apply();
        wasNight = IsNight;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        float hoursPerSecond = 24f / Mathf.Max(dayLengthMinutes * 60f, 1f);
        Hour = Mathf.Repeat(Hour + hoursPerSecond * Time.deltaTime, 24f);
        Apply();

        if (IsNight != wasNight)
        {
            wasNight = IsNight;
            OnNightChanged?.Invoke(IsNight);
        }
    }

    //Salta a una hora concreta (por ejemplo al descansar en la fogata)
    public void SetHour(float hour)
    {
        Hour = Mathf.Repeat(hour, 24f);
        Apply();
        if (IsNight != wasNight)
        {
            wasNight = IsNight;
            OnNightChanged?.Invoke(IsNight);
        }
    }

    //Texto para el HUD: "Día", "Atardecer", "Noche", "Amanecer"
    public string PeriodName
    {
        get
        {
            if (Hour >= nightEndHour && Hour < nightEndHour + 1.5f) return "Amanecer";
            if (Hour >= nightStartHour - 1.5f && Hour < nightStartHour) return "Atardecer";
            return IsNight ? "Noche" : "Día";
        }
    }

    void Apply()
    {
        //Altura del sol: 0 a las 6 y a las 18, maximo a las 12, negativa de noche
        float sunAngle = (Hour - 6f) / 24f * 360f;
        float elevation = Mathf.Sin(sunAngle * Mathf.Deg2Rad);

        //Oscuridad: transicion suave alrededor de las horas de inicio y fin de la noche
        float dusk = Mathf.InverseLerp(nightStartHour - 1.5f, nightStartHour + 0.5f, Hour);
        float dawn = 1f - Mathf.InverseLerp(nightEndHour - 0.5f, nightEndHour + 1.5f, Hour);
        Darkness = Hour >= 12f ? Mathf.SmoothStep(0f, 1f, dusk) : Mathf.SmoothStep(0f, 1f, dawn);

        if (sunLight != null)
        {
            if (elevation > 0f)
            {
                //Sol: sube y baja; luz calida cerca del horizonte
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, sunYaw, 0f);
                sunLight.intensity = sunIntensity * Mathf.SmoothStep(0f, 1f, elevation / 0.25f) * (1f - Darkness * 0.8f);
                sunLight.useColorTemperature = true;
                sunLight.colorTemperature = Mathf.Lerp(2600f, 6000f, Mathf.Clamp01(elevation / 0.6f));
                sunLight.color = Color.white;
            }
            else
            {
                //Luna: la misma luz en el lado contrario del cielo, azulada y tenue
                sunLight.transform.rotation = Quaternion.Euler(sunAngle - 180f, sunYaw + 40f, 0f);
                sunLight.intensity = moonIntensity * Mathf.SmoothStep(0f, 1f, -elevation / 0.25f);
                sunLight.useColorTemperature = false;
                sunLight.color = moonColor;
            }
        }

        //Luz ambiente: de dia clara, al atardecer calida en el horizonte, de noche azul oscuro
        float sunset = Mathf.Clamp01(1f - Mathf.Abs(elevation) / 0.3f) * (1f - Darkness);
        RenderSettings.ambientSkyColor = Color.Lerp(daySky, nightSky, Darkness);
        RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(dayEquator, sunsetEquator, sunset), nightEquator, Darkness);
        RenderSettings.ambientGroundColor = Color.Lerp(dayGround, nightGround, Darkness);

        RenderSettings.fogColor = Color.Lerp(Color.Lerp(dayFog, sunsetEquator, sunset * 0.6f), nightFog, Darkness);
        RenderSettings.fogDensity = Mathf.Lerp(dayFogDensity, nightFogDensity, Darkness);

        if (skyMaterial != null && skyMaterial.HasProperty("_Exposure"))
            skyMaterial.SetFloat("_Exposure", Mathf.Lerp(dayExposure, nightExposure, Darkness));
    }
}
