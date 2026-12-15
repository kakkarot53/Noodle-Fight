using System;
using TMPro;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Tracked Obj")]
    [SerializeField] private Transform leftCont;  //controller is set here
    [SerializeField] private Transform rightCont;  //controller is set here
    
    [Header("Player Stat Values")]
    [SerializeField] private Vector2 rotThres; //minimum & maximum rotation before assumed they wanna turn left/right
    [SerializeField] private Vector2 posThres; //minimum & maximum position before assumed they wanna turn left/right
    [SerializeField] private Vector2 sizeThres; //minimum & maximum size this can take

    [Header("Movement")]
    [Tooltip("Roughly only 60% of the value is being used")]
    [SerializeField] private float maxLateralSpeed = 6f;
    [SerializeField] private float lateralSmoothing = 12f;
    [SerializeField] private float levelWidth = 6f;             //player will be clamped into this
    private float halfWidth => levelWidth * 0.5f;

    [Header("Steering Input Range")]                        //this is the min amount of values before assumed as 1
    [SerializeField] private float posReach = 0.25f;        
    [SerializeField] private float maxRollAngle = 45f;      
    [SerializeField] private bool invertRoll = false;       //flip if twisting feels backwards

    [Header("Obstacle")]
    [SerializeField] private int laneCount = 3;             //only used for spawning, the player never snaps to these
    [SerializeField] private float laneReach = 0.25f;       //meters the left hand must travel from centre to reach the outermost lane
    [SerializeField] private bool invertLaneAxis = false;   //flip if left/right lanes feel swapped

    [Header("References")]
    [SerializeField] private GameObject playerObj;
    [SerializeField] private NoodleController noodle;

    [Header("Testing")]
    [SerializeField] private bool autoStart = true;         //FIX: turn OFF once GameManager starts the round
    [SerializeField] private float autoStartDelay = 0.5f;   //FIX: wait for VR tracking before calibrating
    [SerializeField] private TMP_Text dbgTxt;
    //easier refs
    private Rigidbody rb;
    public NoodleController Noodle => noodle;
    public int LaneCount => laneCount;
    public int currLane { private set; get; }  //spawn randomized obstacle on this lane
    public float SteerInput { get; private set; } // just for debugging
    
    private Vector3 initPos;
    private Vector3 initScale;
    private Vector3 rContInitPos;
    private Quaternion rContInitRot;
    private Vector3 lContInitPos;
    private Quaternion lContInitRot;

    private bool canMove = false;
    private float velocity;
    private int tiltDir = 0;

    public static PlayerController instance;

    [Header("Finale Fall")]
    [SerializeField] private float fallForwardSpeed = 2f;   //small push toward the waterfall edge
    private RigidbodyConstraints moveConstraints;
    private Collider[] allColliders;
    private bool isFalling;

    private void Awake()
    {
        if(instance == null)
            instance = this;

        initPos = this.transform.position;
        initScale = this.transform.localScale;
        currLane = laneCount / 2;
        rb = this.GetComponent<Rigidbody>();
        // in Awake(), after rb = GetComponent<Rigidbody>():
        moveConstraints = rb.constraints;
        allColliders = GetComponentsInChildren<Collider>();

    }

    private void Start()
    {
        if (autoStart) Invoke(nameof(AutoStart), autoStartDelay);
    }
    private void AutoStart()
    {
        Calibrate();
        SetCanMove(true);
    }

    #region Public API
    public void ResetPlayer()
    {
        isFalling = false;
        rb.useGravity = false;
        rb.constraints = moveConstraints;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        EnableAllColl(true);
        CancelInvoke(nameof(EnableCollidersAgain));

        transform.position = initPos;
        rb.position = initPos;
        NoodleController.instance.ResetState();
        velocity = 0f;
        SteerInput = 0f;
        SetTilt(0);
    }
    public void Calibrate()
    {
        if (rightCont != null)
        {
            rContInitPos = rightCont.localPosition;
            rContInitRot = Quaternion.identity;
        }
        if (leftCont != null)
        {
            lContInitPos = leftCont.localPosition;
            lContInitRot = Quaternion.identity;
        }

        currLane = laneCount / 2;
    }
    public void SetCanMove(bool _b)
    {
        canMove = _b;
        if (!_b)
        {
            velocity = 0f;
            SteerInput = 0f;
            SetTilt(0);
        }
    }

    public void ChangeSize(float healthVal)
    {
        //assuming health is inp with 1/3, 2/5, etc
        float _size = healthVal * (sizeThres.y - sizeThres.x);
        gameObject.transform.localScale = initScale * (sizeThres.x + _size);
    }
    public void StartFall()
    {
        if (isFalling) return;
        isFalling = true;
        SetCanMove(false);

        EnableAllColl(false);
        rb.constraints = RigidbodyConstraints.FreezeRotation;     // Y and Z are free now
        rb.useGravity = true;
        rb.linearVelocity = Vector3.forward * fallForwardSpeed;

        Invoke(nameof(EnableCollidersAgain), .5f);
    }

    private void EnableCollidersAgain() => EnableAllColl(true);
    private void EnableAllColl(bool _b)
    {
        foreach (Collider c in allColliders) c.enabled = _b;   // fall through the water, no more hits
    }
    #endregion
    private void Update()
    {
        if (!canMove || rightCont == null || leftCont == null)
        {
            SteerInput = 0f;
            return;
        }

        UpdateLeftLane();

        SteerInput = ReadSteer();

        int dir = Mathf.Abs(SteerInput) > 0.01f ? (int)Mathf.Sign(SteerInput) : 0;
        if (dir != tiltDir) SetTilt(dir);

            //dbgTxt.text = $"LCont: {currLane}" +
            //    $"\nInp: {SteerInput}";
    }
    //physics movement = rigidbody as always
    private void FixedUpdate()
    {
        if (!canMove) return;
        Move(SteerInput);
    }

    #region private Func
    private void UpdateLeftLane()
    {
        if (leftCont == null) return;

        // -1 (far left) .. 1 (far right), relative to the calibrated centre
        float posnorm = Mathf.Clamp((leftCont.localPosition.x - lContInitPos.x) / laneReach, -1f, 1f);
        
        Quaternion rel = Quaternion.Inverse(lContInitRot) * leftCont.localRotation;
        float rollDeg = Mathf.DeltaAngle(0f, rel.eulerAngles.z);
        float rotNorm = Mathf.Clamp(-rollDeg / maxRollAngle, -1f, 1f);

        float norm = Mathf.Abs(posnorm) >= Mathf.Abs(rotNorm) ? posnorm : rotNorm;
        if (invertLaneAxis) norm = -norm;

        // split -1..1 into laneCount equal buckets
        float t = (norm + 1f) * 0.5f;
        currLane = Mathf.Clamp(Mathf.FloorToInt(t * laneCount), 0, laneCount - 1);
    }

    private float ReadSteer()
    {
        // position: hand left/right of calibrated centre
        float posNorm = Mathf.Clamp((rightCont.localPosition.x - rContInitPos.x) / posReach, -1f, 1f);

        // rotation: wrist roll relative to calibrated pose
        Quaternion rel = Quaternion.Inverse(rContInitRot) * rightCont.localRotation;
        float rollDeg = Mathf.DeltaAngle(0f, rel.eulerAngles.z);
        float rotNorm = Mathf.Clamp(-rollDeg / maxRollAngle, -1f, 1f);
        if (invertRoll) rotNorm = -rotNorm;

        float posSteer = ApplyThresholds(posNorm, posThres);
        float rotSteer = ApplyThresholds(rotNorm, rotThres);

        return Mathf.Abs(posSteer) >= Mathf.Abs(rotSteer) ? posSteer : rotSteer;
    }

    private void Move(float _steer)
    {
        float target = _steer * maxLateralSpeed;
        velocity = Mathf.Lerp(velocity, target, 1f - Mathf.Exp(-lateralSmoothing * Time.fixedDeltaTime));

        Vector3 p = rb.position;
        p.x = Mathf.Clamp(p.x + velocity * Time.fixedDeltaTime, initPos.x - halfWidth, initPos.x + halfWidth);
        rb.MovePosition(p);
    }

    private float ApplyThresholds(float _value, Vector2 _thres)
    {
        float mag = Mathf.Abs(_value);
        if (mag <= _thres.x) return 0f;
        float t = Mathf.Clamp01((mag - _thres.x) / Mathf.Max(0.0001f, _thres.y - _thres.x));
        return Mathf.Sign(_value) * t;
    }
    private void SetTilt(int _dir)
    {
        tiltDir = _dir;
        if (noodle != null) noodle.Tilt(_dir);
    }

    #endregion
}
