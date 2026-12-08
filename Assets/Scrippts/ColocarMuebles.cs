using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public enum PlacementType { Floor, Wall }

[System.Serializable]
public class FurnitureItem
{
    public string name;
    public GameObject prefab;
    public PlacementType placement;
}

public class ColocarMuebles : MonoBehaviour
{
    public FurnitureItem[] items;
    public float escalaMin = 0.3f;   // mínimo respecto del tamaño original
    public float escalaMax = 3f;     // máximo respecto del tamaño original

    private int selectedIndex = -1;
    private ARRaycastManager raycastManager;
    private ARPlaneManager planeManager;
    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private GameObject actual;       // el mueble ya colocado
    private Vector3 escalaOriginal;
    private bool actualEsPared;
    private bool ignorarToque;       // true si el toque empezó sobre un botón

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        planeManager = GetComponent<ARPlaneManager>();
    }

    void Start()
    {
        selectedIndex = Seleccion.indice;
    }

    void Update()
    {
        if (selectedIndex < 0 || selectedIndex >= items.Length) return;

        // 1) Si todavía no hay mueble, intentar que aparezca en el centro
        if (actual == null)
        {
            IntentarAparecer();
            return;
        }

        // 2) Si ya hay mueble, manipularlo
        if (Input.touchCount == 1)
            Mover(Input.GetTouch(0));
        else if (Input.touchCount >= 2)
            EscalarYRotar(Input.GetTouch(0), Input.GetTouch(1));
        else
            ManipularConMouse(); // solo para probar en el Editor
    }

    // ---------- APARECER ----------
    void IntentarAparecer()
    {
        Vector2 centro = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (!raycastManager.Raycast(centro, hits, TrackableType.PlaneWithinPolygon)) return;

        ARRaycastHit hit = hits[0];
        ARPlane plane = planeManager.GetPlane(hit.trackableId);
        if (plane == null) return;

        FurnitureItem item = items[selectedIndex];
        bool esPared = plane.alignment == PlaneAlignment.Vertical;
        if (!Compatible(item, esPared)) return;

        Quaternion rotacion = esPared
            ? Quaternion.LookRotation(-plane.normal, Vector3.up)
            : hit.pose.rotation;

        actual = Instantiate(item.prefab, hit.pose.position, rotacion);
        escalaOriginal = actual.transform.localScale;
        actualEsPared = esPared;
    }

    // ---------- MOVER ----------
    void Mover(Touch t)
    {
        if (t.phase == TouchPhase.Began)
            ignorarToque = EventSystem.current.IsPointerOverGameObject(t.fingerId);

        if (ignorarToque) return;
        if (t.phase != TouchPhase.Moved) return;

        MoverA(t.position);
    }

    void MoverA(Vector2 posPantalla)
    {
        if (!raycastManager.Raycast(posPantalla, hits, TrackableType.PlaneWithinPolygon)) return;

        ARRaycastHit hit = hits[0];
        ARPlane plane = planeManager.GetPlane(hit.trackableId);
        if (plane == null) return;

        bool esPared = plane.alignment == PlaneAlignment.Vertical;
        if (!Compatible(items[selectedIndex], esPared)) return;

        actual.transform.position = hit.pose.position;
    }

    // ---------- ESCALAR Y ROTAR ----------
    void EscalarYRotar(Touch t0, Touch t1)
    {
        if (t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
            ignorarToque = EventSystem.current.IsPointerOverGameObject(t0.fingerId)
                        || EventSystem.current.IsPointerOverGameObject(t1.fingerId);
        if (ignorarToque) return;

        Vector2 antes0 = t0.position - t0.deltaPosition;
        Vector2 antes1 = t1.position - t1.deltaPosition;
        Vector2 vectorAntes = antes1 - antes0;
        Vector2 vectorAhora = t1.position - t0.position;

        // Escala (pellizcar)
        float distAntes = vectorAntes.magnitude;
        float distAhora = vectorAhora.magnitude;
        if (distAntes > 0.01f)
        {
            float factor = distAhora / distAntes;
            Aplicar(factor);
        }

        // Rotación (girar dedos)
        float angulo = Vector2.SignedAngle(vectorAntes, vectorAhora);
        Rotar(angulo);
    }

    void Aplicar(float factor)
    {
        Vector3 nueva = actual.transform.localScale * factor;
        float k = nueva.x / escalaOriginal.x;
        k = Mathf.Clamp(k, escalaMin, escalaMax);
        actual.transform.localScale = escalaOriginal * k;
    }

    void Rotar(float anguloPantalla)
    {
        if (actualEsPared)
            actual.transform.Rotate(actual.transform.forward, anguloPantalla, Space.World);
        else
            actual.transform.Rotate(Vector3.up, -anguloPantalla, Space.World);
    }

    // ---------- MOUSE (solo Editor) ----------
    void ManipularConMouse()
    {
        if (Input.GetMouseButtonDown(0))
            ignorarToque = EventSystem.current.IsPointerOverGameObject();

        if (Input.GetMouseButton(0) && !ignorarToque)
            MoverA(Input.mousePosition);

        float rueda = Input.mouseScrollDelta.y;
        if (rueda != 0) Aplicar(1f + rueda * 0.1f);
    }

    bool Compatible(FurnitureItem item, bool esPared)
    {
        if (item.placement == PlacementType.Wall && !esPared) return false;
        if (item.placement == PlacementType.Floor && esPared) return false;
        return true;
    }
}