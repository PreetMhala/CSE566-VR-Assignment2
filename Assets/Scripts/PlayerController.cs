using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float gravity = 18f;
    public float groundedStickForce = 2f;

    [Header("Character Controller")]
    public float controllerHeight = 1.7f;
    public float controllerRadius = 0.25f;
    public float controllerSkinWidth = 0.03f;
    public float basketMoveSpeedMultiplier = 0.4f;
    public float basketRadius = 1.2f;

    [Header("Hand Anchors (set in Inspector)")]
    public Transform rightHandAnchor;
    public Transform leftHandAnchor;

    private bool isInBasket = false;
    private CharacterController cc;
    private float verticalVelocity = 0f;
    private Camera cachedMovementCamera;

    public bool IsInBasket => isInBasket;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        EnsureCharacterController();
    }

    void EnsureCharacterController()
    {
        cc = GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = gameObject.AddComponent<CharacterController>();
        }

        cc.height = controllerHeight;
        cc.radius = controllerRadius;
        cc.center = new Vector3(0f, controllerHeight * 0.5f, 0f);
        cc.skinWidth = controllerSkinWidth;
        cc.stepOffset = Mathf.Min(0.35f, controllerHeight * 0.25f);
        cc.minMoveDistance = 0f;
        cc.slopeLimit = 45f;
    }

    Camera GetMovementCamera()
    {
        if (cachedMovementCamera != null) return cachedMovementCamera;

        cachedMovementCamera = Camera.main;
        if (cachedMovementCamera != null) return cachedMovementCamera;

        cachedMovementCamera = GetComponentInChildren<Camera>();
        return cachedMovementCamera;
    }

    public void SetInBasket(bool state)
    {
        isInBasket = state;
        verticalVelocity = 0f;

        if (cc == null) EnsureCharacterController();
        if (cc == null) return;

        if (state)
        {
            cc.enabled = false;
        }
    }

    public void RestoreGroundMovement(Vector3 worldPosition, Quaternion worldRotation)
    {
        if (cc == null) EnsureCharacterController();

        isInBasket = false;
        verticalVelocity = -groundedStickForce;

        if (cc != null) cc.enabled = false;

        transform.SetPositionAndRotation(worldPosition, worldRotation);
        Physics.SyncTransforms();

        if (cc != null)
        {
            cc.enabled = true;
            cc.Move(Vector3.down * 0.05f);
        }
    }

    public void ToggleBasketMode(bool state)
    {
        SetInBasket(state);
    }

    private bool hasExitedBasketOnce = false;
    private float logCooldown = 0f;

    void Update()
    {
        if (BalloonMapSystem.Instance != null && BalloonMapSystem.Instance.IsActive)
        {
            if (hasExitedBasketOnce && logCooldown <= 0f) { Debug.Log("[PlayerController] Skipping input because Map is active."); logCooldown = 1f; }
            if (logCooldown > 0f) logCooldown -= Time.deltaTime;
            return;
        }

        Vector2 thumbstick = OVRInput.Get(OVRInput.RawAxis2D.LThumbstick);

        if (thumbstick == Vector2.zero)
        {
            thumbstick = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        }

        float moveX = thumbstick.x;
        float moveZ = thumbstick.y;

        Camera movementCamera = GetMovementCamera();
        if (movementCamera == null) return;

        Vector3 camForward = movementCamera.transform.forward;
        Vector3 camRight = movementCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = (camRight * moveX + camForward * moveZ);

        if (isInBasket)
        {
            hasExitedBasketOnce = true; // Mark that we entered so we know when we exit

            transform.position += moveDir * (moveSpeed * basketMoveSpeedMultiplier) * Time.deltaTime;

            Vector3 localPos = transform.localPosition;
            Vector2 flatPos = new Vector2(localPos.x, localPos.z);
            
            if (flatPos.magnitude > basketRadius) 
            {
                flatPos = flatPos.normalized * basketRadius;
                localPos.x = flatPos.x;
                localPos.z = flatPos.y;
                transform.localPosition = localPos;
            }
        }
        else
        {
            if (hasExitedBasketOnce)
            {
                if (logCooldown <= 0f)
                {
                    Debug.Log($"[PlayerController] GROUND: cc_exists:{(cc != null)}, cc_enabled:{(cc != null && cc.enabled)}, input:{(moveX != 0 || moveZ != 0)}, MapActive:{(BalloonMapSystem.Instance != null && BalloonMapSystem.Instance.IsActive)}");
                    logCooldown = 1f;
                }
                else
                {
                    logCooldown -= Time.deltaTime;
                }
            }

            if (cc != null && cc.enabled)
            {
                Vector3 move = moveDir * moveSpeed;

                if (cc.isGrounded && verticalVelocity < 0f)
                {
                    verticalVelocity = -groundedStickForce;
                }
                else
                {
                    verticalVelocity -= gravity * Time.deltaTime;
                }

                move.y = verticalVelocity;

                CollisionFlags collisionFlags = cc.Move(move * Time.deltaTime);

                if ((collisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
                {
                    verticalVelocity = -groundedStickForce;
                }
                
                if (hasExitedBasketOnce && (moveX != 0 || moveZ != 0))
                {
                    Debug.Log($"[PlayerController] Executed cc.Move() with vector {move}");
                }
            }
            else if (hasExitedBasketOnce && (moveX != 0 || moveZ != 0))
            {
                 Debug.LogWarning("[PlayerController] Wants to move but CharacterController is DISABLED or NULL!");
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
