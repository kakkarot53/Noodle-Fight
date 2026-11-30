using System;
using System.Drawing;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [HideInInspector] public Transform trackedObj;  //controller is set here
    [Header("Player Stat Values")]
    [SerializeField] private float minRotThres; //minimum rotation before assumed they wanna turn left/right
    [SerializeField] private float minPosThres; //minimum rotation before assumed they wanna turn left/right

    [SerializeField] private GameObject playerObj;

    [Header("Idle Settings")]
    [SerializeField] private float buoyancyVector;      //how much y axis goes up and down
    [SerializeField] private float buoyancyDuration;    //how fast does the obj go one dir

    [Header("Lane Settings")]
    [SerializeField] private float laneDistance = 2f;       //dist between lanes (3 ?)
    [SerializeField] private float laneChangeTime = 0.25f;  //how long does it take to go from 1 lane to the next
    private int currentLane = 0;

    [Header("Sway Settings")]
    [SerializeField] private float swayAngle = 7f;          //how much should the obj tilt in one dir to signify movement          
    [SerializeField] private float swayDuration = 0.15f;    //how long does the tilt take

    private bool isRotating = false;
    private Vector3 initPos;

    public static PlayerController instance;

    private void Awake()
    {
        if(instance == null)
            instance = this;
    }

    private void Start()
    {
        initPos = this.transform.position;
        Idle();
    }

    public void ResetPos()
    {
        this.transform.position = initPos;
    }

    private void Idle()
    {
        Vector3 startPos = playerObj.transform.position;

        // Floating up and down forever
        LeanTween.moveY(playerObj, startPos.y + buoyancyVector, buoyancyDuration)
            .setEaseInOutSine()
            .setLoopPingPong(); // loops infinitely up & down
    }

    public void ChangeLane(int _val)
    {
        int previousLane = currentLane;
        int newLane = Mathf.Clamp(currentLane + _val, -1, 1);

        if (newLane != currentLane)
        {
            // lane actually changed
            currentLane = newLane;
            // Debug.Log($"changing lanes, from {previousLane} to {newLane}");
            MoveToLane(currentLane, _val);
        }
        else
        {
            // clamp was triggered (already at edge)
            SwayObj(_val);
        }
    }

    private void MoveToLane(int lane, int direction)
    {
        float targetX = lane * laneDistance;

        // Cancel only movement/rotation tweens (not float idle)
        LeanTween.cancel(gameObject);
        isRotating = false; //add just in case the rocking check stops working

        // Smooth lane movement
        LeanTween.moveLocalX(gameObject, targetX, laneChangeTime)
            .setEaseOutQuad();

        // Tilt slightly
        float tiltAngle = direction * -10f;
        LeanTween.rotateZ(gameObject, tiltAngle, laneChangeTime * 0.5f)
            .setEaseOutQuad()
            .setOnComplete(() =>
            {
                LeanTween.rotateZ(gameObject, 0f, laneChangeTime * 0.5f)
                    .setEaseInOutSine();
            });
    }

    private void SwayObj(int direction)
    {
        // Small rock or bounce

        //prevent spam
        if (isRotating) return;

        isRotating = true;
        float angle = direction == 0 ? 5f : direction * -swayAngle;

        LeanTween.cancel(gameObject, false);

        LeanTween.rotateZ(gameObject, angle, swayDuration)
            .setEaseInOutSine()
            .setLoopPingPong(1)
            .setOnComplete(() =>
            {
                transform.rotation = Quaternion.Euler(0, 0, 0); // reset for safety
                isRotating = false;
            });

    }
}
