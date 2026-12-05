using SerializableTypes.Biology;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugManager;

public class SegmentManager : MonoBehaviour
{
    [Header("Referencias")]
    public CompleteCellEditorUiManger PhaseManager;
    public UIDocument iDoc; //suena a Apple
    //iDocument
    public GameObject MetaballPrefab;
    public Metaball Selected;
    public List<Metaball> Segments;
    public GizmoManager GizmoManager;
    public CameraOrbitController cameraStuff;
    public Transform MarchCenter;//centro del MarchingCubes, xd
    private Button Add;
    private Button Remove;
    private Slider Rad;
    [Header("estado")]
    public bool IsInUI;
    bool HasTOloadCreture(out MicrobeData DataToload)
    {
        DataToload = null;
        if (CrossScenePackageSender.Instance != null)
        {
            var Mailman = CrossScenePackageSender.Instance;
            if (Mailman.IsThereAnyTypedMailForHim<MicrobeData>("MC.SegmentManager", out var F))
            {
                var Paquete = F[0];
                if (Paquete.Contents != null)
                {
                    DataToload = Paquete.Contents;
                    return true;
                }
            }
        }
        return false;
    }
    // Start is called before the first frame update
    void Start()
    {
        iDoc = PhaseManager.iDocument;
        var root = iDoc.rootVisualElement;
        Add = root.Q<Button>("Crr");
        Remove = root.Q<Button>("Brr");
        Rad = root.Q<Slider>("rad");
        Add.clicked += AddSegment;
        Remove.clicked += RemoveSegment;
        if (cameraStuff != null)
        {
            cameraStuff.OnPressUIToggle += toggleUI;
        }
        if (HasTOloadCreture(out var GGG))
        {
            if (GGG == null)
                Debug.LogError("======???????????? NO SE QUE PASO AUXILIO ??????????======");
            MetaballManager.Instance.DestroyAllMetaballs();
            StartCoroutine(SpawnSegmnts(GGG));
        }

    }
    public IEnumerator SpawnSegmnts(MicrobeData GGG)
    {

        int i = 0;
        foreach (var G in GGG.Segments)
        {
            var segGO = Instantiate(MetaballPrefab, MarchCenter.position + G.transform.Pos, Quaternion.identity, MarchCenter);

            Debug.Log($"Creando Segmento {i} en {G.transform.Pos + MarchCenter.position}");
            yield return null; //espera un frame para que IDK
            var seg = segGO.GetComponent<Metaball>();
            Segments.Add(seg);

            i++;
            yield return null; //espera un frame para que IDK
        }
        PhaseManager.saver.partmanager.QueQUeLoadMicrobe(GGG); //aun no se ha inizializado el PartManager, pero esto es para asegurar que se cargue el microbio antes de que el PartManager intente acceder a los segmentos, lo cual causaria errores porque el PartManager intentaria acceder a una lista de segmentos vacia, ya que esta clase es la encargada de llenar esa lista. 

    }
    private void RemoveSegment()
    {
        Segments.Remove(Selected);
        if (Selected != null)
            Destroy(Selected.gameObject);
    }

    void toggleUI()
    {

        IsInUI = !IsInUI;

        cameraStuff.DisableCursor = IsInUI; // SI estamos en Ui el cursor no se axtiva para que podamos seecionar elementos de UI 
        GizmoManager.enabled = !IsInUI;

        Debug.Log(
            IsInUI
            ? "🧩 UI MODE: tocando botones como persona civilizada"
            : "🔧 GIZMO MODE: moviendo METABOLAS"
        );
    }
    private void AddSegment()
    {
        var f = Instantiate(MetaballPrefab);

        Segments.Add(f.GetComponent<Metaball>());
    }
    Metaball OldSelected;
    // Update is called once per frame
    void Update()
    {
        if ((PhaseManager.currentCat & CurrentCategory.Body) == CurrentCategory.Body)
        {
            if (GizmoManager.objetoActivo == null)
            {
                Selected = null;
            }
            else
            if (GizmoManager.objetoActivo.gameObject.TryGetComponent<Metaball>(out Metaball metaball))
            {
                Selected = metaball;
                if (OldSelected != Selected)
                    Rad.value = Selected.Radius;
                else Selected.Radius = Rad.value;
            }
            else
            {
                Selected = null;
            }
        }
        List<Metaball> Dirty = new List<Metaball>();
        foreach (Metaball metab in Segments)
        {
            if (metab == null)
                Dirty.Add(metab);

            try
            {
                if (metab.TryGetComponent<GizSelectable>(out var ar))
                {
                    ar.IsMovable = ((PhaseManager.currentCat & CurrentCategory.Body) == CurrentCategory.Body);
                }
            }
            catch (System.Exception)
            {
                Dirty.Add(metab);//por si no lo detecta el Nullcheck.
            }
        }
        foreach (var item in Dirty)
        {
            Segments.Remove(item);// por si se destruyen Metaballs desde otro lado, no se que clase de brujeria podria causar eso pero bueno, prevenidos estamos

            //la brujeria se llama CARGAR un mirobio nuevo, lo que destruye las Metaballs viejas, entonces esto es necesario para evitar referencias a objetos destruidos
        }
        OldSelected = Selected;

    }
}
