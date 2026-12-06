using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GameState { Lobby, Playing, GameOver }

    [Header("Game Settings")]
    [SerializeField] private float timeLimit = 60f;
    [SerializeField] private Vector2 spawnThres;        //x = min thres, for example, obstacle spawns every .5s, y = max thres, obstacles spawn every 1f
    [SerializeField] private GameObject[] obstacles;

    private PlayerController playerController;
    private NoodleController noodleController;
    private LevelManager levelManager;

    public GameState CurrentState { get; private set; } = GameState.Lobby;

    private void Start()
    {
        playerController = PlayerController.instance;
        levelManager = LevelManager.instance;
        noodleController = playerController.Noodle;

        levelManager.isplaying = true;
        playerController.Calibrate();
        playerController.SetCanMove(true);

        noodleController.OnPlayerHit += PlayerHit;
    }

    private void PlayerHit()
    {
        Debug.Log("Player Hit !");
    }
}
