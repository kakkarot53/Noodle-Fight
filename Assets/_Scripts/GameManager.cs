using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GameState { Lobby, Playing, GameOver }
    [SerializeField] private Transform leftCont;   //controls ??
    [SerializeField] private Transform rightCont;   //controls ??

    [Header("Player Stat Values")]
    [SerializeField] private float maxHorVal;   //used as positiv and negative value
    [SerializeField] private float maxSpeed;    //how fast do they go left & right
    [SerializeField] private int maxHealth;     //max health, -1 per hit
    private int currHealth;

    public GameState CurrentState { get; private set; } = GameState.Lobby;

}
