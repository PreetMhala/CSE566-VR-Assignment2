using UnityEngine;
using UnityEngine.UI;

public class FruitSelector : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;

    [Header("Settings")]
    public float gazeSelectTime = 1.5f;
    public float gazeRange = 5f;
    public OVRInput.RawButton toggleBasketModeButton = OVRInput.RawButton.RIndexTrigger;
    public KeyCode toggleBasketModeKey = KeyCode.F;

    // ── State ──
    private FruitIconTag currentGazedIcon = null;
    private float gazeTimer = 0f;
    private FeedingZone activeZone = null;
    private bool isBasketSelectionMode = false;

    // ── UI ──
    private Image selectionCircle;
    private Image selectionDot;
    private Text selectionText;
    private GameObject selectionUI;
    private LineRenderer basketRay;
    private GameObject basketCursor;
    private Renderer basketCursorRenderer;
    private CameraViewToggle cameraViewToggle;

    void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        cameraViewToggle = CameraViewToggle.Instance != null ? CameraViewToggle.Instance : FindObjectOfType<CameraViewToggle>();
        CreateSelectionUI();
        CreateBasketPointer();
    }

    void CreateSelectionUI()
    {
        // World-space canvas for gaze selection indicator
        selectionUI = new GameObject("FruitSelectionUI");
        Canvas canvas = selectionUI.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        selectionUI.transform.SetParent(playerCamera.transform, false);
        selectionUI.transform.localPosition = new Vector3(0, -0.15f, 1.5f);
        selectionUI.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        selectionUI.AddComponent<CanvasScaler>();

        // Radial fill circle
        GameObject circleObj = new GameObject("SelectCircle");
        circleObj.transform.SetParent(selectionUI.transform, false);
        selectionCircle = circleObj.AddComponent<Image>();
        selectionCircle.color = new Color(0.8f, 0.95f, 1f, 0.8f);
        selectionCircle.type = Image.Type.Filled;
        selectionCircle.fillMethod = Image.FillMethod.Radial360;
        selectionCircle.fillOrigin = (int)Image.Origin360.Top;
        selectionCircle.fillClockwise = true;
        selectionCircle.fillAmount = 0f;
        RectTransform circleRT = selectionCircle.GetComponent<RectTransform>();
        circleRT.sizeDelta = new Vector2(60, 60);
        circleRT.anchorMin = new Vector2(0.5f, 0.5f);
        circleRT.anchorMax = new Vector2(0.5f, 0.5f);

        GameObject dotObj = new GameObject("SelectDot");
        dotObj.transform.SetParent(selectionUI.transform, false);
        selectionDot = dotObj.AddComponent<Image>();
        selectionDot.color = new Color(1f, 0.75f, 0.1f, 0.95f);
        RectTransform dotRT = selectionDot.GetComponent<RectTransform>();
        dotRT.sizeDelta = new Vector2(12, 12);
        dotRT.anchorMin = new Vector2(0.5f, 0.5f);
        dotRT.anchorMax = new Vector2(0.5f, 0.5f);

        // Text label
        GameObject textObj = new GameObject("SelectText");
        textObj.transform.SetParent(selectionUI.transform, false);
        selectionText = textObj.AddComponent<Text>();
        selectionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        selectionText.fontSize = 18;
        selectionText.alignment = TextAnchor.MiddleCenter;
        selectionText.horizontalOverflow = HorizontalWrapMode.Overflow;
        selectionText.verticalOverflow = VerticalWrapMode.Overflow;
        selectionText.color = Color.white;
        RectTransform textRT = selectionText.GetComponent<RectTransform>();
        textRT.sizeDelta = new Vector2(300, 90);
        textRT.anchoredPosition = new Vector2(0, -65);
        textRT.anchorMin = new Vector2(0.5f, 0.5f);
        textRT.anchorMax = new Vector2(0.5f, 0.5f);

        selectionUI.SetActive(false);
    }

    void CreateBasketPointer()
    {
        GameObject rayObject = new GameObject("BasketSelectionRay");
        basketRay = rayObject.AddComponent<LineRenderer>();
        basketRay.positionCount = 2;
        basketRay.enabled = false;
        basketRay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        basketRay.receiveShadows = false;
        basketRay.useWorldSpace = true;
        basketRay.widthMultiplier = 0.008f;
        basketRay.material = new Material(Shader.Find("Sprites/Default"));
        basketRay.startColor = new Color(0.2f, 0.95f, 1f, 0.9f);
        basketRay.endColor = new Color(1f, 0.9f, 0.3f, 0.95f);

        basketCursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        basketCursor.name = "BasketSelectionCursor";
        basketCursor.transform.localScale = Vector3.one * 0.035f;
        basketCursorRenderer = basketCursor.GetComponent<Renderer>();
        basketCursorRenderer.material = new Material(Shader.Find("Sprites/Default"));
        basketCursorRenderer.material.color = new Color(1f, 0.92f, 0.35f, 0.95f);
        Object.Destroy(basketCursor.GetComponent<Collider>());
        basketCursor.SetActive(false);
    }

    void Update()
    {
        bool togglePressed = OVRInput.GetDown(toggleBasketModeButton);
        if (!togglePressed) togglePressed = Input.GetKeyDown(toggleBasketModeKey);

        // Find if player is in any feeding zone
        activeZone = FindActiveZone();
        if (activeZone == null)
        {
            ExitBasketSelectionMode();
            UpdateBasketPointer(false, playerCamera.transform.position, playerCamera.transform.position + playerCamera.transform.forward);
            ResetGaze();
            return;
        }

        if (togglePressed)
        {
            if (cameraViewToggle != null && !cameraViewToggle.IsFirstPerson())
            {
                ExitBasketSelectionMode();
                return;
            }

            if (isBasketSelectionMode) ExitBasketSelectionMode();
            else EnterBasketSelectionMode();
        }

        if (!isBasketSelectionMode)
        {
            UpdateBasketPointer(false, playerCamera.transform.position, playerCamera.transform.position + playerCamera.transform.forward);
            ResetGaze();
            return;
        }

        // Raycast for fruit icons in the basket
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, gazeRange))
        {
            UpdateBasketPointer(true, ray.origin, hit.point);

            FruitIconTag icon = hit.collider.GetComponent<FruitIconTag>();
            if (icon != null)
            {
                if (currentGazedIcon != icon)
                {
                    // Started gazing at a new fruit icon
                    SetHighlightedIcon(currentGazedIcon, false);
                    currentGazedIcon = icon;
                    SetHighlightedIcon(currentGazedIcon, true);
                    gazeTimer = 0f;
                }

                gazeTimer += Time.deltaTime;

                // Show selection UI
                selectionUI.SetActive(true);
                selectionCircle.fillAmount = gazeTimer / gazeSelectTime;

                string fruitName = GameManager.FruitNames.ContainsKey(icon.fruitType)
                    ? GameManager.FruitNames[icon.fruitType] : icon.fruitType.ToString();
                selectionText.text = "Selecting " + fruitName + "...";

                // Color the circle based on whether it's the correct fruit
                bool isCorrect = (icon.fruitType == activeZone.zoneType);
                selectionDot.color = isCorrect ? new Color(0.35f, 1f, 0.4f, 0.95f) : new Color(1f, 0.55f, 0.2f, 0.95f);
                selectionCircle.color = isCorrect
                    ? new Color(0f, 1f, 0.3f, 0.8f) // Green
                    : new Color(1f, 1f, 0f, 0.8f);   // Yellow (might be wrong)

                // Check if gaze is complete
                if (gazeTimer >= gazeSelectTime)
                {
                    SelectFruit(icon, isCorrect);
                    ExitBasketSelectionMode();
                    ResetGaze();
                }

                return;
            }
        }
        else
        {
            Vector3 pointerEnd = ray.origin + ray.direction * gazeRange;
            UpdateBasketPointer(true, ray.origin, pointerEnd);
        }

        // Not gazing at any fruit icon
        if (selectionUI != null)
        {
            selectionUI.SetActive(true);
            selectionCircle.fillAmount = 0f;
            selectionCircle.color = new Color(0.8f, 0.95f, 1f, 0.55f);
            selectionDot.color = new Color(1f, 0.92f, 0.35f, 0.95f);
            selectionText.text = "Basket mode active\nLook at a fruit section\nPress Right Trigger to cancel";
            selectionText.color = Color.white;
        }
        SetHighlightedIcon(currentGazedIcon, false);
        currentGazedIcon = null;
        gazeTimer = 0f;
    }

    FeedingZone FindActiveZone()
    {
        FeedingZone[] zones = FindObjectsOfType<FeedingZone>();
        foreach (FeedingZone zone in zones)
        {
            if (zone.playerInZone) return zone;
        }
        return null;
    }

    void SelectFruit(FruitIconTag icon, bool isCorrect)
    {
        if (isCorrect)
        {
            Debug.Log("[FruitSelector] Correct fruit selected: " + icon.fruitType);

            // Trigger the feeding sequence
            if (activeZone != null && activeZone.associatedBird != null)
            {
                if (activeZone.associatedBird.TryStartFeeding())
                {
                    selectionText.text = "✓ " + GameManager.FruitNames[icon.fruitType] + " selected!";
                    selectionText.color = new Color(0.3f, 1f, 0.5f);
                }
            }
        }
        else
        {
            Debug.Log("[FruitSelector] Wrong fruit! " + icon.fruitType + " ≠ " + activeZone.zoneType);

            // Visual error feedback
            selectionCircle.color = Color.red;
            selectionText.text = "✗ Wrong fruit!";
            selectionText.color = Color.red;

            // Brief haptic feedback on Quest
            OVRInput.SetControllerVibration(0.5f, 0.5f, OVRInput.Controller.RTouch);
        }
    }

    void EnterBasketSelectionMode()
    {
        isBasketSelectionMode = true;
        gazeTimer = 0f;
        currentGazedIcon = null;

        if (selectionUI != null)
        {
            selectionUI.SetActive(true);
            selectionCircle.fillAmount = 0f;
            selectionCircle.color = new Color(0.8f, 0.95f, 1f, 0.55f);
            selectionDot.color = new Color(1f, 0.92f, 0.35f, 0.95f);
            selectionText.text = "Basket mode active\nLook at a fruit section\nPress Right Trigger to cancel";
            selectionText.color = Color.white;
        }

        UpdateBasketPointer(true, playerCamera.transform.position, playerCamera.transform.position + playerCamera.transform.forward * gazeRange);
    }

    void ExitBasketSelectionMode()
    {
        if (!isBasketSelectionMode && (selectionUI == null || !selectionUI.activeSelf)) return;

        isBasketSelectionMode = false;
        SetHighlightedIcon(currentGazedIcon, false);
        currentGazedIcon = null;
        gazeTimer = 0f;

        if (selectionUI != null) selectionUI.SetActive(false);
        UpdateBasketPointer(false, playerCamera.transform.position, playerCamera.transform.position + playerCamera.transform.forward);
    }

    void SetHighlightedIcon(FruitIconTag icon, bool highlighted)
    {
        if (icon == null) return;

        if (icon.transform != null)
        {
            icon.transform.localScale = highlighted ? icon.highlightedLocalScale : icon.defaultLocalScale;
        }

        if (icon.trayRenderer != null)
        {
            Color targetColor = highlighted ? icon.highlightedTrayColor : icon.defaultTrayColor;

            icon.trayRenderer.material.color = targetColor;
            if (icon.trayRenderer.material.HasProperty("_BaseColor"))
            {
                icon.trayRenderer.material.SetColor("_BaseColor", targetColor);
            }
        }
    }

    void ResetGaze()
    {
        SetHighlightedIcon(currentGazedIcon, false);
        currentGazedIcon = null;
        gazeTimer = 0f;
        if (selectionCircle != null) selectionCircle.fillAmount = 0f;
        if (selectionUI != null && selectionUI.activeSelf)
        {
            if (!isBasketSelectionMode) selectionUI.SetActive(false);
        }
        if (selectionText != null)
        {
            selectionText.color = Color.white;
        }
    }

    void UpdateBasketPointer(bool visible, Vector3 start, Vector3 end)
    {
        if (basketRay != null)
        {
            basketRay.enabled = visible;
            if (visible)
            {
                basketRay.SetPosition(0, start);
                basketRay.SetPosition(1, end);
            }
        }

        if (basketCursor != null)
        {
            basketCursor.SetActive(visible);
            if (visible)
            {
                basketCursor.transform.position = end;
                if (playerCamera != null)
                {
                    basketCursor.transform.rotation = Quaternion.LookRotation(playerCamera.transform.forward);
                }
            }
        }
    }
}
