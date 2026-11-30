using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GameState { Lobby, Playing, GameOver }
    [SerializeField] private Transform leftCont;    //controls player obstacle
    [SerializeField] private Transform rightCont;   //controls player Left-Right / Horizontal Movement

    PlayerController playerController;
    public GameState CurrentState { get; private set; } = GameState.Lobby;

    private void Start()
    {
        playerController = PlayerController.instance;
        if( playerController != null )
            playerController.trackedObj = rightCont;
    }
}
