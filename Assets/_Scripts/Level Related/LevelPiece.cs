using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;  //specifically this random

public class LevelPiece : MonoBehaviour
{
    public GameObject levelPieceObj;
    public ObstacleSlot[] obstacleObj;
    private Vector3 levelPieceInitPos;

    private ObstacleSlot currObstacle;
    private static readonly List<ObstacleSlot> candidates = new List<ObstacleSlot>();   //reused, no garbage

    public void Awake()
    {
        levelPieceInitPos = transform.localPosition;   //local, because the pieces are MOVED in local space
    }

    public void ResetPosition()
    {
        transform.localPosition = levelPieceInitPos;
        gameObject.SetActive(true);
        levelPieceObj.SetActive(true);
    }

    private void HideAll()
    {
        if (obstacleObj == null) return;
        foreach (ObstacleSlot slot in obstacleObj)
        {
            if (slot.obsObj != null) slot.obsObj.SetActive(false);
            if (slot.healObj != null) slot.healObj.SetActiveModel(false);
        }
    }

    public void ResetLevelPieceChild()
    {
        if (currObstacle == null) return;

        currObstacle.obsObj.SetActive(false);
        if (currObstacle.healObj != null) currObstacle.healObj.SetActiveModel(false);
        currObstacle = null;    
    }

    public void RandomizeLevelPieceChild(int _handLane, bool _heal)
    {
        ResetLevelPieceChild();

        if (obstacleObj.Length == 0) return;

        // variants keyed to the hand lane
        candidates.Clear();
        foreach (ObstacleSlot slot in obstacleObj)
        {
            if (slot.lane == _handLane) candidates.Add(slot);
        }
        if (candidates.Count == 0)         
            candidates.AddRange(obstacleObj);

        currObstacle = candidates[Random.Range(0, candidates.Count)];
        currObstacle.obsObj.SetActive(true);
        if (currObstacle.healObj != null) currObstacle.healObj.SetActiveModel(_heal);
    }
}
[Serializable]
public class ObstacleSlot
{
    public GameObject obsObj;
    public HealObj healObj;
    [Tooltip("Lane this obstacle sits in. 0 = leftmost, same numbering as PlayerController's laneCount")]
    public int lane;
}


