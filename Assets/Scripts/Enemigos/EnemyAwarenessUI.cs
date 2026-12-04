using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

//Indicadores sobre la cabeza de los enemigos en el HUD:
// "?" dorado con una barra que se llena mientras te van notando, y "!" rojo cuando te han detectado.
//Va en el mismo objeto que el HUD (usa su UIDocument).
[RequireComponent(typeof(UIDocument))]
public class EnemyAwarenessUI : MonoBehaviour
{
    [Tooltip("No se muestran indicadores de enemigos mas lejos que esto")]
    public float maxDistance = 70f;
    [Tooltip("Altura del indicador sobre la cabeza")]
    public float heightOffset = 0.55f;

    private class Marker
    {
        public VisualElement root;
        public Label icon;
        public VisualElement fill;
    }

    private VisualElement layer;
    private readonly Dictionary<EnemyPerception, Marker> markers = new Dictionary<EnemyPerception, Marker>();
    private readonly List<EnemyPerception> toRemove = new List<EnemyPerception>();

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        layer = new VisualElement { name = "awareness-layer", pickingMode = PickingMode.Ignore };
        layer.AddToClassList("awareness-layer");
        root.Insert(0, layer);
    }

    void OnDisable()
    {
        layer?.RemoveFromHierarchy();
        markers.Clear();
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || layer?.panel == null) return;

        foreach (EnemyPerception enemy in EnemyPerception.All)
        {
            if (!markers.TryGetValue(enemy, out Marker marker))
            {
                marker = CreateMarker();
                markers[enemy] = marker;
            }
            UpdateMarker(enemy, marker, cam);
        }

        //Quita los indicadores de enemigos que ya no existen o han muerto
        toRemove.Clear();
        foreach (var pair in markers)
        {
            if (pair.Key == null || !EnemyPerception.All.Contains(pair.Key)) toRemove.Add(pair.Key);
        }
        foreach (EnemyPerception e in toRemove)
        {
            markers[e].root.RemoveFromHierarchy();
            markers.Remove(e);
        }
    }

    Marker CreateMarker()
    {
        var marker = new Marker { root = new VisualElement { pickingMode = PickingMode.Ignore } };
        marker.root.AddToClassList("awareness-marker");
        marker.icon = new Label("?") { pickingMode = PickingMode.Ignore };
        marker.icon.AddToClassList("awareness-icon");
        var track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.AddToClassList("awareness-track");
        marker.fill = new VisualElement { pickingMode = PickingMode.Ignore };
        marker.fill.AddToClassList("awareness-fill");
        track.Add(marker.fill);
        marker.root.Add(marker.icon);
        marker.root.Add(track);
        layer.Add(marker.root);
        return marker;
    }

    void UpdateMarker(EnemyPerception enemy, Marker marker, Camera cam)
    {
        bool visible = !enemy.IsDead && (enemy.IsAlerted || enemy.Awareness > 0.02f);
        Vector3 world = enemy.Eye.position + Vector3.up * heightOffset;
        Vector3 screen = cam.WorldToScreenPoint(world);
        if (screen.z <= 0f || Vector3.Distance(cam.transform.position, world) > maxDistance) visible = false;

        marker.root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (!visible) return;

        //De pixeles de pantalla (origen abajo) a coordenadas del panel (origen arriba, escalado)
        Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(layer.panel, new Vector2(screen.x, Screen.height - screen.y));
        marker.root.style.left = panelPos.x;
        marker.root.style.top = panelPos.y;

        bool alerted = enemy.IsAlerted;
        marker.icon.text = alerted ? "!" : "?";
        marker.root.EnableInClassList("awareness-marker--alert", alerted);
        marker.fill.style.width = Length.Percent(enemy.Awareness * 100f);
        //El "?" se va haciendo mas opaco cuanto mas te nota
        marker.root.style.opacity = alerted ? 1f : Mathf.Lerp(0.45f, 1f, enemy.Awareness);
    }
}
