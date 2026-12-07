using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

//Carta de mision del buzon: muestra el cartel "SE BUSCA" y despues la hoja de los osos.
//El texto aparece letra a letra; Continuar, E, Espacio o clic lo completan y pasan de pagina.
[RequireComponent(typeof(UIDocument))]
public class MisionUI : MonoBehaviour
{
    public playerController player;
    public CamaraController cameraController;

    [Tooltip("Letras por segundo del efecto maquina de escribir")]
    public float letrasPorSegundo = 40f;

    //Lo consultan la pausa, el inventario, la rueda y el HUD para no reaccionar mientras se lee
    public static bool IsReading { get; private set; }
    //Frame en que se cerro: la pausa lo usa para no abrirse con el mismo Esc
    public static int ClosedFrame { get; private set; } = -1;
    //Se lanza al pulsar "Aceptar mision" en la ultima pagina (cerrar con Esc no la acepta)
    public static event System.Action<MisionData> OnAceptada;

    private VisualElement overlay, cartel, hojaOsos, pieCartel, pieOsos, controles;
    private Label prompt, subtitulo, encabezado, dialogoCartel, tituloOsos, dialogoOsos, contador;
    private Button continuarButton;
    private InputAction interactAction;

    private MisionData mision;
    private readonly List<string> paginas = new List<string>();
    private int paginasDelCartel;
    private int pagina;
    private string textoCompleto = "";
    private float letrasVisibles;
    private int openedFrame = -1;
    private float previousTimeScale = 1f;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        overlay = root.Q<VisualElement>("overlay");
        cartel = root.Q<VisualElement>("cartel");
        hojaOsos = root.Q<VisualElement>("hoja-osos");
        pieCartel = root.Q<VisualElement>("pie-cartel");
        pieOsos = root.Q<VisualElement>("pie-osos");
        controles = root.Q<VisualElement>("controles");
        prompt = root.Q<Label>("prompt");
        subtitulo = root.Q<Label>("subtitulo");
        encabezado = root.Q<Label>("encabezado");
        dialogoCartel = root.Q<Label>("dialogo-cartel");
        tituloOsos = root.Q<Label>("titulo-osos");
        dialogoOsos = root.Q<Label>("dialogo-osos");
        contador = root.Q<Label>("contador");
        continuarButton = root.Q<Button>("btn-continuar");

        continuarButton.clicked += Avanzar;
        overlay.RegisterCallback<ClickEvent>(OnOverlayClick);
        overlay.style.display = DisplayStyle.None;
        prompt.style.display = DisplayStyle.None;

        if (player != null) interactAction = player.GetComponent<PlayerInput>().actions["Interact"];
    }

    void OnDisable()
    {
        if (continuarButton != null) continuarButton.clicked -= Avanzar;
        if (overlay != null) overlay.UnregisterCallback<ClickEvent>(OnOverlayClick);
    }

    void OnDestroy()
    {
        //Si se cambia de escena con la carta abierta, el tiempo no debe quedarse congelado
        if (IsReading)
        {
            IsReading = false;
            Time.timeScale = previousTimeScale;
        }
    }

    // ---------- API para el buzon ----------

    public InputAction InteractAction => interactAction;

    public void MostrarAviso(bool visible)
    {
        if (prompt == null) return;
        prompt.style.display = visible && !IsReading ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void Abrir(MisionData data)
    {
        if (overlay == null || data == null || IsReading) return;
        mision = data;

        paginas.Clear();
        paginas.AddRange(mision.paginasCartel);
        paginasDelCartel = paginas.Count;
        paginas.AddRange(mision.paginasOsos);
        if (paginas.Count == 0) return;

        subtitulo.text = mision.subtitulo;
        encabezado.text = mision.encabezado;
        tituloOsos.text = mision.tituloOsos;

        IsReading = true;
        openedFrame = Time.frameCount;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        SetInputBlocked(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        prompt.style.display = DisplayStyle.None;
        overlay.style.display = DisplayStyle.Flex;
        MostrarPagina(0);
    }

    public void Cerrar()
    {
        if (!IsReading) return;
        IsReading = false;
        ClosedFrame = Time.frameCount;
        overlay.style.display = DisplayStyle.None;
        Time.timeScale = previousTimeScale;
        SetInputBlocked(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // ---------- Bucle ----------

    void Update()
    {
        if (!IsReading) return;

        //Maquina de escribir con tiempo real, porque el juego esta congelado
        if (letrasVisibles < textoCompleto.Length)
        {
            letrasVisibles = Mathf.Min(textoCompleto.Length, letrasVisibles + letrasPorSegundo * Time.unscaledDeltaTime);
            RefrescarTexto();
        }

        //La misma E que abrio la carta no debe pasar de pagina
        if (Time.frameCount == openedFrame) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cerrar();
            return;
        }
        bool avanzar = (interactAction != null && interactAction.WasPressedThisFrame())
                       || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame));
        if (avanzar) Avanzar();
    }

    //Primera pulsacion: completa el texto. Segunda: pasa de pagina (o cierra en la ultima)
    void Avanzar()
    {
        if (!IsReading) return;
        if (letrasVisibles < textoCompleto.Length)
        {
            letrasVisibles = textoCompleto.Length;
            RefrescarTexto();
            return;
        }
        if (pagina + 1 < paginas.Count) MostrarPagina(pagina + 1);
        else
        {
            MisionData aceptada = mision;
            Cerrar();
            OnAceptada?.Invoke(aceptada);
        }
    }

    //Clic en cualquier parte de la carta (el boton ya tiene su propio evento)
    void OnOverlayClick(ClickEvent evt)
    {
        if (evt.target is VisualElement target && continuarButton.Contains(target)) return;
        Avanzar();
    }

    void MostrarPagina(int index)
    {
        pagina = index;
        bool enCartel = pagina < paginasDelCartel;
        cartel.style.display = enCartel ? DisplayStyle.Flex : DisplayStyle.None;
        hojaOsos.style.display = enCartel ? DisplayStyle.None : DisplayStyle.Flex;
        (enCartel ? pieCartel : pieOsos).Add(controles);

        //El contador es por hoja: "2 / 4" en el cartel, "1 / 3" en la hoja de los osos
        int total = enCartel ? paginasDelCartel : paginas.Count - paginasDelCartel;
        int actual = enCartel ? pagina + 1 : pagina - paginasDelCartel + 1;
        contador.text = actual + " / " + total;

        bool ultima = pagina == paginas.Count - 1;
        continuarButton.text = ultima ? mision.textoAceptar : mision.textoContinuar + " »";

        dialogoCartel.text = "";
        dialogoOsos.text = "";
        textoCompleto = paginas[pagina] ?? "";
        letrasVisibles = 0f;
        RefrescarTexto();
    }

    //El resto del texto se escribe transparente para que las lineas no salten mientras aparece
    void RefrescarTexto()
    {
        int visibles = Mathf.FloorToInt(letrasVisibles);
        string texto = visibles >= textoCompleto.Length
            ? textoCompleto
            : textoCompleto.Substring(0, visibles) + "<alpha=#00>" + textoCompleto.Substring(visibles);
        Label destino = pagina < paginasDelCartel ? dialogoCartel : dialogoOsos;
        destino.text = texto;
    }

    void SetInputBlocked(bool blocked)
    {
        if (player != null) player.InputBlocked = blocked;
        if (cameraController != null) cameraController.InputBlocked = blocked;
    }
}
