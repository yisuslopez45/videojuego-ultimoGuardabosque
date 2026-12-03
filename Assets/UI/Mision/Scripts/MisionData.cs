using System.Collections.Generic;
using UnityEngine;

//Textos de una mision que se lee en el buzon: primero el cartel "SE BUSCA" y despues la hoja de los osos.
//Para crear otra: clic derecho en Project > Create > Guardabosque > Mision
[CreateAssetMenu(menuName = "Guardabosque/Mision", fileName = "NuevaMision")]
public class MisionData : ScriptableObject
{
    [Header("Cartel")]
    [Tooltip("Texto de la franja entre las lineas dobles del cartel")]
    public string subtitulo = "CAZADORES FURTIVOS";
    [Tooltip("Texto de la barra oscura del cartel")]
    public string encabezado = "MISIÓN DEL GUARDABOSQUE";
    [TextArea(2, 5)]
    public List<string> paginasCartel = new List<string>();

    [Header("Hoja de los osos")]
    public string tituloOsos = "LOS ÚLTIMOS OSOS";
    [TextArea(2, 5)]
    public List<string> paginasOsos = new List<string>();

    [Header("Botones")]
    public string textoContinuar = "Continuar";
    public string textoAceptar = "Aceptar misión";
}
