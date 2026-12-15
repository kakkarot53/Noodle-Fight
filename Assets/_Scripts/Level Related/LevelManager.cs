using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;  //specifically this random

public class LevelManager : MonoBehaviour
{

    [Header("Pieces")]
    [SerializeField] private LevelPiece[] levelPiece;
    [SerializeField] private float despawnZ = -30f;                             //a piece is recycled once its local z passes this
    [SerializeField] private float levelPieceLength = 8;
    private float recycleOffset => levelPiece.Length * levelPieceLength;    //how far ahead it jumps (= piece count * piece length)
    [SerializeField] private GameObject finalPiece;
    [SerializeField] private float finalStopZ = 0f;

    [Header("Speed")]
    [SerializeField] private float waterinitSpeed;
    [SerializeField] private float maxSpeedMult;
    [SerializeField] private float minSpeedMult;

    [Header("Hit Penalty")]
    [Tooltip("0.3 = a hit takes away 30% of the speed")]
    [Range(0f, 1f)]
    [SerializeField] private float hitSlowAmount = 0.3f;
    [SerializeField] private float hitHoldTime = 0.25f;     //seconds spent slowed down
    [SerializeField] private float hitRecoverTime = 0.75f;  //seconds to get back to full speed

    [Header("Healing")]
    [Tooltip("assume 100% is 1")]
    [Range(0,1)]
    [SerializeField] private float healItemChance = 0.1f;

    public bool isplaying = false;
    public event Action<float> OnDistanceMilestone;         //I dont think this is needed
    public event Action OnFinaleReached;
    public bool FinaleActive { get; private set; }
    private bool finalPlaced;                               //final piece has taken its slot on the belt
    private Vector3 finaleInitPos;

    private float baseMult = 1f;
    private float hitFactor = 1f;
    private float CurrentMult => Mathf.Max(baseMult * hitFactor, minSpeedMult);
    private Coroutine hitRoutine;
    
    private float distanceAccumulated = 0f;
    private const float milestoneStep = 4f;

    public static LevelManager instance { get; private set; }

    private int HandLane => PlayerController.instance != null ? PlayerController.instance.currLane : -1;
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

        finaleInitPos = finalPiece.transform.localPosition;
        finalPiece.SetActive(false);
    }

    private void Start()
    {
        //RandomizeAll();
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
        if (finalPiece != null) finalPiece.SetActive(false);

        foreach (LevelPiece piece in levelPiece)
            piece.ResetPosition();      //also re-enables pieces that were hidden during the finale
        finalPiece.transform.localPosition = finaleInitPos;
        ResetAll();
        //RandomizeAll();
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
            RandomizePiece(piece);                                      //...with a new variant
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

    private void ResetAll()
    {
        foreach (LevelPiece piece in levelPiece)
            piece.ResetLevelPieceChild();
    }

    private void RandomizePiece(LevelPiece _piece)
    {
        _piece.RandomizeLevelPieceChild(HandLane, Random.value < healItemChance);
        //Debug.Log($"trying to spawn obstacle from {gameObject.name}");
    }
}


