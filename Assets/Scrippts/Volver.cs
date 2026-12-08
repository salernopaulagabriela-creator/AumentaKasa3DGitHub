using UnityEngine;
using UnityEngine.SceneManagement;

public class Volver : MonoBehaviour
{
    public void IrAlCatalogo()
    {
        SceneManager.LoadScene(Seleccion.escenaCatalogo);
    }
}