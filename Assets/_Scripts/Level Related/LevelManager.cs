using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;  //specifically this random

public class LevelManager : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private LevelPiece[] levelPiece;
    [SerializeField] private float despawnZ = -30f;                             //a piece is recycled once its local z passes this
    [SerializeField] private float levelPieceLength = 8;
    private float recycleOffset => levelPiece.Length * levelPieceLength;        //how far ahead it jumps (= piece count * piece length)
    [SerializeField] private GameObject finalPiece;
    [SerializeField] private float finalStopZ = 0f;

    [Header("Water Gates")]
    [Tooltip("Chance (0-1) that a piece gets gates each time it is recycled. 1 = every piece")]
    [Range(0f, 1f)]
    [SerializeField] private float gatePieceChance = 1f;
    [Tooltip("A gated piece becomes controllable once its local Z is below this (within the player's reach)")]
    [SerializeField] private float gateActivateZ = 25f;
    [Tooltip("...and locks, frozen as it is, once its local Z is below this (just before it reaches the player)")]
    [SerializeField] private float gateLockZ = 4f;
    [Tooltip("Left hand pull (0-1, from PlayerController) needed to OPEN the selected gate")]
    [Range(0f, 1f)]
    [SerializeField] private float pullOpenAt = 0.7f;
    [Tooltip("The gate CLOSES again below this. Keep it lower than the open value so it doesn't flicker")]
    [Range(0f, 1f)]
    [SerializeField] private float pullCloseAt = 0.4f;

    [Header("Speed")]
    [SerializeField] private float waterinitSpeed = 0.0625f;
    [SerializeField] private float maxSpeedMult = 2f;
    [SerializeField] private float minSpeedMult = 0.9f;

    [Header("Hit Penalty")]
    [Tooltip("0.3 = a hit takes away 30% of the speed")]
    [Range(0f, 1f)]
    [SerializeField] private float hitSlowAmount = 0.3f;
    [SerializeField] private float hitHoldTime = 0.25f;     //seconds spent slowed down
    [SerializeField] private float hitRecoverTime = 0.75f;  //seconds to get back to full speed

    [Header("Healing")]
    [Tooltip("assume 100% is 1")]
    [Range(0, 1)]
    [SerializeField] private float healItemChance = 0.1f;

    public bool isplaying = false;
    public event Action<float> OnDistanceMilestone;
    public event Action OnFinaleReached;
    public bool FinaleActive { get; private set; }
    private bool finalPlaced;                               //final piece has taken its slot on the belt
    private Vector3 finaleInitLocalPos;

    private float baseMult = 1f;
    private float hitFactor = 1f;
    private float CurrentMult => Mathf.Max(baseMult * hitFactor, minSpeedMult);
    private Coroutine hitRoutine;

    private LevelPiece controlledPiece;                     //the gated piece the left hand is operating right now
    private bool gatePulled;                                //left hand is pulled up (with hysteresis)

    private float distanceAccumulated = 0f;
    private const float milestoneStep = 4f;

    public static LevelManager instance { get; private set; }

    public float FinaleLeadTime
    {
        get
        {
            float unitsPerSecond = waterinitSpeed * CurrentMult / Time.fixedDeltaTime;
            if (unitsPerSecond <= 0f) return 0f;

            // it takes the slot of the next piece to be recycled (on average half a piece from now), at the back of the belt
            float distance = (despawnZ + recycleOffset) - finalStopZ + levelPieceLength * 0.5f;
            return distance / unitsPerSecond;
        }
    }

    private void Awake()
    {
        if (instance == null)
            instance = this;

        // Awake, not Start: GameManager.Start may call ResetWaterPos() before this object's Start has run
        if (finalPiece != null)
        {
            finaleInitLocalPos = finalPiece.transform.localPosition;
            finalPiece.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isplaying) return;
        UpdateGateControl();
    }

    private void FixedUpdate()
    {
        if (!isplaying) return;

        float deltaDist = (waterinitSpeed * CurrentMult) * Time.fixedDeltaTime;
        distanceAccumulated += deltaDist;

        if (distanceAccumulated >= milestoneStep)
        {
            OnDistanceMilestone?.Invoke(distanceAccumulated);
            distanceAccumulated = 0f;
        }
        MovePieces();
    }

    #region Public API
    public void ResetWaterPos()
    {
        baseMult = 1f;
        hitFactor = 1f;
        if (hitRoutine != null) { StopCoroutine(hitRoutine); hitRoutine = null; }

        FinaleActive = false;
        finalPlaced = false;
        controlledPiece = null;
        gatePulled = false;

        if (finalPiece != null)
        {
            finalPiece.SetActive(false);
            finalPiece.transform.localPosition = finaleInitLocalPos;
        }

        foreach (LevelPiece piece in levelPiece)
        {
            piece.ResetPosition();      //also re-enables pieces that were hidden during the finale, gates off

            // pieces that start out of the player's reach get gates right away, so the first gate isn't a long wait
            if (piece.transform.localPosition.z > gateActivateZ)
            {
                piece.EnableGates(Random.value < gatePieceChance);
                piece.EnableHeal(Random.value < healItemChance);
            }
        }
    }

    public void SpeedUpEffect()
    {
        if (FinaleActive) return;       //keep the speed steady so the waterfall arrives when expected
        baseMult += .1f;
        if (maxSpeedMult > 0f) baseMult = Mathf.Min(baseMult, maxSpeedMult);
    }

    public void HitEffect()
    {
        if (hitRoutine != null) StopCoroutine(hitRoutine);
        hitRoutine = StartCoroutine(SlowdownRoutine());
    }

    /// The final piece becomes the NEXT piece on the belt: it takes the slot of the next piece that would be
    /// recycled, so it rides in exactly like any other piece. After it, nothing is recycled any more.
    public void QueueFinale()
    {
        if (FinaleActive || finalPiece == null) return;
        FinaleActive = true;
    }
    #endregion

    #region Gate control
    /// Left hand: sideways = which gate is selected (PlayerController.GateIndex), pulled up = that gate is open.
    private void UpdateGateControl()
    {
        PlayerController pc = PlayerController.instance;
        if (pc == null) return;

        // pulled up / released, with hysteresis so it can't flicker at the threshold
        float pull = pc.lContNorm.y;
        if (!gatePulled && pull >= pullOpenAt) gatePulled = true;
        else if (gatePulled && pull < pullCloseAt) gatePulled = false;

        LevelPiece target = FindControlledPiece();
        if (target != controlledPiece)
        {
            // hand over: the old piece keeps its doors as they are, it just loses the highlight
            if (controlledPiece != null)
            {
                controlledPiece.HighlightGateByIndex(-1);
                controlledPiece.CheckHealObj();
            }
            controlledPiece = target;
        }

        if (controlledPiece != null)
            controlledPiece.SetGateStates(pc.GateIndex, gatePulled);
    }

    /// The gated piece closest to the player that is inside [gateLockZ, gateActivateZ].
    private LevelPiece FindControlledPiece()
    {
        LevelPiece best = null;
        float bestZ = float.MaxValue;

        foreach (LevelPiece piece in levelPiece)
        {
            if (!piece.gameObject.activeSelf || !piece.HasGates) continue;

            float z = piece.transform.localPosition.z;
            if (z > gateActivateZ || z <= gateLockZ) continue;

            if (z < bestZ)
            {
                best = piece;
                bestZ = z;
            }
        }
        return best;
    }
    #endregion

    private IEnumerator SlowdownRoutine()
    {
        float slowed = 1f - hitSlowAmount;
        hitFactor = slowed;

        yield return new WaitForSeconds(hitHoldTime);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, hitRecoverTime);
            hitFactor = Mathf.Lerp(slowed, 1f, t);          //straight line back to full speed
            yield return null;
        }

        hitFactor = 1f;
        hitRoutine = null;
    }

    private void MovePieces()
    {
        Vector3 step = new Vector3(0, 0, -waterinitSpeed * CurrentMult);

        // move it BEFORE the loop: a piece placed inside the loop must keep its exact slot this tick
        if (finalPlaced) MoveFinalPiece(step);

        foreach (LevelPiece piece in levelPiece)
        {
            if (!piece.gameObject.activeSelf) continue;     //already retired during the finale

            Transform t = piece.transform;
            t.localPosition += step;

            if (t.localPosition.z > despawnZ) continue;

            if (FinaleActive)
            {
                // the final piece takes THIS piece's slot at the back of the belt; no more recycling after that
                if (!finalPlaced) PlaceFinalPiece(t.localPosition.z + recycleOffset);
                piece.gameObject.SetActive(false);
                continue;
            }

            t.localPosition += new Vector3(0, 0, recycleOffset);        //back to the end of the line...
            piece.EnableGates(Random.value < gatePieceChance);          //...with fresh, closed gates (or none)
            piece.EnableHeal(Random.value <= healItemChance);
        }
    }

    private void PlaceFinalPiece(float _z)
    {
        Vector3 p = finalPiece.transform.localPosition;
        p.z = _z;
        finalPiece.transform.localPosition = p;
        finalPiece.SetActive(true);
        finalPlaced = true;
    }

    private void MoveFinalPiece(Vector3 _step)
    {
        Transform t = finalPiece.transform;
        t.localPosition += _step;
        if (t.localPosition.z > finalStopZ) return;

        Vector3 p = t.localPosition;                        //edge is under the player: snap, stop scrolling, tell GameManager
        p.z = finalStopZ;
        t.localPosition = p;

        isplaying = false;
        OnFinaleReached?.Invoke();
    }
}
