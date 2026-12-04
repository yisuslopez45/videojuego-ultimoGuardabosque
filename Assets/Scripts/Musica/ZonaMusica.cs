using UnityEngine;

//Zona donde suena una musica concreta (por ejemplo la cabaña o el fuerte de los cazadores).
//Se ve como un rectangulo en la vista Scene; muevela y cambia su tamaño para ajustarla.
public class ZonaMusica : MonoBehaviour
{
    public AudioClip musica;
    public Vector3 size = new Vector3(30f, 30f, 30f);
    [Tooltip("Si el jugador esta en varias zonas a la vez, gana la de mayor prioridad")]
    public int prioridad = 0;
    public Color colorGizmo = new Color(0.3f, 0.6f, 1f);

    //Igual que ZonaOsos: solo se mira en horizontal (la altura no importa)
    public bool Contains(Vector3 point)
    {
        Vector3 local = transform.InverseTransformPoint(point);
        return Mathf.Abs(local.x) <= size.x / 2f && Mathf.Abs(local.z) <= size.z / 2f;
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(colorGizmo.r, colorGizmo.g, colorGizmo.b, 0.12f);
        Gizmos.DrawCube(Vector3.zero, size);
        Gizmos.color = colorGizmo;
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
