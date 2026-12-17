using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using Random = UnityEngine.Random;  //specifically this random

public class LevelPiece : MonoBehaviour
{
    public GameObject levelPieceObj;
    public GameObject gateGameObjectPar;
    public WaterGate[] gates;
    public GameObject healGameObj;
    private Vector3 levelPieceInitPos;
    public bool HasGates { get; private set; }
    private int randIndex = 0;
    public void Awake()
    {
        levelPieceInitPos = transform.localPosition;   //local, because the pieces are MOVED in local space

        foreach (WaterGate g in gates) g.Init();
        EnableGates(false);
    }

    public void ResetPosition()
    {
        transform.localPosition = levelPieceInitPos;
        gameObject.SetActive(true);
        levelPieceObj.SetActive(true);
        EnableGates(false);
        EnableHeal(false);
    }

    public void EnableGates(bool enable)
    {
        HasGates = enable;
        if (gateGameObjectPar != null) gateGameObjectPar.SetActive(enable);

        if (enable) CloseAllGates();        //a (re)gated piece always starts with every door shut
        HighlightGateByIndex(-1);           //nothing selected until the player is controlling this piece
        randIndex = Random.Range(-1, 2);
    }

    public void EnableHeal(bool enable)
    {
        HealObj[] healItems = healGameObj.GetComponentsInChildren<HealObj>(true);

        foreach (HealObj heal in healItems)
        {
            heal.SetActiveModel(enable);
        }
    }

    public void CheckHealObj()
    {
        HealObj[] healItems = healGameObj.GetComponentsInChildren<HealObj>(true);

        foreach (HealObj heal in healItems)
        {
            if (heal.IsOverlappingWall())
            {
                heal.SetActiveModel(false);
            }
        }
    }

    public void HighlightGateByIndex(int _i)
    {
        //int target = CheckIndex(_i);
        for (int i = 0; i < gates.Length; i++)
        {
            gates[i].EnableHightlight(i == _i);
        }
    }

    /// Highlights the selected gate and opens / closes it. Every other gate stays shut (one open gate at a time).
    public void SetGateStates(int _selected, bool _open)
    {
        //_selected = CheckIndex(_selected);
        for (int i = 0; i < gates.Length; i++)
        {
            gates[i].EnableHightlight(i == _selected);
            gates[i].SetOpen(i == _selected && _open);
        }
    }

    private int CheckIndex(int index)
    {
        int count = gates.Length; // 3
        return ((index + randIndex) % count + count) % count;
    }

    public void CloseAllGates()
    {
        foreach (WaterGate g in gates) g.SetOpen(false, true);
    }
}
[System.Serializable]

public class WaterGate
{
    public GameObject moveableDoor;
    public GameObject highlight;
    [Tooltip("How far the door slides up (local Y) when opened. Its collider moves with it")]
    public float openHeight = 3f;
    public float moveTime = 0.2f;

    private float closedLocalY;
    private bool isOpen;

    public void Init()
    {
        if (moveableDoor != null) closedLocalY = moveableDoor.transform.localPosition.y;
    }

    public void EnableHightlight(bool _b)
    {
        if (highlight != null && highlight.activeSelf != _b) highlight.SetActive(_b);
    }

    public void SetOpen(bool _open, bool _instant = false)
    {
        if (moveableDoor == null) return;
        if (isOpen == _open && !_instant) return;
        isOpen = _open;

        float targetY = closedLocalY + (_open ? openHeight : 0f);
        LeanTween.cancel(moveableDoor);

        if (_instant)
        {
            Vector3 p = moveableDoor.transform.localPosition;
            p.y = targetY;
            moveableDoor.transform.localPosition = p;
        }
        else
        {
            LeanTween.moveLocalY(moveableDoor, targetY, moveTime).setEaseOutQuad();
        }
    }
}


