using UnityEngine;

//Ruta de patrulla: sus hijos son los puntos de paso, en orden.
//En cada punto el enemigo se detiene, mira hacia donde apunta el punto (su eje Z azul) y vigila un rato.
//Para editarla: mueve o gira los hijos en la escena, duplicalos para añadir puntos o borralos.
public class PatrolRoute : MonoBehaviour
{
    [Tooltip("Al llegar al ultimo punto vuelve al primero. Si no, recorre la ruta de ida y vuelta")]
    public bool loop = true;
    [Tooltip("Segundos de espera en cada punto (minimo y maximo)")]
    public Vector2 waitTime = new Vector2(2f, 5f);
    public Color gizmoColor = new Color(1f, 0.55f, 0.1f);

    public int Count => transform.childCount;

    public Transform GetPoint(int index)
    {
        return transform.GetChild(Mathf.Clamp(index, 0, transform.childCount - 1));
    }

    //Siguiente indice de la ruta; direction se invierte en los extremos si la ruta es de ida y vuelta
    public int Next(int index, ref int direction)
    {
        if (Count <= 1) return 0;
        if (loop) return (index + 1) % Count;
        int next = index + direction;
        if (next < 0 || next >= Count)
        {
            direction = -direction;
            next = index + direction;
        }
        return next;
    }

    //Punto mas cercano a una posicion (para empezar o retomar la ruta desde donde este el enemigo)
    public int Closest(Vector3 position)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            float d = (GetPoint(i).position - position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    void OnDrawGizmos()
    {
        if (Count == 0) return;
        Gizmos.color = gizmoColor;
        for (int i = 0; i < Count; i++)
        {
            Transform p = GetPoint(i);
            Gizmos.DrawSphere(p.position + Vector3.up * 0.1f, 0.25f);
            Gizmos.DrawRay(p.position + Vector3.up * 0.1f, p.forward * 1.2f);
            if (i + 1 < Count) Gizmos.DrawLine(p.position + Vector3.up * 0.1f, GetPoint(i + 1).position + Vector3.up * 0.1f);
        }
        if (loop && Count > 2) Gizmos.DrawLine(GetPoint(Count - 1).position + Vector3.up * 0.1f, GetPoint(0).position + Vector3.up * 0.1f);
    }
}
