using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

//Parte del HUD para la mision del fuerte (va en el mismo objeto que el HUD y usa su UIDocument;
//los estilos estan en HudUI.uss):
// · Panel de objetivos arriba a la derecha (debajo del reloj) con un consejo segun sea de dia o de noche.
// · Aviso "Mantén [E] Liberar al oso" con barra de progreso delante de la puerta de una jaula.
// · Pantalla de "Mision cumplida" con el resumen de como se ha jugado.
[RequireComponent(typeof(UIDocument))]
public class MisionHud : MonoBehaviour
{
    public playerController player;
    public CamaraController cameraController;
    [Tooltip("Sonido al mostrar la pantalla de mision cumplida")]
    public AudioClip sonidoCumplida;
    [Tooltip("Nombre de la escena del menu principal (si hay un PausaUI en la escena se usa el suyo)")]
    public string escenaMenu = "Menu";
    [Tooltip("Segundos que sigue visible el panel de objetivos despues de cerrar el resumen")]
    public float panelTrasCompletar = 8f;

    //La consultan la pausa, el inventario y la rueda de armas para no abrirse encima
    public static bool ResultOpen { get; private set; }
    public static int ResultClosedFrame { get; private set; } = -1;

    private VisualElement panel, rowHunters, rowBears, cagePrompt, cageFill, result;
    private Label panelTitle, huntersCount, bearsCount, tip;
    private Label statHunters, statSilent, statAlarms, statTime, statMoment, rank, rankText;
    private Button continueButton, menuButton;
    private InputAction interactAction;
    private AudioSource audioSource;
    private CharacterController body;
    private PlayerHealth playerHealth;

    private JaulaOsos currentCage;
    private float holdProgress;
    private float hidePanelTimer = -1f;
    private float previousTimeScale = 1f;
    private bool subscribed;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        var hud = root.Q("hud") ?? root;

        // ---- Objetivos ----
        panel = new VisualElement { pickingMode = PickingMode.Ignore };
        panel.AddToClassList("objectives");
        panelTitle = new Label("Los últimos osos") { pickingMode = PickingMode.Ignore };
        panelTitle.AddToClassList("objectives-title");
        panel.Add(panelTitle);
        rowHunters = Row("Acaba con los cazadores", out huntersCount);
        rowBears = Row("Libera a los osos de las jaulas", out bearsCount);
        panel.Add(rowHunters);
        panel.Add(rowBears);
        tip = new Label("") { pickingMode = PickingMode.Ignore };
        tip.AddToClassList("objectives-tip");
        panel.Add(tip);
        hud.Add(panel);

        // ---- Aviso de la jaula ----
        cagePrompt = new VisualElement { pickingMode = PickingMode.Ignore };
        cagePrompt.AddToClassList("cage-prompt");
        cagePrompt.Add(KeyHints.Row("Mantén para liberar al oso", "E"));
        var track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.AddToClassList("cage-track");
        cageFill = new VisualElement { pickingMode = PickingMode.Ignore };
        cageFill.AddToClassList("cage-fill");
        track.Add(cageFill);
        cagePrompt.Add(track);
        hud.Add(cagePrompt);

        // ---- Mision cumplida ----
        BuildResult(root);

        panel.style.display = DisplayStyle.None;
        cagePrompt.style.display = DisplayStyle.None;
        result.style.display = DisplayStyle.None;

        if (player != null)
        {
            interactAction = player.GetComponent<PlayerInput>().actions.FindAction("Interact");
            body = player.GetComponent<CharacterController>();
            playerHealth = player.GetComponent<PlayerHealth>();
        }
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;
    }

    void OnDisable()
    {
        panel?.RemoveFromHierarchy();
        cagePrompt?.RemoveFromHierarchy();
        result?.RemoveFromHierarchy();
        Unsubscribe();
        if (ResultOpen) CloseResult();
    }

    VisualElement Row(string text, out Label count)
    {
        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.AddToClassList("objective");
        var check = new VisualElement { pickingMode = PickingMode.Ignore };
        check.AddToClassList("objective-check");
        row.Add(check);
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("objective-text");
        row.Add(label);
        count = new Label("0 / 0") { pickingMode = PickingMode.Ignore };
        count.AddToClassList("objective-count");
        row.Add(count);
        return row;
    }

    void BuildResult(VisualElement root)
    {
        result = new VisualElement();
        result.AddToClassList("result-overlay");
        var box = new VisualElement();
        box.AddToClassList("result-panel");
        result.Add(box);

        var title = new Label("¡Misión cumplida!");
        title.AddToClassList("result-title");
        box.Add(title);
        var subtitle = new Label("Los osos vuelven a ser libres y el fuerte de los cazadores ha caído.");
        subtitle.AddToClassList("result-subtitle");
        box.Add(subtitle);

        var stats = new VisualElement();
        stats.AddToClassList("result-stats");
        statHunters = Stat(stats, "Cazadores eliminados");
        statSilent = Stat(stats, "Eliminaciones silenciosas");
        statAlarms = Stat(stats, "Veces que dieron la alarma");
        statMoment = Stat(stats, "Momento de la infiltración");
        statTime = Stat(stats, "Tiempo de la misión");
        box.Add(stats);

        rank = new Label("");
        rank.AddToClassList("result-rank");
        box.Add(rank);
        rankText = new Label("");
        rankText.AddToClassList("result-rank-text");
        box.Add(rankText);

        var buttons = new VisualElement();
        buttons.AddToClassList("result-buttons");
        continueButton = new Button(CloseResult) { text = "Seguir explorando" };
        continueButton.AddToClassList("result-button");
        continueButton.AddToClassList("result-button--main");
        menuButton = new Button(GoToMenu) { text = "Menú principal" };
        menuButton.AddToClassList("result-button");
        buttons.Add(continueButton);
        buttons.Add(menuButton);
        box.Add(buttons);
        var hint = new Label("Enter / Esc: seguir explorando");
        hint.AddToClassList("result-hint");
        box.Add(hint);

        root.Add(result);
    }

    Label Stat(VisualElement parent, string name)
    {
        var row = new VisualElement();
        row.AddToClassList("result-stat");
        var label = new Label(name);
        label.AddToClassList("result-stat-name");
        var value = new Label("");
        value.AddToClassList("result-stat-value");
        row.Add(label);
        row.Add(value);
        parent.Add(row);
        return value;
    }

    // ---------- Bucle ----------

    void Update()
    {
        var mission = MisionFuerte.Instance;
        if (mission != null && !subscribed) Subscribe(mission);

        if (ResultOpen)
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                CloseResult();
            return;
        }

        UpdatePanel(mission);
        UpdateCagePrompt();
    }

    void UpdatePanel(MisionFuerte mission)
    {
        bool otherUi = PausaUI.IsPaused || MisionUI.IsReading;
        if (hidePanelTimer > 0f)
        {
            hidePanelTimer -= Time.deltaTime;
            if (hidePanelTimer <= 0f) hidePanelTimer = 0f;
        }
        bool show = mission != null && mission.Accepted && !otherUi && hidePanelTimer != 0f;
        panel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        if (!show) return;

        huntersCount.text = mission.HuntersKilled + " / " + mission.HuntersTotal;
        bearsCount.text = mission.BearsFreed + " / " + mission.BearsTotal;
        rowHunters.EnableInClassList("objective--done", mission.HuntersDone);
        rowBears.EnableInClassList("objective--done", mission.BearsDone);
        panelTitle.text = mission.Completed ? "¡Misión cumplida!" : "Los últimos osos";

        var cycle = DayNightCycle.Instance;
        bool night = cycle != null && cycle.IsNight;
        string text;
        if (mission.Completed) text = "Los osos ya corren hacia el bosque.";
        else if (mission.HuntersDone) text = "Abre las jaulas del fuerte: mantén E delante de la puerta.";
        else if (!night) text = "De día los cazadores están despiertos y alerta. Descansa junto a una fogata y entra de noche.";
        else text = "De noche te ven peor y algunos duermen: entra agachado, evita las antorchas y usa el cuchillo.";
        tip.text = text;
        tip.EnableInClassList("objectives-tip--night", night && !mission.Completed);
    }

    // ---------- Jaulas: mantener E para abrir ----------

    void UpdateCagePrompt()
    {
        bool blocked = player == null || PausaUI.IsPaused || MisionUI.IsReading || player.AnyInputBlocked
                       || (playerHealth != null && playerHealth.IsDead);
        JaulaOsos cage = blocked ? null : NearestCage();
        if (cage != currentCage) holdProgress = 0f;
        currentCage = cage;

        if (cage == null)
        {
            cagePrompt.style.display = DisplayStyle.None;
            holdProgress = 0f;
            return;
        }

        cagePrompt.style.display = DisplayStyle.Flex;
        bool holding = interactAction != null && interactAction.IsPressed();
        if (holding) holdProgress += Time.deltaTime / Mathf.Max(0.05f, cage.tiempoMantener);
        else holdProgress = Mathf.Max(0f, holdProgress - Time.deltaTime * 2f);
        cageFill.style.width = Length.Percent(Mathf.Clamp01(holdProgress) * 100f);

        if (holdProgress >= 1f)
        {
            holdProgress = 0f;
            cage.Abrir();
            cagePrompt.style.display = DisplayStyle.None;
        }
    }

    JaulaOsos NearestCage()
    {
        Vector3 feet = player.transform.position;
        if (body != null) feet.y = body.bounds.min.y;
        JaulaOsos best = null;
        float bestDistance = float.MaxValue;
        foreach (var cage in JaulaOsos.All)
        {
            if (cage == null || !cage.PuedeAbrir(feet)) continue;
            float d = Vector3.Distance(feet, cage.PuntoPuerta);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = cage;
            }
        }
        return best;
    }

    // ---------- Eventos de la mision ----------

    void Subscribe(MisionFuerte mission)
    {
        subscribed = true;
        mission.OnAccepted += HandleAccepted;
        mission.OnProgress += HudUI.ShowMessage;
        mission.OnCompleted += ShowResult;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        var mission = MisionFuerte.Instance;
        if (mission == null) return;
        mission.OnAccepted -= HandleAccepted;
        mission.OnProgress -= HudUI.ShowMessage;
        mission.OnCompleted -= ShowResult;
    }

    void HandleAccepted()
    {
        hidePanelTimer = -1f;
        HudUI.ShowMessage("Nueva misión: libera a los osos del fuerte");
    }

    void ShowResult()
    {
        var mission = MisionFuerte.Instance;
        if (mission == null || ResultOpen) return;

        statHunters.text = mission.HuntersKilled + " / " + mission.HuntersTotal;
        statSilent.text = mission.SilentKills.ToString();
        statAlarms.text = mission.Alarms == 0 ? "Ninguna" : mission.Alarms.ToString();
        bool night = mission.Actions > 0 && mission.NightActions * 2 >= mission.Actions;
        statMoment.text = night ? "De noche" : "A plena luz del día";
        int seconds = Mathf.RoundToInt(mission.Duration);
        statTime.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");

        if (mission.Alarms == 0)
        {
            rank.text = "Fantasma del bosque";
            rankText.text = "Nadie supo que estuviste allí.";
        }
        else if (night && mission.Alarms <= 2)
        {
            rank.text = "Sombra de la noche";
            rankText.text = "Aprovechaste la oscuridad para golpear sin ser visto.";
        }
        else
        {
            rank.text = "Tormenta en el fuerte";
            rankText.text = "Lo conseguiste a las bravas. De noche habría sido más fácil.";
        }

        ResultOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        SetBlocked(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panel.style.display = DisplayStyle.None;
        cagePrompt.style.display = DisplayStyle.None;
        result.style.display = DisplayStyle.Flex;
        continueButton.Focus();
        if (sonidoCumplida != null) audioSource.PlayOneShot(sonidoCumplida, 0.8f);
    }

    void CloseResult()
    {
        if (!ResultOpen) return;
        ResultOpen = false;
        ResultClosedFrame = Time.frameCount;
        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        SetBlocked(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (result != null) result.style.display = DisplayStyle.None;
        hidePanelTimer = panelTrasCompletar;
    }

    void GoToMenu()
    {
        string scene = escenaMenu;
        var pause = FindFirstObjectByType<PausaUI>();
        if (pause != null && !string.IsNullOrEmpty(pause.escenaMenu)) scene = pause.escenaMenu;
        ResultOpen = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    void SetBlocked(bool blocked)
    {
        if (player != null) player.InputBlocked = blocked;
        if (cameraController != null) cameraController.InputBlocked = blocked;
    }
}
