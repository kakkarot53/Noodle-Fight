using UnityEngine;

public class HealObj : MonoBehaviour
{
    [SerializeField] private GameObject model ;
    [Header("Idle Settings")]
    [SerializeField] private float buoyancyVector;      //how much y axis goes up and down
    [SerializeField] private float buoyancyDuration;    //how fast does the obj go one dir
    void Start()
    {
        Idle();
    }

    public void SetActiveModel(bool _b)
    {
        model.SetActive(_b);
    }

    private void Idle()
    {
        Vector3 startPos = model.transform.position;

        // Floating up and down forever
        LeanTween.moveY(model, startPos.y + buoyancyVector, buoyancyDuration)
            .setEaseInOutSine()
            .setLoopPingPong(); // loops infinitely up & down
    }
}
