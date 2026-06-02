using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class GazeSystem : MonoBehaviour
{
    [Header("Fruit Pickup")]
    public float fruitPickupRange = 50f;

    [Header("References")]
    public Transform hotAirBalloon;
    public Camera playerCamera;

    [Header("Balloon Settings")]
    public float enterDistance = 10f;       // How close to balloon to press B to enter
    public float riseSpeed = 2500f;
    public float descendSpeed = 1500f;
    public float maxHeight = 60f;
    public float teleportFlySpeed = 200f;    // Speed of balloon flying to teleport target

    // ── Internal state ──
    private bool isInBalloon = false;
    private bool burnerOn = false;
    private bool balloonInAir = false;
    private bool isTeleporting = false;
    private bool hasUsedBurner = false;
    private float exitCooldown = 0f;        // Prevents immediate re-enter
    private Vector3 teleportTarget;

    // ── Fruit gaze tracking ──
    private Fruit currentGazedFruit = null;

    // ── UI references ──
    private GameObject fireEffect;

    // ── Crosshair reference ──
    private Image crosshairImage;
    private Color crosshairDefaultColor = Color.blue;
    private Color crosshairFruitColor = Color.yellow;

    // ── Balloon status text ──
    private Text balloonStatusText;
    private GameObject balloonStatusCanvas;

    // ── Public accessors ──
    public bool IsInBalloon => isInBalloon;
    public bool IsBalloonInAir => balloonInAir;

    private static GazeSystem _instance;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("[GazeSystem] duplicate instance detected and destroyed on " + gameObject.name);
            Destroy(this);
            return;
        }
        _instance = this;

        riseSpeed = 2500f;
        descendSpeed = 1500f;
        maxHeight = 60f;
    }

    void Start()
    {
        CreateCrosshairUI();
        CreateFireEffect();
        CreateBalloonStatusUI();

        if (BalloonMapSystem.Instance == null && FindObjectOfType<BalloonMapSystem>() == null)
        {
            Debug.Log("[GazeSystem] Spawning BalloonMapSystem manually.");
            GameObject mapObj = new GameObject("BalloonMapSystem_AutoSpawned");
            BalloonMapSystem bms = mapObj.AddComponent<BalloonMapSystem>();
            bms.playerCamera = playerCamera; // Pass the explicitly known camera
        }
    }

    Transform GetPlayerRoot()
    {
        PlayerController pc = playerCamera.GetComponentInParent<PlayerController>();
        if (pc != null) return pc.transform;
        return playerCamera.transform.root;
    }

    void CreateCrosshairUI()
    {
        GameObject canvasObj = new GameObject("GazeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.transform.SetParent(playerCamera.transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0f, 1.5f);
        canvasObj.transform.localRotation = Quaternion.identity;
        canvasObj.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        // Crosshair dot
        GameObject crosshairObj = new GameObject("Crosshair");
        crosshairObj.transform.SetParent(canvasObj.transform, false);
        crosshairImage = crosshairObj.AddComponent<Image>();
        crosshairImage.color = crosshairDefaultColor;
        RectTransform crossRT = crosshairImage.GetComponent<RectTransform>();
        crossRT.anchoredPosition = Vector2.zero;
        crossRT.sizeDelta = new Vector2(10, 10);
        crossRT.anchorMin = new Vector2(0.5f, 0.5f);
        crossRT.anchorMax = new Vector2(0.5f, 0.5f);
    }

    void CreateFireEffect()
    {
        fireEffect = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fireEffect.name = "FireEffect";
        fireEffect.transform.SetParent(hotAirBalloon);
        fireEffect.transform.localPosition = new Vector3(0, 4.5f, 0);
        Destroy(fireEffect.GetComponent<Collider>());
        fireEffect.GetComponent<Renderer>().material.color = Color.red;
        fireEffect.SetActive(false);
    }

    void CreateBalloonStatusUI()
    {
        // World-space text that shows balloon instructions near the balloon
        balloonStatusCanvas = new GameObject("BalloonStatusCanvas");
        Canvas canvas = balloonStatusCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        balloonStatusCanvas.transform.SetParent(playerCamera.transform, false);
        balloonStatusCanvas.transform.localPosition = new Vector3(0, -0.2f, 1.5f);
        balloonStatusCanvas.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
        balloonStatusCanvas.AddComponent<CanvasScaler>();

        // Background
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(balloonStatusCanvas.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.65f);
        RectTransform bgRT = bgImg.GetComponent<RectTransform>();
        bgRT.sizeDelta = new Vector2(500, 60);
        bgRT.anchorMin = new Vector2(0.5f, 0.5f);
        bgRT.anchorMax = new Vector2(0.5f, 0.5f);

        // Text
        GameObject textObj = new GameObject("StatusText");
        textObj.transform.SetParent(balloonStatusCanvas.transform, false);
        balloonStatusText = textObj.AddComponent<Text>();
        balloonStatusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        balloonStatusText.fontSize = 24;
        balloonStatusText.alignment = TextAnchor.MiddleCenter;
        balloonStatusText.horizontalOverflow = HorizontalWrapMode.Overflow;
        balloonStatusText.color = Color.white;
        RectTransform textRT = balloonStatusText.GetComponent<RectTransform>();
        textRT.sizeDelta = new Vector2(480, 50);
        textRT.anchorMin = new Vector2(0.5f, 0.5f);
        textRT.anchorMax = new Vector2(0.5f, 0.5f);

        balloonStatusCanvas.SetActive(false);
    }

    void ShowStatus(string msg)
    {
        if (balloonStatusCanvas != null) balloonStatusCanvas.SetActive(true);
        if (balloonStatusText != null) balloonStatusText.text = msg;
    }

    void HideStatus()
    {
        if (balloonStatusCanvas != null) balloonStatusCanvas.SetActive(false);
    }

    void Update()
    {
        // Tick down exit cooldown
        if (exitCooldown > 0f) exitCooldown -= Time.deltaTime;

        HandleFruitGaze();
        HandleBalloonButton();
    }

    void HandleFruitGaze()
    {
        if (isInBalloon) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, fruitPickupRange, ~0, QueryTriggerInteraction.Ignore))
        {
            Fruit fruit = hit.collider.GetComponent<Fruit>();
            if (fruit == null)
                fruit = hit.collider.GetComponentInParent<Fruit>();
            if (fruit == null)
                fruit = hit.collider.GetComponentInChildren<Fruit>();

            if (fruit != null && fruit.gameObject.activeSelf)
            {
                if (currentGazedFruit != fruit)
                {
                    if (currentGazedFruit != null) currentGazedFruit.SetHighlighted(false);
                    currentGazedFruit = fruit;
                    currentGazedFruit.SetHighlighted(true);
                }

                if (crosshairImage != null) crosshairImage.color = crosshairFruitColor;

                bool pickupPressed = OVRInput.GetDown(OVRInput.RawButton.A);
                if (!pickupPressed)
                    pickupPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);

                if (pickupPressed)
                {
                    fruit.Collect();
                    currentGazedFruit = null;
                    if (crosshairImage != null) crosshairImage.color = crosshairDefaultColor;
                }
                return;
            }
        }

        if (currentGazedFruit != null)
        {
            currentGazedFruit.SetHighlighted(false);
            currentGazedFruit = null;
        }
        if (crosshairImage != null) crosshairImage.color = crosshairDefaultColor;
    }

    void HandleBalloonButton()
    {
        if (isTeleporting) return; // Don't accept input during teleport flight

        // B button on Quest, E key in Editor
        bool bPressed = OVRInput.GetDown(OVRInput.RawButton.B);
        if (!bPressed)
            bPressed = Input.GetKeyDown(KeyCode.E);

        // ── Show proximity hint when near balloon but not inside ──
        if (!isInBalloon && !bPressed)
        {
            float distToBalloon = Vector3.Distance(GetPlayerRoot().position, hotAirBalloon.position);
            if (distToBalloon < enterDistance && exitCooldown <= 0f)
            {
                ShowStatus("Press B to enter balloon");
            }
            else
            {
                HideStatus();
            }
            return;
        }

        if (!bPressed) 
        {
            // While in balloon, show context-appropriate hint
            if (isInBalloon && !isTeleporting)
            {
                if (BalloonMapSystem.Instance != null && BalloonMapSystem.Instance.IsActive)
                    ShowStatus("Move Map Crosshair with Joystick | A = Fly | B = Close Map");
                else if (hasUsedBurner)
                    ShowStatus("Landed! Press B to exit balloon");
                else
                    ShowStatus("Press B to view landing sites map");
            }
            return;
        }

        Debug.Log("[B-Button] B was physically pressed! isInBalloon: " + isInBalloon);

        if (!isInBalloon)
        {
            // Check if close enough to enter
            float distToBalloon = Vector3.Distance(GetPlayerRoot().position, hotAirBalloon.position);
            if (distToBalloon < enterDistance && exitCooldown <= 0f)
            {
                EnterBalloon();
            }
        }
        else
        {
            Debug.Log("[B-Button] Already in balloon. Is map active?: " + (BalloonMapSystem.Instance != null && BalloonMapSystem.Instance.IsActive) + " | hasUsedBurner: " + hasUsedBurner + " | mapInstanceNull?: " + (BalloonMapSystem.Instance == null));
            
            // Already in balloon
            if (BalloonMapSystem.Instance != null && BalloonMapSystem.Instance.IsActive)
            {
                Debug.Log("[B-Button] Hiding map.");
                BalloonMapSystem.Instance.HideMap();
            }
            else if (!hasUsedBurner)
            {
                Debug.Log("[B-Button] Trying to show map.");
                // Just entered, grounded, haven't used burner yet → Open map
                if (BalloonMapSystem.Instance != null)
                {
                    Debug.Log("[B-Button] Calling ShowMap(true)");
                    BalloonMapSystem.Instance.ShowMap(true);
                }
                else
                {
                    Debug.Log("[B-Button] ERROR: BalloonMapSystem.Instance is NULL!");
                }
            }
            else
            {
                Debug.Log("[B-Button] Exiting balloon.");
                // Grounded, burner was already used (returned from teleport) → EXIT
                ExitBalloon();
            }
        }
    }

    void EnterBalloon()
    {
        isInBalloon = true;
        hasUsedBurner = false; // Reset so first B = open map
        Transform playerRoot = GetPlayerRoot();

        PlayerController pc = playerRoot.GetComponent<PlayerController>();
        if (pc != null) pc.SetInBasket(true);

        Transform basketFloor = hotAirBalloon.Find("BasketFloor");
        Vector3 targetPos = basketFloor != null
            ? basketFloor.position
            : new Vector3(hotAirBalloon.position.x, hotAirBalloon.position.y + 0.5f, hotAirBalloon.position.z);

        playerRoot.position = targetPos;
        playerRoot.SetParent(hotAirBalloon);

        ShowStatus("Press B to view landing sites");
        Debug.Log("[Balloon] Entered balloon");
    }

    bool TryFindGroundPoint(Vector3 samplePosition, out Vector3 groundedPosition)
    {
        float[] castHeights = { 80f, 40f, 20f };

        foreach (float castHeight in castHeights)
        {
            Vector3 rayOrigin = samplePosition + Vector3.up * castHeight;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, castHeight + 250f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(hotAirBalloon))
                {
                    groundedPosition = hit.point;
                    return true;
                }
            }
        }

        groundedPosition = samplePosition;
        return false;
    }

    Vector3 FindSafeExitPosition()
    {
        Vector3 exitDir = hotAirBalloon.right;
        exitDir.y = 0f;
        if (exitDir.sqrMagnitude < 0.001f) exitDir = Vector3.right;
        exitDir.Normalize();

        Vector3[] offsets =
        {
            exitDir * 10f,
            exitDir * 12f,
            -hotAirBalloon.forward * 10f,
            hotAirBalloon.forward * 10f
        };

        foreach (Vector3 offset in offsets)
        {
            Vector3 candidate = hotAirBalloon.position + offset;
            if (TryFindGroundPoint(candidate, out Vector3 groundedPoint))
            {
                return groundedPoint + Vector3.up * 0.05f;
            }
        }

        return hotAirBalloon.position + exitDir * 10f + Vector3.up * 0.05f;
    }

    void ExitBalloon()
    {
        isInBalloon = false;
        balloonInAir = false;
        burnerOn = false;
        hasUsedBurner = false;
        exitCooldown = 1.5f; // Prevent immediate re-enter
        if (fireEffect != null) fireEffect.SetActive(false);

        // Hide minimap
        if (BalloonMapSystem.Instance != null)
            BalloonMapSystem.Instance.HideMap();

        StartCoroutine(ExitBalloonRoutine());
    }

    System.Collections.IEnumerator ExitBalloonRoutine()
    {
        Debug.Log("[GazeSystem.ExitBalloon] --- STARTING EXIT ROUTINE ---");

        Transform playerRoot = GetPlayerRoot();
        PlayerController pc = playerRoot.GetComponent<PlayerController>();

        if (pc != null)
        {
            pc.SetInBasket(false);
        }

        playerRoot.SetParent(null, true);
        Debug.Log($"[GazeSystem.ExitBalloon] Unparented player. Current world pos: {playerRoot.position}");

        Vector3 targetPos = FindSafeExitPosition();
        Quaternion targetRot = Quaternion.Euler(0f, hotAirBalloon.eulerAngles.y, 0f);
        Debug.Log($"[GazeSystem.ExitBalloon] Safe exit position resolved to: {targetPos}");

        if (pc != null)
        {
            pc.RestoreGroundMovement(targetPos, targetRot);
        }
        else
        {
            playerRoot.SetPositionAndRotation(targetPos, targetRot);
        }

        yield return new WaitForFixedUpdate();
        Debug.Log($"[GazeSystem.ExitBalloon] Exit handoff finished. Player pos: {playerRoot.position}");

        HideStatus();
        Debug.Log("[Balloon] Exited balloon successfully! Player detached and spawned at: " + targetPos);
    }

    void SetBurner(bool on)
    {
        burnerOn = on;
        if (fireEffect != null) fireEffect.SetActive(on);

        Transform bLight = hotAirBalloon.Find("BurnerLight");
        if (bLight != null)
        {
            Light l = bLight.GetComponent<Light>();
            if (l != null) l.enabled = on;
        }
    }

    public void StartTeleport(float worldX, float worldZ)
    {
        Vector3 dest = new Vector3(worldX, 0, worldZ);
        StartCoroutine(AutonomousFlightRoutine(dest));
    }

    System.Collections.IEnumerator AutonomousFlightRoutine(Vector3 groundDestination)
    {
        isTeleporting = true;
        
        // 1. Ignition & Rise
        SetBurner(true);
        ShowStatus("Igniting burner... ascending to flight altitude");
        
        while (hotAirBalloon.position.y < maxHeight)
        {
            hotAirBalloon.position += Vector3.up * riseSpeed * Time.deltaTime;
            yield return null;
        }

        // Snap precisely to altitude
        Vector3 cruisePos = hotAirBalloon.position;
        cruisePos.y = maxHeight;
        hotAirBalloon.position = cruisePos;

        // 2. Cruise to Destination
        ShowStatus("Cruising to landing zone...");
        Vector3 targetHorizontal = new Vector3(groundDestination.x, maxHeight, groundDestination.z);
        
        while (Vector3.Distance(new Vector3(hotAirBalloon.position.x, 0, hotAirBalloon.position.z), new Vector3(targetHorizontal.x, 0, targetHorizontal.z)) > 1f)
        {
            Vector3 dir = (targetHorizontal - hotAirBalloon.position).normalized;
            hotAirBalloon.position += dir * teleportFlySpeed * Time.deltaTime;
            yield return null;
        }
        
        // Centered perfectly over target
        hotAirBalloon.position = new Vector3(targetHorizontal.x, maxHeight, targetHorizontal.z);

        // 3. Descent
        SetBurner(false);
        ShowStatus("Burner OFF. Descending to landing zone...");

        float finalTargetY = groundDestination.y + 0.5f;

        while (hotAirBalloon.position.y > finalTargetY)
        {
            float fallDist = descendSpeed * Time.deltaTime;
            
            // Safety collision check below
            RaycastHit[] hits = Physics.SphereCastAll(
                hotAirBalloon.position + Vector3.up * 1f,
                1.5f,
                Vector3.down,
                fallDist + 2f,
                ~0,
                QueryTriggerInteraction.Ignore);
            float highestY = -1000f;
            bool groundFound = false;

            foreach (RaycastHit hit in hits)
            {
                if (!hit.transform.IsChildOf(hotAirBalloon) && hit.point.y > highestY)
                {
                    highestY = hit.point.y;
                    groundFound = true;
                }
            }

            if (groundFound && (hotAirBalloon.position.y - fallDist) <= highestY)
            {
                hotAirBalloon.position = new Vector3(hotAirBalloon.position.x, highestY, hotAirBalloon.position.z);
                break;
            }

            hotAirBalloon.position += Vector3.down * fallDist;
            yield return null;
        }

        // 4. Landed
        isTeleporting = false;
        hasUsedBurner = true;
        balloonInAir = false;
        ShowStatus("Landed successfully! Press B to safely exit");
    }
}
