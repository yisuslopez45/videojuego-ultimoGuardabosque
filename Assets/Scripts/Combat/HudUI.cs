using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

//HUD del jugador: mira, municion, vida, resistencia, mira del catalejo, daño recibido y avisos
[RequireComponent(typeof(UIDocument))]
public class HudUI : MonoBehaviour
{
    public WeaponShooter shooter;
    public PlayerEquipment equipment;
    public InventoryUI inventory;
    public WeaponWheelUI weaponWheel;

    [Tooltip("Pixeles de separacion de la mira por cada grado de dispersion")]
    public float crosshairPixelsPerDegree = 6f;
    public float crosshairMinGap = 5f;
    [Tooltip("Segundos que se ve el panel de controles al empezar (luego se recoge; H lo muestra u oculta)")]
    public float helpStartTime = 15f;

    private VisualElement crosshair, ammoPanel, top, bottom, left, right;
    private VisualElement scopeLayer, breathFill;
    private VisualElement stamina, staminaFill;
    private ScopeOverlay scopeOverlay;
    private Label scopeZoom;
    private Label weaponName, magLabel, reserveLabel, reloadLabel;

    //Ayudas: panel de controles (H), recordatorio [H] Ayuda y aviso contextual grande
    private VisualElement helpPanel, helpChip, prompt;
    private Label promptKey, promptText;
    private InputAction helpAction;
    private bool helpVisible = true;
    private float helpTimer;
    private float gap;

    //Vida, daño y avisos
    private VisualElement healthFill, damageVignette, deathOverlay;
    private Label messageLabel;
    private PlayerHealth playerHealth;
    private float damageFlash;
    private float messageTimer;
    private Texture2D vignetteTexture;

    //Cualquier script puede mostrar un aviso corto en pantalla (por ejemplo, la municion recogida)
    private static event System.Action<string> MessageRequested;
    public static void ShowMessage(string text) => MessageRequested?.Invoke(text);

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        crosshair = root.Q("crosshair");
        ammoPanel = root.Q("ammo-panel");
        top = root.Q("ch-top");
        bottom = root.Q("ch-bottom");
        left = root.Q("ch-left");
        right = root.Q("ch-right");
        weaponName = root.Q<Label>("weapon-name");
        magLabel = root.Q<Label>("ammo-mag");
        reserveLabel = root.Q<Label>("ammo-reserve");
        reloadLabel = root.Q<Label>("reload");
        helpPanel = root.Q("help-panel");
        helpChip = root.Q("help-chip");
        prompt = root.Q("prompt");
        promptKey = root.Q<Label>("prompt-key");
        promptText = root.Q<Label>("prompt-text");
        BuildHelp(root);
        helpTimer = helpStartTime;
        if (shooter != null && shooter.player != null)
            helpAction = shooter.player.GetComponent<PlayerInput>().actions.FindAction("Help");
        scopeLayer = root.Q("scope-layer");
        stamina = root.Q("stamina");
        staminaFill = root.Q("stamina-fill");
        scopeZoom = root.Q<Label>("scope-zoom");
        breathFill = root.Q("scope-breath-fill");
        if (scopeLayer != null && scopeOverlay == null)
        {
            scopeOverlay = new ScopeOverlay();
            scopeOverlay.AddToClassList("scope-overlay");
            scopeLayer.Insert(0, scopeOverlay);
        }
        if (shooter != null) shooter.OnAmmoChanged += RefreshAmmo;

        healthFill = root.Q("health-fill");
        damageVignette = root.Q("damage-vignette");
        deathOverlay = root.Q("death-overlay");
        messageLabel = root.Q<Label>("hud-message");
        if (damageVignette != null)
        {
            if (vignetteTexture == null) vignetteTexture = CreateVignette();
            damageVignette.style.backgroundImage = new StyleBackground(vignetteTexture);
        }
        if (shooter != null && shooter.player != null) playerHealth = shooter.player.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandleDamaged;
            playerHealth.OnDied += HandleDied;
            playerHealth.OnRespawned += HandleRespawned;
        }
        MessageRequested += HandleMessage;
    }

    void OnDisable()
    {
        if (shooter != null) shooter.OnAmmoChanged -= RefreshAmmo;
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandleDamaged;
            playerHealth.OnDied -= HandleDied;
            playerHealth.OnRespawned -= HandleRespawned;
        }
        MessageRequested -= HandleMessage;
    }

    void Start()
    {
        RefreshAmmo();
    }

    void Update()
    {
        if (crosshair == null || equipment == null) return;
        bool hasWeapon = equipment.CurrentWeapon != null;
        bool inventoryOpen = (inventory != null && inventory.IsOpen) || (weaponWheel != null && weaponWheel.IsOpen) || MisionUI.IsReading || MisionHud.ResultOpen;
        bool scoped = shooter != null && shooter.IsScoped;

        //La mira solo aparece mientras se apunta (clic derecho); con el catalejo se usa la suya propia
        bool aiming = shooter != null && shooter.IsAiming;
        crosshair.style.display = hasWeapon && aiming && !inventoryOpen && !scoped ? DisplayStyle.Flex : DisplayStyle.None;
        //Las armas blancas no tienen municion
        ammoPanel.style.display = hasWeapon && !equipment.CurrentWeapon.isMelee ? DisplayStyle.Flex : DisplayStyle.None;
        UpdateHelp(inventoryOpen || scoped);
        UpdatePrompt(hasWeapon && !inventoryOpen);
        UpdateScope(scoped);
        UpdateStamina();
        UpdateHealth();
        UpdateMessage();
        if (!hasWeapon) return;

        //La mira se abre o se cierra suavemente segun la dispersion actual
        float targetGap = crosshairMinGap + shooter.CurrentSpread * crosshairPixelsPerDegree;
        gap = Mathf.Lerp(gap, targetGap, 15f * Time.deltaTime);
        top.style.top = -gap - 12f;
        bottom.style.top = gap;
        left.style.left = -gap - 12f;
        right.style.left = gap;
    }

    // ---------- Ayudas ----------

    //Filas del panel de controles y de la mira, con las teclas dibujadas
    void BuildHelp(VisualElement root)
    {
        var rows = root.Q("help-rows");
        if (rows != null && rows.childCount == 0)
        {
            rows.Add(KeyHints.Row("Moverse", "W", "A", "S", "D"));
            rows.Add(KeyHints.Row("Correr", "Shift"));
            rows.Add(KeyHints.Row("Agacharse (sigilo)", "Ctrl"));
            rows.Add(KeyHints.Row("Saltar", "Espacio"));
            rows.Add(KeyHints.Row("Apuntar", "Clic der."));
            rows.Add(KeyHints.Row("Disparar / atacar con el cuchillo", "Clic izq."));
            rows.Add(KeyHints.Row("Con el cuchillo, agachado y por la espalda: eliminar en silencio", "Clic izq."));
            rows.Add(KeyHints.Row("Recargar", "R"));
            rows.Add(KeyHints.Row("Rueda de armas (mantener)", "Tab"));
            rows.Add(KeyHints.Row("Accesorios", "I"));
            rows.Add(KeyHints.Row("Mostrar / ocultar ayuda", "H"));
        }
        if (helpChip != null && helpChip.childCount == 0) helpChip.Add(KeyHints.Row("Ayuda", "H"));

        var scopeHints = root.Q("scope-hints");
        if (scopeHints != null && scopeHints.childCount == 0)
        {
            scopeHints.Add(KeyHints.Row("Contener la respiración", "Shift"));
            scopeHints.Add(KeyHints.Row("Zoom", "Rueda"));
            scopeHints.Add(KeyHints.Row("Disparar", "Clic izq."));
        }
    }

    //H muestra u oculta el panel; al empezar se ve unos segundos y luego se recoge solo
    void UpdateHelp(bool otherUiOpen)
    {
        if (helpPanel == null) return;
        if (helpAction != null && helpAction.WasPressedThisFrame())
        {
            helpVisible = !helpVisible;
            helpTimer = 0f;
        }
        if (helpTimer > 0f)
        {
            helpTimer -= Time.deltaTime;
            if (helpTimer <= 0f) helpVisible = false;
        }

        bool dead = playerHealth != null && playerHealth.IsDead;
        bool show = helpVisible && !otherUiOpen && !dead;
        helpPanel.EnableInClassList("help-panel--hidden", !show);
        helpChip.EnableInClassList("help-chip--visible", !helpVisible && !otherUiOpen && !dead);
    }

    //Aviso grande abajo en el centro cuando hay que hacer algo: recargar, que no queda municion
    //o que se puede eliminar en silencio a un enemigo con el cuchillo
    void UpdatePrompt(bool canShow)
    {
        if (prompt == null) return;
        bool dead = playerHealth != null && playerHealth.IsDead;
        string key = null, text = null;
        bool warning = false;
        if (canShow && !dead && shooter != null && equipment.CurrentWeapon != null)
        {
            MeleeAttack melee = shooter.melee;
            if (equipment.CurrentWeapon.isMelee)
            {
                //Remate silencioso disponible: enemigo de espaldas o dormido al alcance
                if (melee != null && melee.TakedownTarget != null)
                {
                    key = "Clic izq.";
                    text = melee.TargetAsleep ? "Eliminar mientras duerme" : "Eliminar en silencio";
                }
            }
            else if (shooter.IsReloading) text = "Recargando...";
            else if (shooter.MagazineAmmo == 0 && shooter.ReserveAmmo > 0) { key = "R"; text = "Recargar"; }
            else if (shooter.MagazineAmmo == 0) { text = "Sin munición"; warning = true; }
        }

        prompt.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (text == null) return;
        promptKey.style.display = key != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (key != null) promptKey.text = key;
        promptText.text = text;
        prompt.EnableInClassList("prompt--warning", warning);
    }

    // ---------- Vida y daño ----------

    void UpdateHealth()
    {
        if (playerHealth == null || healthFill == null) return;
        float ratio = playerHealth.Health / Mathf.Max(playerHealth.maxHealth, 1f);
        healthFill.style.width = Length.Percent(ratio * 100f);
        healthFill.EnableInClassList("health-fill--low", ratio < 0.3f);

        //Borde rojo: destello al recibir un disparo y fijo cuando queda poca vida
        damageFlash = Mathf.MoveTowards(damageFlash, 0f, 2f * Time.deltaTime);
        float lowHealth = Mathf.Clamp01((0.4f - ratio) / 0.4f) * 0.55f;
        if (damageVignette != null) damageVignette.style.opacity = Mathf.Max(damageFlash, lowHealth);
    }

    void HandleDamaged(float amount)
    {
        damageFlash = Mathf.Clamp01(damageFlash + 0.35f + amount / 60f);
    }

    void HandleDied()
    {
        if (deathOverlay == null) return;
        deathOverlay.style.display = DisplayStyle.Flex;
        deathOverlay.schedule.Execute(() => deathOverlay.AddToClassList("death-overlay--visible"));
    }

    void HandleRespawned()
    {
        if (deathOverlay == null) return;
        deathOverlay.RemoveFromClassList("death-overlay--visible");
        deathOverlay.style.display = DisplayStyle.None;
        damageFlash = 0f;
    }

    //Textura del borde: transparente en el centro y roja hacia los bordes
    static Texture2D CreateVignette()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                pixels[y * size + x] = new Color32(170, 18, 10, (byte)(a * 220f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    // ---------- Avisos ----------

    void HandleMessage(string text)
    {
        if (messageLabel == null) return;
        messageLabel.text = text;
        messageLabel.AddToClassList("hud-message--visible");
        messageTimer = 2.5f;
    }

    void UpdateMessage()
    {
        if (messageTimer <= 0f || messageLabel == null) return;
        messageTimer -= Time.deltaTime;
        if (messageTimer <= 0f) messageLabel.RemoveFromClassList("hud-message--visible");
    }

    //Resistencia al correr: la barra aparece al gastarla y se pone roja si el jugador esta agotado
    void UpdateStamina()
    {
        if (stamina == null || shooter == null || shooter.player == null) return;
        playerController p = shooter.player;
        stamina.EnableInClassList("stamina--visible", p.Stamina < 0.999f);
        staminaFill.style.width = Length.Percent(p.Stamina * 100f);
        staminaFill.EnableInClassList("stamina-fill--exhausted", p.IsExhausted);
    }

    //Mira del catalejo: aumentos y respiracion
    void UpdateScope(bool scoped)
    {
        if (scopeLayer == null) return;
        scopeLayer.style.display = scoped ? DisplayStyle.Flex : DisplayStyle.None;
        if (!scoped) return;
        scopeZoom.text = shooter.ScopeMagnification.ToString("0.0") + "x";
        breathFill.style.width = Length.Percent(shooter.Breath * 100f);
        breathFill.EnableInClassList("scope-breath-fill--holding", shooter.HoldingBreath);
        breathFill.EnableInClassList("scope-breath-fill--empty", !shooter.HoldingBreath && shooter.Breath < 0.5f);
    }

    void RefreshAmmo()
    {
        if (magLabel == null || equipment == null || shooter == null) return;
        ItemData weapon = equipment.CurrentWeapon;
        if (weapon == null) return;
        weaponName.text = weapon.displayName;
        magLabel.text = shooter.MagazineAmmo.ToString();
        reserveLabel.text = "/ " + shooter.ReserveAmmo;
        magLabel.EnableInClassList("ammo-mag--empty", shooter.MagazineAmmo == 0);
        //El aviso de recarga se muestra en grande abajo en el centro (UpdatePrompt)
        reloadLabel.style.display = DisplayStyle.None;
    }
}
