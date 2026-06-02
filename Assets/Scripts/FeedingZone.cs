using UnityEngine;
using UnityEngine.UI;

public class FeedingZone : MonoBehaviour
{
    [Header("Zone Settings")]
    public FruitType zoneType;

    [Header("References")]
    public BirdFeeding associatedBird;

    // ── State ──
    [HideInInspector] public bool playerInZone = false;

    // ── Prompt UI ──
    private GameObject promptCanvas;
    private Text promptText;
    private CameraViewToggle cameraViewToggle;

    void Start()
    {
        cameraViewToggle = CameraViewToggle.Instance != null ? CameraViewToggle.Instance : FindObjectOfType<CameraViewToggle>();
        CreatePromptUI();

        // ── Fix: Add a Rigidbody so trigger events from child colliders bubble up ──
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // ── Fix: Add a large SphereCollider directly on THIS object as trigger ──
        // This ensures OnTriggerEnter fires on this script's GameObject
        SphereCollider sc = GetComponent<SphereCollider>();
        if (sc == null) sc = gameObject.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 20f; // Large detection radius — adjust if needed

        // Also set any existing child colliders as triggers
        Collider[] childCols = GetComponentsInChildren<Collider>();
        foreach (Collider col in childCols)
        {
            if (col != sc) col.isTrigger = true;
        }

        Debug.Log("[FeedingZone] " + zoneType + " zone initialized at " + transform.position);
    }

    void CreatePromptUI()
    {
        // World-space canvas for the zone prompt (floats above the zone)
        promptCanvas = new GameObject("FeedingPrompt_" + zoneType);
        Canvas canvas = promptCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        promptCanvas.transform.SetParent(transform, false);
        promptCanvas.transform.localPosition = new Vector3(0, 15f, 0); // Above the bubble
        promptCanvas.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
        promptCanvas.AddComponent<CanvasScaler>();

        // Background
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(promptCanvas.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.7f);
        RectTransform bgRT = bgImg.GetComponent<RectTransform>();
        bgRT.sizeDelta = new Vector2(520, 110);

        // Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(promptCanvas.transform, false);
        promptText = textObj.AddComponent<Text>();
        promptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        promptText.fontSize = 28;
        promptText.alignment = TextAnchor.MiddleCenter;
        promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
        promptText.verticalOverflow = VerticalWrapMode.Overflow;
        promptText.color = GameManager.FruitColors.ContainsKey(zoneType) ? GameManager.FruitColors[zoneType] : Color.white;
        RectTransform textRT = promptText.GetComponent<RectTransform>();
        textRT.sizeDelta = new Vector2(500, 100);

        UpdatePromptText();

        promptCanvas.SetActive(false);
    }

    void Update()
    {
        // Billboard: make prompt face the camera
        if (promptCanvas != null && promptCanvas.activeSelf && Camera.main != null)
        {
            promptCanvas.transform.LookAt(Camera.main.transform);
            promptCanvas.transform.Rotate(0, 180, 0); // Flip to face toward camera
            UpdatePromptText();
        }
    }

    void UpdatePromptText()
    {
        if (promptText == null) return;

        if (cameraViewToggle == null)
        {
            cameraViewToggle = CameraViewToggle.Instance != null ? CameraViewToggle.Instance : FindObjectOfType<CameraViewToggle>();
        }

        string fruitName = GameManager.FruitNames.ContainsKey(zoneType) ? GameManager.FruitNames[zoneType] : zoneType.ToString();

        if (cameraViewToggle != null && !cameraViewToggle.IsFirstPerson())
        {
            promptText.text = "Press A to auto-place " + fruitName + "\nSwitch to first-person for basket selection";
        }
        else
        {
            promptText.text = "Press A to auto-place " + fruitName + "\nPress Right Trigger to open basket";
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Check if it's the player
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc == null) pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;

        playerInZone = true;
        if (promptCanvas != null) promptCanvas.SetActive(true);

        Debug.Log("[FeedingZone] Player entered " + zoneType + " zone");
    }

    void OnTriggerExit(Collider other)
    {
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc == null) pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;

        playerInZone = false;
        if (promptCanvas != null) promptCanvas.SetActive(false);

        Debug.Log("[FeedingZone] Player left " + zoneType + " zone");
    }

    /// <summary>Called when player presses the feed button inside this zone.</summary>
    public bool TryFeed()
    {
        if (!playerInZone) return false;
        if (GameManager.Instance == null) return false;

        // Check if the player has this fruit available
        if (!GameManager.Instance.HasFruitAvailable(zoneType))
        {
            Debug.Log("[FeedingZone] No " + zoneType + " fruits available to feed!");
            return false;
        }

        // Check if bird still needs feeding
        if (GameManager.Instance.GetRemainingToFeed(zoneType) <= 0)
        {
            Debug.Log("[FeedingZone] " + zoneType + " bird is fully fed!");
            return false;
        }

        return true;
    }
}
