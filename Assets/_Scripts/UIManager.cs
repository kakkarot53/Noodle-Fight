using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("UI Items")]
    [SerializeField] TMP_Text calBoxText;
    [SerializeField] private Image calibrationProgress;        //Image type = Filled
    [SerializeField] private TMP_Text countdownText;           //shows 3 / 2 / 1 / GO!
    [SerializeField] private GameObject resultPanel;           //whole game over panel, starts hidden
    [SerializeField] private TMP_Text scoreText;               //inside the panel
    [SerializeField] private Button restartButton;             //inside the panel


}
