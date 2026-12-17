using System;
using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public enum GameState { Lobby, Countdown, Playing, GameOver, Results }

    [Header("Controllers")]
    [SerializeField] private Transform lCont;
    [SerializeField] private Transform rCont;

    [Header("Game Settings")]
    [SerializeField] private float timeLimit = 60f;             //time before ends
    [SerializeField] private int countdownFrom = 3;             //3 .. 2 .. 1 before play starts
    [SerializeField] private float goShowTime = 0.6f;           //how long "GO!" stays on screen
    [Tooltip("The final/waterfall piece is treated like other pieces, so it needs to be queued" +
             "On = it is queued early enough to arrive about when the timer ends. Off = queued at Game Over (wait for it)")]
    [SerializeField] private bool queueFinaleEarly = true;
    [SerializeField] private float resultDelay = 1.5f;
    private float currTime;
    private float countdownTimer;
    private float goTimer;
    private bool finaleQueued;
    private bool finaleArrived;

    [Header("Score")]
    [SerializeField] private int basePoints = 200;
    [SerializeField] private int hitPenalty = 20;
    [SerializeField] private int healBonus = 50;
    private int hits;
    private int heals;
    private float FinalScore => MathF.Max(0, currHealth * basePoints + (hits * -hitPenalty) + (heals * healBonus));
    private bool resultShown;

    [Header("Player Health")]
    [SerializeField] private int maxHealth;
    private int currHealth;

    //[Header("Calibratiion Setting")]
    //[SerializeField] private GameObject boundbox;              // optional visual of the box, shown in Lobby only
    //[SerializeField] private BoxCollider calibrationBox;       // Reference to the Box Collider defining the calibration zone
    //[SerializeField] private float requiredHoldTime = 3.0f;    // 3 seconds dwell
    //[SerializeField] private bool skipCalibration;
    [Header("Meta XR Haptics (Left Controller)")]
    [SerializeField] private float hapticFrequency = 0.5f;
    [SerializeField] private float hapticAmplitude = 0.8f;
    [SerializeField] private float hapticDuration = 0.25f;
    private Coroutine hapticRoutine;

    //private float currCalTime;
    //private bool isCalibrated;

    [Header("UI Items")]
    [SerializeField] TMP_Text calBoxText;
    [SerializeField] private TMP_Text countdownStateText;           //shows 3 / 2 / 1 / GO!
    [SerializeField] private GameObject countdownGamePar;           //shows 3 / 2 / 1 / GO!
    [SerializeField] private TMP_Text countdownGameText;           //shows 3 / 2 / 1 / GO!
    [SerializeField] private GameObject resultPanel;           //whole game over panel, starts hidden
    [SerializeField] private TMP_Text scoreText;               //inside the panel
    [SerializeField] private Button restartButton;             //inside the panel      

    [Header("Audio")]
    [SerializeField] private AudioManager audioManager;
    private int lastCountdownSec = -1;

    private PlayerController playerController;
    private NoodleController noodleController;
    private LevelManager levelManager;
    ControlMap controlMap;
    public GameState CurrentState { get; private set; } = GameState.Lobby;
    private void Awake()
    {
        controlMap = new ControlMap();
        controlMap.Prototype.Enable();
    }

    private void Start()
    {
        playerController = PlayerController.instance;
        levelManager = LevelManager.instance;
        noodleController = playerController.Noodle;

        levelManager.isplaying = true;
        playerController.Calibrate();
        playerController.SetCanMove(true, false);

        noodleController.OnPlayerHit += PlayerHit;
        noodleController.OnPlayerHeal += PlayerHeal;
        noodleController.OnSpeedUp += SpeedUp;
        levelManager.OnFinaleReached += FinaleReached;

        restartButton.onClick.AddListener(Restart);

        GameStateUpdate(GameState.Lobby);

        controlMap.Prototype.A.started += ctx => {
            //if (!BothControllersInBox())
            //    return;
            GameStateUpdate(GameState.Countdown);
        };
        controlMap.Prototype.B.started += ctx => { 
            CheckRestartInput();
        };

    }
    private void OnDestroy()
    {
        if (noodleController == null) return;
        noodleController.OnPlayerHit -= PlayerHit;
        noodleController.OnPlayerHeal -= PlayerHeal;
        noodleController.OnSpeedUp -= SpeedUp;

        levelManager.OnFinaleReached -= FinaleReached;

        restartButton.onClick.RemoveListener(Restart);
    }

    private void Update()
    {
        switch (CurrentState)
        {   
            case GameState.Lobby:
                //CheckCalibrationBox();
                break;
            case GameState.Countdown:
                UpdateCountdown();
                break;
            case GameState.Playing:
                UpdateTime();
                break;
        }
        UpdateUI();
    }

    #region Timers
    private void UpdateCountdown()
    {
        //this is the 321 countdown
        countdownTimer -= Time.deltaTime;
        if (countdownTimer <= 0f)
            GameStateUpdate(GameState.Playing);
    }

    private void UpdateTime()
    {
        if (goTimer > 0f) goTimer -= Time.deltaTime;

        currTime -= Time.deltaTime;
        countdownGameText.text = $"{MathF.Ceiling(currTime)}";
        // queue the final piece early enough that it arrives about when the timer ends
        if (queueFinaleEarly && !finaleQueued && currTime <= levelManager.FinaleLeadTime)
        {
            finaleQueued = true;
            levelManager.QueueFinale();
        }

        if (currTime <= 0f)
        {
            currTime = 0f;
            GameStateUpdate(GameState.GameOver);    // the ONLY thing that ends a round
            countdownGameText.text = "";
        }
    }
    #endregion
    #region Noodle events
    private void PlayerHit()
    {
        if (CurrentState != GameState.Playing) return;

        Debug.Log("Player Hit !");
        levelManager.HitEffect();
        currHealth = Mathf.Clamp(currHealth - 1, 0, maxHealth);
        playerController.ChangeSize(currHealth / (float)maxHealth);
        hits++;
        audioManager.playSFX(audioManager.hitSFX);
        if (hapticRoutine != null) StopCoroutine(hapticRoutine);
        hapticRoutine = StartCoroutine(TriggerLeftHapticsRoutine());
    }

    private void PlayerHeal()
    {
        if (CurrentState != GameState.Playing) return;

        Debug.Log("Player Healing ~");
        heals++;
        currHealth = Mathf.Clamp(currHealth + 1, 0, maxHealth);
        playerController.ChangeSize(currHealth / (float)maxHealth);
        audioManager.playSFX(audioManager.healSFX);

    }

    private void SpeedUp()
    {
        if (CurrentState == GameState.Playing) levelManager.SpeedUpEffect();
    }
    private void FinaleReached()
    {
        finaleArrived = true;
        playerController.StartFall();               //waterfall edge is under the player -> drop into it

        // if time is already up show the result now, otherwise GameOver will show it
        if (CurrentState == GameState.GameOver) Invoke(nameof(ShowResult), resultDelay);
    }
    #endregion

    #region State Machine
    public void Restart() => GameStateUpdate(GameState.Lobby);      //button / controller binding

    private void GameStateUpdate(GameState _g)
    {
        CurrentState = _g;
        switch (CurrentState)
        {
            case GameState.Lobby:
                CancelInvoke();                         //e.g. a pending ShowResult
                playerController.SetCanMove(false, false);
                playerController.ResetPlayer();         //also undoes the waterfall fall
                playerController.ChangeSize(1f);        //full health

                levelManager.isplaying = false;
                levelManager.ResetWaterPos();           //also hides the final piece

                if (noodleController != null) noodleController.SpeedUpMechanic(false);

                currHealth = maxHealth;
                currTime = timeLimit;
                //currCalTime = 0f;
                hits = 0;
                heals = 0;
                finaleQueued = false;
                finaleArrived = false;
                resultShown = false;
                if (resultPanel != null) resultPanel.SetActive(false);
                //if (boundbox != null) boundbox.SetActive(true);

                lastCountdownSec = -1; // reset so "3" always plays
                countdownGamePar.gameObject.SetActive(false);
                countdownStateText.text = "";
                break;

            case GameState.Countdown:
                //if (boundbox != null) boundbox.SetActive(false);

                playerController.Calibrate();           //hands are still in the box = their centre pose
                countdownTimer = countdownFrom;
                break;

            case GameState.Playing:
                audioManager.playSFX(audioManager.startSFX); // plays exactly once on "GO!"

                goTimer = goShowTime;
                playerController.SetCanMove(true, false);
                levelManager.isplaying = true;
                if (noodleController != null) noodleController.SpeedUpMechanic(true);

                countdownGamePar.gameObject.SetActive(true);
                countdownGameText.text = Mathf.CeilToInt(currTime).ToString();
                break;

            case GameState.GameOver:
                playerController.SetCanMove(false, true);
                if (noodleController != null) noodleController.SpeedUpMechanic(false);

                countdownGamePar.gameObject.SetActive(false);

                levelManager.QueueFinale();                     //no-op if it was already queued early

                if (!levelManager.FinaleActive)                 //no final piece assigned: skip straight to the result
                {
                    levelManager.isplaying = false;
                    Invoke(nameof(ShowResult), resultDelay);
                }
                else if (finaleArrived)                         //the waterfall already got here while the timer finished
                {
                    Invoke(nameof(ShowResult), resultDelay);
                }
                break;      //otherwise the level keeps scrolling and FinaleReached() shows the result
        }
    }
    #endregion

    #region Result / restart
    private void CheckRestartInput()
    {
        if (!resultShown) return;
        Restart();
    }
    #endregion

    #region UI
    private void UpdateUI()
    {
        bool inLobby = CurrentState == GameState.Lobby;

        if (calBoxText != null)
        {
            calBoxText.gameObject.SetActive(inLobby);
            //if (inLobby)
            //{
            //    calBoxText.text = currCalTime > 0f
            //        ? $"Hold still: {Mathf.CeilToInt(requiredHoldTime - currCalTime)}"
            //        : "Put both controllers in the box";
            //}
        }

        if (countdownGameText != null && countdownStateText!=null)
        {
            bool counting = CurrentState == GameState.Countdown;
            bool playing = CurrentState == GameState.Playing;

            if (counting)
            {
                int sec = Mathf.CeilToInt(countdownTimer);
                countdownStateText.text = sec.ToString();

                if (sec != lastCountdownSec && sec > 0)
                {
                    lastCountdownSec = sec;
                    audioManager.playSFX(audioManager.cdSFX);
                }
            }
            else if (playing)
            {
                countdownStateText.text = goTimer > 0f ? "GO!" : "";
            }
        }
    }

    private void ShowResult()
    {
        resultShown = true;
        audioManager.playSFX(audioManager.finishSFX);

        if (scoreText != null)
        {
            scoreText.text = $"{FinalScore}";
        }
        if (resultPanel != null) resultPanel.SetActive(true);
    }
    #endregion

    #region Haptics
    private IEnumerator TriggerLeftHapticsRoutine()
    {
        OVRInput.SetControllerVibration(hapticFrequency, hapticAmplitude, OVRInput.Controller.LTouch);
        yield return new WaitForSeconds(hapticDuration);
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);
    }
    #endregion
}