using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Jaula del fuerte con un oso dentro. Se abre manteniendo E delante de la puerta (lo gestiona MisionHud):
//se descorre el cerrojo, la puerta gira sobre sus bisagras y el oso sale y huye del fuerte.
//Abrirla hace algo de ruido: un cazador dormido muy cerca puede despertarse.
public class JaulaOsos : MonoBehaviour
{
    [Tooltip("Bisagra de la puerta (gira sobre su eje Y)")]
    public Transform puerta;
    public OsoEnJaula oso;
    [Tooltip("Punto fuera de la puerta al que camina el oso antes de echar a correr")]
    public Transform salida;
    [Tooltip("Hacia donde huye el oso al salir (por ejemplo, fuera del porton del fuerte)")]
    public Transform huida;

    [Header("Puerta")]
    public float anguloAbierta = 105f;
    public float tiempoApertura = 1.1f;

    [Header("Interaccion")]
    [Tooltip("Segundos que hay que mantener E para abrirla")]
    public float tiempoMantener = 1.2f;
    [Tooltip("Distancia maxima desde la puerta para poder abrirla")]
    public float distanciaInteraccion = 2.2f;
    [Tooltip("Radio en el que los cazadores oyen el cerrojo (dormidos lo oyen menos si estan lejos)")]
    public float radioRuido = 5f;

    [Header("Sonidos")]
    public AudioClip cerrojo;
    public AudioClip chirrido;
    [Range(0f, 1f)] public float volumen = 0.9f;

    public static readonly List<JaulaOsos> All = new List<JaulaOsos>();
    public static event Action<JaulaOsos> OnOpened;

    public bool IsOpen { get; private set; }

    private AudioSource source;

    //Punto delante de la puerta desde el que se interactua
    public Vector3 PuntoPuerta => transform.TransformPoint(new Vector3(0.05f, 0f, -2.2f));

    void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.minDistance = 3f;
        source.maxDistance = 30f;
        source.rolloffMode = AudioRolloffMode.Linear;
        if (oso != null) oso.jaula = this;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    //Se puede abrir si esta cerrada y el jugador esta delante de la puerta
    public bool PuedeAbrir(Vector3 playerFeet)
    {
        if (IsOpen) return false;
        Vector3 to = playerFeet - PuntoPuerta;
        if (Mathf.Abs(to.y) > 1.6f) return false;
        to.y = 0f;
        return to.magnitude <= distanciaInteraccion;
    }

    public void Abrir()
    {
        if (IsOpen) return;
        IsOpen = true;
        StartCoroutine(AbrirPuerta());
        OnOpened?.Invoke(this);
    }

    IEnumerator AbrirPuerta()
    {
        Play(cerrojo, 1f);
        EnemyPerception.ReportNoise(PuntoPuerta, radioRuido);
        yield return new WaitForSeconds(0.25f);

        Play(chirrido, 0.8f);
        Quaternion cerrada = puerta != null ? puerta.localRotation : Quaternion.identity;
        Quaternion abierta = cerrada * Quaternion.Euler(0f, anguloAbierta, 0f);
        bool osoLiberado = false;
        for (float t = 0f; t < tiempoApertura; t += Time.deltaTime)
        {
            float k = t / tiempoApertura;
            k = 1f - (1f - k) * (1f - k);     //frena al final
            if (puerta != null) puerta.localRotation = Quaternion.Slerp(cerrada, abierta, k);
            if (!osoLiberado && t > tiempoApertura * 0.45f)
            {
                osoLiberado = true;
                LiberarOso();
            }
            yield return null;
        }
        if (puerta != null) puerta.localRotation = abierta;
        if (!osoLiberado) LiberarOso();
    }

    void LiberarOso()
    {
        if (oso == null) return;
        Vector3 fuera = salida != null ? salida.position : PuntoPuerta;
        oso.Liberar(fuera, huida != null ? huida.position : fuera);
    }

    void Play(AudioClip clip, float gain)
    {
        if (clip == null || source == null) return;
        source.pitch = 1f + UnityEngine.Random.Range(-0.05f, 0.05f);
        source.PlayOneShot(clip, volumen * gain);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f);
        Gizmos.DrawWireSphere(PuntoPuerta, distanciaInteraccion);
        if (salida != null) Gizmos.DrawLine(PuntoPuerta, salida.position);
    }
}
