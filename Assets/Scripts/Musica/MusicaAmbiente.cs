using System.Collections.Generic;
using UnityEngine;

//Musica de fondo segun donde este el guardabosque: fuera de toda zona suena la musica por defecto
//(exploracion) y al entrar en una ZonaMusica se cambia con un fundido suave.
//Cada pista tiene su propio AudioSource y se pausa al apagarse, asi al volver sigue por donde iba.
//Si algun enemigo ha dado la alarma suena la musica de combate, por encima de cualquier zona.
public class MusicaAmbiente : MonoBehaviour
{
    [Tooltip("Musica que suena fuera de todas las zonas")]
    public AudioClip musicaPorDefecto;
    [Range(0f, 1f)] public float volumen = 0.5f;
    [Tooltip("Segundos que tarda en cambiar de una musica a otra")]
    public float duracionFundido = 2.5f;
    [Tooltip("Si esta vacio se busca al guardabosque al empezar")]
    public Transform jugador;

    [Header("Combate")]
    [Tooltip("Suena mientras algun enemigo este alerta (te ha visto o te esta buscando)")]
    public AudioClip musicaCombate;
    [Tooltip("Segundos que tarda en entrar la musica de combate (mas rapido que el fundido normal)")]
    public float duracionFundidoCombate = 0.8f;
    [Tooltip("Segundos que sigue sonando el combate despues de que los enemigos se calmen")]
    public float mantenerCombate = 4f;

    private ZonaMusica[] zonas;
    private readonly Dictionary<AudioClip, AudioSource> fuentes = new Dictionary<AudioClip, AudioSource>();
    private AudioClip actual;
    private float ultimoCombate = -Mathf.Infinity;

    void Start()
    {
        if (jugador == null)
        {
            playerController player = FindFirstObjectByType<playerController>();
            if (player != null) jugador = player.transform;
        }
        zonas = GetComponentsInChildren<ZonaMusica>();

        //La primera pista empieza directamente a su volumen, sin fundido
        actual = MusicaSegunPosicion();
        AudioSource inicial = Fuente(actual);
        if (inicial != null)
        {
            inicial.volume = volumen;
            inicial.Play();
        }
    }

    void Update()
    {
        if (HayCombate()) ultimoCombate = Time.unscaledTime;
        bool enCombate = musicaCombate != null && Time.unscaledTime - ultimoCombate < mantenerCombate;
        actual = enCombate ? musicaCombate : MusicaSegunPosicion();

        //Tiempo real: la musica sigue cambiando aunque el juego este congelado (carta, rueda...)
        float duracion = enCombate ? duracionFundidoCombate : duracionFundido;
        float paso = duracion > 0f ? volumen * Time.unscaledDeltaTime / duracion : 1f;
        if (actual != null) Fuente(actual);
        foreach (var par in fuentes)
        {
            AudioSource fuente = par.Value;
            bool suena = par.Key == actual;
            if (suena && !fuente.isPlaying)
            {
                //Reanuda por donde se quedo (o empieza si nunca habia sonado)
                if (fuente.time > 0f) fuente.UnPause();
                else fuente.Play();
            }
            fuente.volume = Mathf.MoveTowards(fuente.volume, suena ? volumen : 0f, paso);
            if (!suena && fuente.isPlaying && fuente.volume <= 0f) fuente.Pause();
        }
    }

    //Algun enemigo vivo ha dado la alarma (EnemyPerception lo activa al verte y lo quita al calmarse)
    static bool HayCombate()
    {
        foreach (EnemyPerception enemigo in EnemyPerception.All)
        {
            if (enemigo != null && enemigo.IsAlerted && !enemigo.IsDead) return true;
        }
        return false;
    }

    //Zona de mayor prioridad que contiene al jugador, o la musica por defecto
    AudioClip MusicaSegunPosicion()
    {
        if (jugador == null) return musicaPorDefecto;
        ZonaMusica mejor = null;
        foreach (ZonaMusica zona in zonas)
        {
            if (zona == null || !zona.isActiveAndEnabled || zona.musica == null || !zona.Contains(jugador.position)) continue;
            if (mejor == null || zona.prioridad > mejor.prioridad) mejor = zona;
        }
        return mejor != null ? mejor.musica : musicaPorDefecto;
    }

    //Devuelve (o crea) el AudioSource de una pista
    AudioSource Fuente(AudioClip clip)
    {
        if (clip == null) return null;
        if (fuentes.TryGetValue(clip, out AudioSource fuente)) return fuente;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.loop = true;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0f;
        fuentes[clip] = fuente;
        return fuente;
    }
}
