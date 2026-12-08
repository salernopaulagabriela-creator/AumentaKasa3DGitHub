using UnityEngine;
using UnityEngine.SceneManagement;

public class Catalogo : MonoBehaviour
{
    public string nombreEscenaAR = "MundoRA";

    // Para los botones de categoría: abre otro catálogo
    public void IrAEscena(string nombreEscena)
    {
        SceneManager.LoadScene(nombreEscena);
    }

    // Para los botones de mueble: guarda la elección y abre la RA
    public void ElegirMueble(int indice)
    {
        Seleccion.indice = indice;
        Seleccion.escenaCatalogo = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(nombreEscenaAR);
    }
}