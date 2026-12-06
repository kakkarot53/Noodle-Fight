using UnityEngine;

public class NoodleHitbox : MonoBehaviour
{
    [SerializeField] private NoodleController controller;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponentInParent<NoodleController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (controller != null)
            controller.HandleObstacleTrigger(other);
    }
}
