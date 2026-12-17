using UnityEngine;

public class HealObj : MonoBehaviour
{
    [SerializeField] private GameObject model;
    [Header("Idle Settings")]
    [SerializeField] private float buoyancyVector;      //how much y axis goes up and down
    [SerializeField] private float buoyancyDuration;    //how fast does the obj go one dir

    private BoxCollider col;                            //the BoxCollider on this object (Heal layer)
    private int wallLayerMask;

    /// True while the item is visible AND collectable.
    public bool IsAvailable => model != null && model.activeSelf;

    private void Awake()
    {
        col = GetComponent<BoxCollider>();
        wallLayerMask = LayerMask.GetMask("Walls");
    }

    void Start()
    {
        Idle();
    }

    /// Shows / hides the model AND switches the collider with it,
    /// otherwise a hidden item could still be "collected" by driving through it.
    public void SetActiveModel(bool _b)
    {
        model.SetActive(_b);

        if (col == null) col = GetComponent<BoxCollider>();
        if (col != null) col.enabled = _b;
    }
    private void Idle()
    {
        Vector3 startPos = model.transform.position;

        // Floating up and down forever
        LeanTween.moveY(model, startPos.y + buoyancyVector, buoyancyDuration)
            .setEaseInOutSine()
            .setLoopPingPong(); // loops infinitely up & down
    }

    //public bool IsOverlappingWall()
    //{
    //    if (col == null) col = GetComponent<BoxCollider>();
    //    if (col == null) return false;

    //    Vector3 worldCenter = transform.TransformPoint(col.center);
    //    Vector3 worldHalfExtents = Vector3.Scale(col.size * 0.5f, transform.lossyScale);

    //    Collider[] hits = Physics.OverlapBox(
    //        worldCenter,
    //        worldHalfExtents,
    //        transform.rotation,
    //        wallLayerMask,
    //        QueryTriggerInteraction.Collide
    //    );

    //    return hits.Length > 0;
    //}
}
