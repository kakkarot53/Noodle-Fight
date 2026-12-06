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
    [SerializeField] private float despawnZ = -30f;         //a piece is recycled once its local z passes this
    [SerializeField] private float recycleOffset = 80f;    //how far ahead it jumps (= piece count * piece length)

    [Header("Speed")]
    [SerializeField] private float waterinitSpeed;
    [SerializeField] private float maxSpeedMult;
    [SerializeField] private float minSpeedMult;
    
    [Header("Healing")]
    [Tooltip("assume 100% is 1")]
    [Range(0,1)]
    [SerializeField] private float healItemChance = 0.1f;

    public bool isplaying = false;
    public event Action<float> OnDistanceMilestone;

    private float waterMoveMult = 1f;
    private float distanceAccumulated = 0f;
    private const float milestoneStep = 2f;

    public static LevelManager instance { get; private set; }

    private int HandLane => PlayerController.instance != null ? PlayerController.instance.currLane : -1;

    private void Awake()
    {
        if (instance == null)
        instance = this;
    }

    private void Start()
    {
        foreach (LevelPiece piece in levelPiece)
            piece.Initialize();

        RandomizeAll();
    }

    private void FixedUpdate()
    {
        if (!isplaying) return;

        float deltaDist = (waterinitSpeed * waterMoveMult) * Time.fixedDeltaTime;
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
        waterMoveMult = 1f;

        foreach (LevelPiece piece in levelPiece)
            piece.ResetPosition();

        RandomizeAll();
    }

    public void SpeedUpEffect()
    {
        waterMoveMult += .1f;
    }

    public void HitEffect()
    {
        StopAllCoroutines();
        StartCoroutine(SlowdownRoutine());
    }
    #endregion

    private IEnumerator SlowdownRoutine()
    {
        // Store the current multiplier
        float originalMult = Mathf.Clamp(waterMoveMult - .1f, minSpeedMult, maxSpeedMult);

        // Apply slowdown (reduce speed), never too low
        waterMoveMult = Mathf.Max(0.3f, waterMoveMult - 0.7f);

        yield return new WaitForSeconds(0.5f);

        // Smoothly return to normal over 1 second
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime;
            waterMoveMult = Mathf.Lerp(waterMoveMult, originalMult, t);
            yield return null;
        }

        waterMoveMult = originalMult;
    }

    private void MovePieces()
    {
        Vector3 step = new Vector3(0, 0, -waterinitSpeed * waterMoveMult);

        foreach (LevelPiece piece in levelPiece)
        {
            Transform t = piece.transform;
            t.localPosition += step;

            if (t.localPosition.z > despawnZ) continue;

            t.localPosition += new Vector3(0, 0, recycleOffset);        //back to the end of the line...
            RandomizePiece(piece);                                      //...with a new variant
        }
    }

    private void RandomizeAll()
    {
        foreach (LevelPiece piece in levelPiece)
            RandomizePiece(piece);
    }

    private void RandomizePiece(LevelPiece _piece)
    {
        _piece.RandomizeLevelPieceChild(HandLane, Random.value < healItemChance);
        Debug.Log($"trying to spawn obstacle from {gameObject.name}");
    }
}


