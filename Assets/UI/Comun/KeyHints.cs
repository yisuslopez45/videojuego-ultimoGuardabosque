using UnityEngine.UIElements;

//Crea filas de ayuda con teclas dibujadas: [Tecla] Descripcion. Estilos en UI/Comun/Teclas.uss.
//Ejemplo: KeyHints.Row("Correr", "Shift")  o  KeyHints.Row("Moverse", "W", "A", "S", "D")
public static class KeyHints
{
    //Varias teclas seguidas; si una tecla es "/" o "+" se dibuja como separador
    public static VisualElement Row(string text, params string[] keys)
    {
        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.AddToClassList("hint-row");
        foreach (string key in keys)
        {
            var label = new Label(key) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(key == "/" || key == "+" ? "hint-join" : "key");
            row.Add(label);
        }
        if (!string.IsNullOrEmpty(text))
        {
            var description = new Label(text) { pickingMode = PickingMode.Ignore };
            description.AddToClassList("hint-text");
            row.Add(description);
        }
        return row;
    }
}
