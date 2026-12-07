using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

//Parte del HUD para el horario: reloj arriba a la derecha, aviso "[E] Descansar" junto a una fogata,
//menu para esperar hasta la noche o el dia y fundido a negro al pasar el tiempo.
//Va en el mismo objeto que el HUD (usa su UIDocument); los estilos estan en HudUI.uss.
[RequireComponent(typeof(UIDocument))]
public class TimeHud : MonoBehaviour
{
    public playerController player;
    public CamaraController cameraController;
    [Tooltip("Segundos del fundido a negro al descansar")]
    public float fadeTime = 0.8f;

    private VisualElement clock, restPrompt, restMenu, fade;
    private Label clockTime, clockPeriod, restWarning;
    private InputAction interactAction;
    private bool menuOpen;
    private bool resting;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        var hud = root.Q("hud") ?? root;

        //Reloj
        clock = new VisualElement { pickingMode = PickingMode.Ignore };
        clock.AddToClassList("clock");
        clockTime = new Label("16:00") { pickingMode = PickingMode.Ignore };
        clockTime.AddToClassList("clock-time");
        clockPeriod = new Label("Día") { pickingMode = PickingMode.Ignore };
        clockPeriod.AddToClassList("clock-period");
        clock.Add(clockTime);
        clock.Add(clockPeriod);
        hud.Add(clock);

        //Aviso junto a la fogata
        restPrompt = new VisualElement { pickingMode = PickingMode.Ignore };
        restPrompt.AddToClassList("rest-prompt");
        restPrompt.Add(KeyHints.Row("Descansar junto al fuego", "E"));
        hud.Add(restPrompt);

        //Menu de descanso
        restMenu = new VisualElement { pickingMode = PickingMode.Ignore };
        restMenu.AddToClassList("rest-menu");
        var title = new Label("Descansar") { pickingMode = PickingMode.Ignore };
        title.AddToClassList("rest-title");
        restMenu.Add(title);
        restMenu.Add(KeyHints.Row("Esperar hasta la noche (mejor para infiltrarse)", "1"));
        restMenu.Add(KeyHints.Row("Esperar hasta el día", "2"));
        restMenu.Add(KeyHints.Row("Cancelar", "Esc"));
        restWarning = new Label("") { pickingMode = PickingMode.Ignore };
        restWarning.AddToClassList("rest-warning");
        restMenu.Add(restWarning);
        hud.Add(restMenu);

        //Fundido a negro (por encima de todo)
        fade = new VisualElement { pickingMode = PickingMode.Ignore };
        fade.AddToClassList("time-fade");
        root.Add(fade);

        restPrompt.style.display = DisplayStyle.None;
        restMenu.style.display = DisplayStyle.None;
        fade.style.opacity = 0f;

        if (player != null) interactAction = player.GetComponent<PlayerInput>().actions.FindAction("Interact");
    }

    void OnDisable()
    {
        clock?.RemoveFromHierarchy();
        restPrompt?.RemoveFromHierarchy();
        restMenu?.RemoveFromHierarchy();
        fade?.RemoveFromHierarchy();
    }

    void Update()
    {
        UpdateClock();
        if (resting) return;

        bool blocked = PausaUI.IsPaused || MisionUI.IsReading || MisionHud.ResultOpen || (player != null && player.ControlsLocked);
        RestPoint rest = RestPoint.Current;

        if (menuOpen)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame || rest == null || blocked) CloseMenu();
            else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) TryRest(rest.nightHour);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) TryRest(rest.dayHour);
            return;
        }

        bool showPrompt = rest != null && !blocked && (player == null || !player.InputBlocked);
        restPrompt.style.display = showPrompt ? DisplayStyle.Flex : DisplayStyle.None;
        if (showPrompt && interactAction != null && interactAction.WasPressedThisFrame()) OpenMenu();
    }

    void UpdateClock()
    {
        var cycle = DayNightCycle.Instance;
        if (cycle == null)
        {
            clock.style.display = DisplayStyle.None;
            return;
        }
        clock.style.display = DisplayStyle.Flex;
        int hours = Mathf.FloorToInt(cycle.Hour);
        int minutes = Mathf.FloorToInt((cycle.Hour - hours) * 60f);
        clockTime.text = hours.ToString("00") + ":" + (minutes / 10 * 10).ToString("00");
        clockPeriod.text = cycle.PeriodName;
        clock.EnableInClassList("clock--night", cycle.IsNight);
    }

    void OpenMenu()
    {
        menuOpen = true;
        restWarning.text = "";
        restPrompt.style.display = DisplayStyle.None;
        restMenu.style.display = DisplayStyle.Flex;
        SetBlocked(true);
    }

    void CloseMenu()
    {
        menuOpen = false;
        restMenu.style.display = DisplayStyle.None;
        SetBlocked(false);
    }

    void TryRest(float hour)
    {
        if (RestPoint.EnemiesAlerted())
        {
            restWarning.text = "No puedes descansar: los cazadores te están buscando.";
            return;
        }
        StartCoroutine(Rest(hour));
    }

    IEnumerator Rest(float hour)
    {
        resting = true;
        restMenu.style.display = DisplayStyle.None;

        //Fundido a negro, cambio de hora y vuelta (en tiempo real por si el juego esta en pausa)
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            fade.style.opacity = t / fadeTime;
            yield return null;
        }
        fade.style.opacity = 1f;
        if (DayNightCycle.Instance != null) DayNightCycle.Instance.SetHour(hour);
        yield return new WaitForSecondsRealtime(0.6f);
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            fade.style.opacity = 1f - t / fadeTime;
            yield return null;
        }
        fade.style.opacity = 0f;

        resting = false;
        menuOpen = false;
        SetBlocked(false);
        HudUI.ShowMessage(DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight
            ? "Ha caído la noche. Es el momento de infiltrarse."
            : "Ha amanecido.");
    }

    void SetBlocked(bool blocked)
    {
        if (player != null) player.InputBlocked = blocked;
        if (cameraController != null) cameraController.InputBlocked = blocked;
    }
}
