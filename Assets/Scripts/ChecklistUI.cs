using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class ChecklistUI : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;

    [Header("Settings")]
    public float distanceFromCamera = 1.2f;

    // ── Internal ──
    private GameObject canvasObj;
    private bool isVisible = false;
    private Dictionary<FruitType, Text> collectedTexts = new Dictionary<FruitType, Text>();
    private Dictionary<FruitType, Text> fedTexts = new Dictionary<FruitType, Text>();
    private Dictionary<FruitType, Image> checkMarks = new Dictionary<FruitType, Image>();
    private Text titleText;
    private Text statusText;

    string GetBirdPreferenceLabel(FruitType ft)
    {
        switch (ft)
        {
            case FruitType.Apple: return "Red bird prefers this";
            case FruitType.Pear: return "Yellow bird prefers this";
            case FruitType.Fig: return "Pink bird prefers this";
            case FruitType.Grape: return "Green bird prefers this";
            case FruitType.Strawberry: return "Blue bird prefers this";
            default: return "Matching bird prefers this";
        }
    }

    void Start()
    {
        CreateUI();
        canvasObj.SetActive(false);

        // Subscribe to events
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnFruitCollected += OnFruitChanged;
            GameManager.Instance.OnBirdFed += OnFruitChanged;
            GameManager.Instance.OnAllFruitsCollected += OnAllCollected;
            GameManager.Instance.OnAllBirdsFed += OnAllFed;
        }
    }

    void Update()
    {
        // Toggle: Y button on Quest, C key in Editor
        bool togglePressed = OVRInput.GetDown(OVRInput.RawButton.Y);
        if (!togglePressed)
            togglePressed = Input.GetKeyDown(KeyCode.C);

        if (togglePressed)
        {
            isVisible = !isVisible;
            canvasObj.SetActive(isVisible);
            if (isVisible) RefreshAll();
        }

        // Keep checklist in front of camera when visible
        if (isVisible && canvasObj != null)
        {
            canvasObj.transform.position = playerCamera.transform.position
                + playerCamera.transform.forward * distanceFromCamera;
            canvasObj.transform.rotation = playerCamera.transform.rotation;
        }
    }

    void CreateUI()
    {
        // ── Canvas ──
        canvasObj = new GameObject("ChecklistCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        // ── Background Panel ──
        GameObject panelObj = new GameObject("Panel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        Image panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0.05f, 0.05f, 0.15f, 0.92f);
        RectTransform panelRT = panelImg.GetComponent<RectTransform>();
        panelRT.sizeDelta = new Vector2(500, 580);
        panelRT.anchoredPosition = Vector2.zero;

        // ── Border (inner glow effect) ──
        GameObject borderObj = new GameObject("Border");
        borderObj.transform.SetParent(panelObj.transform, false);
        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.color = new Color(0.3f, 0.6f, 1f, 0.3f);
        RectTransform borderRT = borderImg.GetComponent<RectTransform>();
        borderRT.sizeDelta = new Vector2(496, 576);
        borderRT.anchoredPosition = Vector2.zero;

        // Re-add the background on top of the border to create a border effect
        GameObject innerObj = new GameObject("Inner");
        innerObj.transform.SetParent(panelObj.transform, false);
        Image innerImg = innerObj.AddComponent<Image>();
        innerImg.color = new Color(0.05f, 0.05f, 0.15f, 0.95f);
        RectTransform innerRT = innerImg.GetComponent<RectTransform>();
        innerRT.sizeDelta = new Vector2(490, 570);
        innerRT.anchoredPosition = Vector2.zero;

        // ── Title ──
        titleText = CreateText(innerObj.transform, "Bird Feeding Checklist",
            24, FontStyle.Bold, Color.white, new Vector2(0, 250), new Vector2(440, 50));

        // ── Column Headers ──
        CreateText(innerObj.transform, "Fruit", 16, FontStyle.Bold,
            new Color(0.7f, 0.7f, 0.7f), new Vector2(-130, 210), new Vector2(180, 30));
        CreateText(innerObj.transform, "Collect", 16, FontStyle.Bold,
            new Color(0.7f, 0.7f, 0.7f), new Vector2(70, 210), new Vector2(80, 30));
        CreateText(innerObj.transform, "Feed", 16, FontStyle.Bold,
            new Color(0.7f, 0.7f, 0.7f), new Vector2(160, 210), new Vector2(80, 30));

        // ── Divider line ──
        GameObject divider = new GameObject("Divider");
        divider.transform.SetParent(innerObj.transform, false);
        Image divImg = divider.AddComponent<Image>();
        divImg.color = new Color(0.3f, 0.5f, 0.8f, 0.5f);
        RectTransform divRT = divImg.GetComponent<RectTransform>();
        divRT.sizeDelta = new Vector2(450, 2);
        divRT.anchoredPosition = new Vector2(0, 192);

        // ── Fruit rows ──
        float rowY = 155f;
        float rowHeight = 78f;

        foreach (FruitType ft in Enum.GetValues(typeof(FruitType)))
        {
            Color fruitColor = GameManager.FruitColors[ft];
            string fruitName = GameManager.FruitNames[ft];
            int required = GameManager.Instance != null ? GameManager.Instance.requiredFruits[ft] : 0;

            // Color dot
            GameObject dot = new GameObject("Dot_" + ft);
            dot.transform.SetParent(innerObj.transform, false);
            Image dotImg = dot.AddComponent<Image>();
            dotImg.color = fruitColor;
            RectTransform dotRT = dotImg.GetComponent<RectTransform>();
            dotRT.sizeDelta = new Vector2(24, 24);
            dotRT.anchoredPosition = new Vector2(-215, rowY + 4f);

            // Fruit name
            CreateText(innerObj.transform, fruitName, 20, FontStyle.Normal,
                fruitColor, new Vector2(-135, rowY + 12f), new Vector2(170, 30));
            CreateText(innerObj.transform, GetBirdPreferenceLabel(ft), 12, FontStyle.Italic,
                new Color(0.78f, 0.82f, 0.95f), new Vector2(-135, rowY - 12f), new Vector2(220, 24));

            // Collected count
            Text collText = CreateText(innerObj.transform, "0/" + required, 20, FontStyle.Normal,
                Color.white, new Vector2(70, rowY), new Vector2(80, 30));
            collectedTexts[ft] = collText;

            // Fed count
            Text fedText = CreateText(innerObj.transform, "0/" + required, 20, FontStyle.Normal,
                Color.white, new Vector2(160, rowY), new Vector2(80, 30));
            fedTexts[ft] = fedText;

            // Checkmark (hidden initially)
            GameObject checkObj = new GameObject("Check_" + ft);
            checkObj.transform.SetParent(innerObj.transform, false);
            Image checkImg = checkObj.AddComponent<Image>();
            checkImg.color = new Color(0.2f, 1f, 0.4f, 1f);
            RectTransform checkRT = checkImg.GetComponent<RectTransform>();
            checkRT.sizeDelta = new Vector2(20, 20);
            checkRT.anchoredPosition = new Vector2(220, rowY);
            checkObj.SetActive(false);
            checkMarks[ft] = checkImg;

            rowY -= rowHeight;
        }

        // ── Status text at bottom ──
        statusText = CreateText(innerObj.transform, "Collect all fruits from the trees!",
            16, FontStyle.Italic, new Color(0.8f, 0.8f, 0.3f), new Vector2(0, rowY - 6), new Vector2(430, 40));

        // ── Button hint ──
        CreateText(innerObj.transform, "Press Y to close",
            14, FontStyle.Normal, new Color(0.5f, 0.5f, 0.5f), new Vector2(0, rowY - 42), new Vector2(430, 30));
    }

    Text CreateText(Transform parent, string content, int fontSize, FontStyle style,
        Color color, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject("Text_" + content.Substring(0, Mathf.Min(10, content.Length)));
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rt = txt.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        return txt;
    }

    // ── Event handlers ──

    void OnFruitChanged(FruitType ft)
    {
        RefreshRow(ft);
    }

    void OnAllCollected()
    {
        if (statusText != null)
        {
            statusText.text = "All fruits collected! Feed the birds!";
            statusText.color = new Color(0.3f, 1f, 0.5f);
        }
    }

    void OnAllFed()
    {
        if (statusText != null)
        {
            statusText.text = "★ All birds fed! Assignment complete! ★";
            statusText.color = new Color(1f, 0.85f, 0.2f);
        }
    }

    void RefreshAll()
    {
        if (GameManager.Instance == null) return;
        foreach (FruitType ft in Enum.GetValues(typeof(FruitType)))
        {
            RefreshRow(ft);
        }

        if (GameManager.Instance.AllBirdsFed)
            OnAllFed();
        else if (GameManager.Instance.AllFruitsCollected)
            OnAllCollected();
    }

    void RefreshRow(FruitType ft)
    {
        if (GameManager.Instance == null) return;

        int required = GameManager.Instance.requiredFruits[ft];
        int collected = GameManager.Instance.collectedFruits[ft];
        int fed = GameManager.Instance.fedFruits[ft];

        if (collectedTexts.ContainsKey(ft))
        {
            collectedTexts[ft].text = collected + "/" + required;
            collectedTexts[ft].color = (collected >= required) ? new Color(0.2f, 1f, 0.4f) : Color.white;
        }

        if (fedTexts.ContainsKey(ft))
        {
            fedTexts[ft].text = fed + "/" + required;
            fedTexts[ft].color = (fed >= required) ? new Color(0.2f, 1f, 0.4f) : Color.white;
        }

        if (checkMarks.ContainsKey(ft))
        {
            checkMarks[ft].gameObject.SetActive(fed >= required);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnFruitCollected -= OnFruitChanged;
            GameManager.Instance.OnBirdFed -= OnFruitChanged;
            GameManager.Instance.OnAllFruitsCollected -= OnAllCollected;
            GameManager.Instance.OnAllBirdsFed -= OnAllFed;
        }
    }
}
