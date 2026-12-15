using System;
using System.Collections;
using UnityEngine;

/*
 [SUMMARY]
    This script controls the noodle's animation / how the model moves
 */
public class NoodleController : MonoBehaviour
{
    [Header("Idle Settings")]
    [SerializeField] private float buoyancyVector;      //how much y axis goes up and down
    [SerializeField] private float buoyancyDuration;    //how fast does the obj go one dir
    //private float baseBallLocalY;

    [Header("Sway Settings")]
    [SerializeField] private float swayAngle = -10f;
    [SerializeField] private float swayTime = 0.1f;        //time to reach the tilt
    [SerializeField] private float swayRecovery = .15f;     //time to return to upright

    [Header("Invincibility Settings")]
    [SerializeField] private float invincibleDuration = 1f;             //used for anim for 
    [SerializeField] private float invincibleBlinkingInterval = 0.05f; //used for anim for .4s and speed starting up again
    [SerializeField] private float speedUpInterval = 2f;

    [SerializeField] private GameObject noodleBall;                      //list of rendered mat
    [SerializeField] private Renderer[] renderers;                      //list of rendered mat
    
    public static NoodleController instance;

    //obstacle hit variables
    private int obstacleLayer;
    private bool isInvincible = false;
    
    //wall hit variables
    private int wallLayer;
    private int wallContacts = 0;           //counter so touching 2 wall pieces at once doesn't break exit
    //Healing hit variables
    private int healLayer;

    public bool IsTouchingWall => wallContacts > 0;
    private int requestedTiltDir = 0;       //what PlayerController WANTS, re-applied once we leave the wall
    private int tiltTweenId = -1;

    public event Action OnSpeedUp;
    public event Action OnPlayerHit;
    public event Action OnPlayerHeal;

    private void Awake()
    {
        if(instance == null)
            instance = this;

        obstacleLayer = LayerMask.NameToLayer("Obstacle");
        wallLayer = LayerMask.NameToLayer("Walls");
        healLayer = LayerMask.NameToLayer("Heal");

        //if (noodleBall != null)
        //    baseBallLocalY = noodleBall.transform.localPosition.y;
    }

    private void Start()
    {
        Idle();
    }

    #region Public Func
    public void SpeedUpMechanic(bool _b)
    {
        if (_b) 
            InvokeRepeating(nameof(TriggerSpeedUp), speedUpInterval, speedUpInterval);
        else
            CancelInvoke(nameof(TriggerSpeedUp));

    }

    /// _dir: -1 = leaning left, 0 = upright, 1 = leaning right. Call only when the direction CHANGES.
    public void Tilt(int _dir)
    {
        requestedTiltDir = _dir;

        // While pressed against a wall the noodle stays upright, whatever the player is asking for
        if (IsTouchingWall && _dir != 0) return;

        ApplyTilt(_dir);
    }
    public void ResetState()
    {
        StopAllCoroutines();
        isInvincible = false;
        wallContacts = 0;
        SetRenderers(true);
        Tilt(0);
    }

    #endregion
    private void TriggerSpeedUp()
    {
        OnSpeedUp?.Invoke();
    }

    #region Collision
    // BIG solid collider (on this object) -> walls
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer != wallLayer) return;

        wallContacts++;
        if (wallContacts == 1)
        {
            ResetTilt();
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.layer != wallLayer) return;

        wallContacts = Mathf.Max(0, wallContacts - 1);

        // Left the wall: if the player is still leaning, resume the tilt
        if (wallContacts == 0 && requestedTiltDir != 0)
            ApplyTilt(requestedTiltDir);
    }

    // SMALL trigger collider (on the child with NoodleHitbox) -> obstacles
    // Called by NoodleHitbox so the big collider can't trigger it by accident.
    public void HandleObstacleTrigger(Collider other)
    {
        if (other.gameObject.layer == obstacleLayer && !isInvincible)
        {
            ResetTilt();
            OnPlayerHit?.Invoke();
            Debug.Log(other.gameObject.name);
            StartCoroutine(InvincibilityRoutine());
        }
        if (other.gameObject.layer == healLayer)
        {
            OnPlayerHeal?.Invoke();
            HealObj h = null;
            other.TryGetComponent<HealObj>(out h);
            h.SetActiveModel(false);
        }

    }
    #endregion

    #region LeanTween Anim
    private void Idle()
    {
        Vector3 startPos = noodleBall.transform.localPosition;

        // Floating up and down forever
        LeanTween.moveLocalY(noodleBall, startPos.y + buoyancyVector, buoyancyDuration)
            .setEaseInOutSine()
            .setLoopPingPong(); // loops infinitely up & down
    }

    private void ApplyTilt(int _dir)
    {
        if (tiltTweenId != -1) LeanTween.cancel(tiltTweenId);

        float time = _dir == 0 ? swayRecovery : swayTime;
        LeanTweenType ease = _dir == 0 ? LeanTweenType.easeInOutSine : LeanTweenType.easeOutQuad;

        tiltTweenId = LeanTween.rotateZ(gameObject, _dir * swayAngle, time)
            .setEase(ease)
            .id;
    }

    private void ResetTilt()
    {
        ApplyTilt(0);
    }
    #endregion

    #region invincibility handler
    private void SetRenderers(bool _visible)
    {
        if (renderers == null) return;
        foreach (var r in renderers)
            if (r != null) r.enabled = _visible;
    }

    private IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;

        StartCoroutine(BlinkEffect(invincibleDuration, 0.1f));

        yield return new WaitForSeconds(invincibleDuration);
        isInvincible = false;
    }

    private IEnumerator BlinkEffect(float duration, float blinkInterval)
    {
        if (renderers == null || renderers.Length <= 0) yield break;

        float elapsed = 0f;
        bool visible = true;

        while (elapsed < duration)
        {
            visible = !visible;
            SetRenderers(visible);

            yield return new WaitForSeconds(blinkInterval);   //FIX: uses the parameter now
            elapsed += blinkInterval;
        }

        SetRenderers(true);
    }
    #endregion
}
