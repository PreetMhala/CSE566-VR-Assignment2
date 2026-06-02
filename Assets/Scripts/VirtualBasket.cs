using System;
using System.Collections.Generic;
using UnityEngine;

public class VirtualBasket : MonoBehaviour
{
    [Serializable]
    private class BasketSection
    {
        public FruitType fruitType;
        public GameObject root;
        public GameObject icon;
        public List<GameObject> miniFruits = new List<GameObject>();
        public Renderer iconRenderer;
        public Collider iconCollider;
        public TextMesh countText;
        public TextMesh nameText;
        public Renderer trayRenderer;
    }

    [Header("References")]
    public Camera playerCamera;
    public Transform leftHandAnchor;

    [Header("Basket Pose")]
    public Vector3 basketLocalPosition = new Vector3(-0.24f, -0.03f, 0.28f);
    public Vector3 basketLocalEulerAngles = new Vector3(72f, 24f, -34f);
    public float basketScale = 0.74f;
    public bool autoFindReferences = true;

    [Header("Section Layout")]
    public float basketWidth = 1.7f;
    public float basketDepth = 0.72f;
    public float basketWallHeight = 0.24f;
    public float sectionIconScale = 0.19f;
    public float dimAlpha = 0.2f;

    [Header("Section Fruit Fill")]
    public float miniFruitScale = 0.075f;
    public float miniFruitHeight = 0.09f;
    public float miniFruitSpread = 0.1f;

    private readonly Dictionary<FruitType, BasketSection> sections = new Dictionary<FruitType, BasketSection>();
    private GameObject basketRoot;

    void Start()
    {
        ResolveReferences();
        CreateBasket();
        RefreshAllSections();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnFruitCollected += OnFruitChanged;
            GameManager.Instance.OnBirdFed += OnFruitChanged;
        }
    }

    void LateUpdate()
    {
        RefreshAttachment();
    }

    void ResolveReferences()
    {
        if (!autoFindReferences) return;

        if (playerCamera == null) playerCamera = Camera.main;

        if (leftHandAnchor == null)
        {
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player != null) leftHandAnchor = player.leftHandAnchor;
        }
    }

    Shader ResolveLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        return shader;
    }

    Material CreateMaterial(Color color, bool emissive = false)
    {
        Material material = new Material(ResolveLitShader());
        material.color = color;

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (emissive && material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", color * 0.4f);
            material.EnableKeyword("_EMISSION");
        }

        return material;
    }

    void CreateBasket()
    {
        basketRoot = new GameObject("VirtualBasket");

        if (leftHandAnchor == null && playerCamera != null)
        {
            basketRoot.transform.SetParent(playerCamera.transform, false);
            basketRoot.transform.localPosition = new Vector3(-0.35f, -0.25f, 0.5f);
            basketRoot.transform.localRotation = Quaternion.identity;
        }
        else
        {
            basketRoot.transform.SetParent(leftHandAnchor, false);
            basketRoot.transform.localPosition = basketLocalPosition;
            basketRoot.transform.localRotation = Quaternion.Euler(basketLocalEulerAngles);
        }

        basketRoot.transform.localScale = Vector3.one * basketScale;

        CreateBasketBody();
        CreateSections();
    }

    void RefreshAttachment()
    {
        if (basketRoot == null) return;

        Transform desiredAnchor = leftHandAnchor != null ? leftHandAnchor : playerCamera != null ? playerCamera.transform : null;

        if (desiredAnchor == null || basketRoot.transform.parent == desiredAnchor) return;

        basketRoot.transform.SetParent(desiredAnchor, false);
        basketRoot.transform.localScale = Vector3.one * basketScale;
        basketRoot.transform.localPosition = basketLocalPosition;
        basketRoot.transform.localRotation = Quaternion.Euler(basketLocalEulerAngles);
    }

    void CreateBasketBody()
    {
        Color basketColor = new Color(0.55f, 0.35f, 0.15f);
        Color basketDark = new Color(0.42f, 0.25f, 0.08f);

        CreatePart("Base", new Vector3(0f, 0f, 0f), new Vector3(basketWidth, 0.04f, basketDepth), basketColor);
        CreatePart("BackWall", new Vector3(0f, basketWallHeight * 0.5f, -basketDepth * 0.5f), new Vector3(basketWidth, basketWallHeight, 0.04f), basketDark);
        CreatePart("FrontWall", new Vector3(0f, basketWallHeight * 0.5f, basketDepth * 0.5f), new Vector3(basketWidth, basketWallHeight, 0.04f), basketDark);
        CreatePart("LeftWall", new Vector3(-basketWidth * 0.5f, basketWallHeight * 0.5f, 0f), new Vector3(0.04f, basketWallHeight, basketDepth), basketDark);
        CreatePart("RightWall", new Vector3(basketWidth * 0.5f, basketWallHeight * 0.5f, 0f), new Vector3(0.04f, basketWallHeight, basketDepth), basketDark);
        CreatePart("RearLip", new Vector3(0f, basketWallHeight + 0.02f, -basketDepth * 0.22f), new Vector3(basketWidth * 0.85f, 0.03f, 0.06f), basketDark);

        float sectionWidth = basketWidth / 5f;
        for (int i = 1; i < 5; i++)
        {
            float x = -basketWidth * 0.5f + sectionWidth * i;
            CreatePart("Divider_" + i, new Vector3(x, basketWallHeight * 0.4f, 0f), new Vector3(0.025f, basketWallHeight * 0.8f, basketDepth - 0.08f), basketDark);
        }
    }

    Renderer CreatePart(string name, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(basketRoot.transform, false);
        obj.transform.localPosition = localPosition;
        obj.transform.localScale = localScale;
        Destroy(obj.GetComponent<Collider>());

        Renderer renderer = obj.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);
        return renderer;
    }

    void CreateSections()
    {
        FruitType[] fruitTypes =
        {
            FruitType.Apple,
            FruitType.Pear,
            FruitType.Fig,
            FruitType.Grape,
            FruitType.Strawberry
        };

        float sectionWidth = basketWidth / 5f;

        for (int i = 0; i < fruitTypes.Length; i++)
        {
            FruitType fruitType = fruitTypes[i];
            BasketSection section = new BasketSection();
            section.fruitType = fruitType;
            section.root = new GameObject(fruitType + "_Section");
            section.root.transform.SetParent(basketRoot.transform, false);

            float x = -basketWidth * 0.5f + sectionWidth * (i + 0.5f);
            section.root.transform.localPosition = new Vector3(x, 0.02f, 0f);

            GameObject tray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tray.name = "Tray";
            tray.transform.SetParent(section.root.transform, false);
            tray.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            tray.transform.localScale = new Vector3(sectionWidth - 0.05f, 0.02f, basketDepth - 0.12f);
            Destroy(tray.GetComponent<Collider>());
            section.trayRenderer = tray.GetComponent<Renderer>();
            section.trayRenderer.material = CreateMaterial(GameManager.FruitColors[fruitType] * 0.45f);

            GameObject icon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            icon.name = fruitType + "_Icon";
            icon.transform.SetParent(section.root.transform, false);
            icon.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            icon.transform.localScale = Vector3.one * sectionIconScale;
            section.icon = icon;
            section.iconRenderer = icon.GetComponent<Renderer>();
            section.iconRenderer.material = CreateMaterial(GameManager.FruitColors[fruitType], true);
            section.iconCollider = icon.GetComponent<Collider>();
            FruitIconTag tag = section.icon.AddComponent<FruitIconTag>();
            tag.fruitType = fruitType;
            tag.iconRenderer = section.iconRenderer;
            tag.trayRenderer = section.trayRenderer;
            tag.defaultLocalScale = section.icon.transform.localScale;
            tag.highlightedLocalScale = section.icon.transform.localScale * 1.35f;
            tag.defaultTrayColor = section.trayRenderer.material.color;
            tag.highlightedTrayColor = Color.Lerp(tag.defaultTrayColor, Color.white, 0.35f);

            section.countText = CreateText(section.root.transform, "Count", new Vector3(0f, 0.26f, 0.09f), 34);
            section.nameText = CreateText(section.root.transform, GameManager.FruitNames[fruitType], new Vector3(0f, 0.18f, -0.14f), 20);

            sections[fruitType] = section;
        }
    }

    TextMesh CreateText(Transform parent, string value, Vector3 localPosition, int fontSize)
    {
        GameObject textObject = new GameObject("Text_" + value);
        textObject.transform.SetParent(parent, false);
        textObject.transform.localPosition = localPosition;
        textObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        textObject.transform.localScale = Vector3.one * 0.02f;

        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = value;
        textMesh.fontSize = fontSize;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.white;
        return textMesh;
    }

    void OnFruitChanged(FruitType type)
    {
        RefreshSection(type);
    }

    void RefreshAllSections()
    {
        foreach (FruitType fruitType in Enum.GetValues(typeof(FruitType)))
        {
            RefreshSection(fruitType);
        }
    }

    void RefreshSection(FruitType type)
    {
        if (!sections.TryGetValue(type, out BasketSection section)) return;

        int availableCount = 0;
        if (GameManager.Instance != null)
        {
            availableCount = Mathf.Max(0, GameManager.Instance.collectedFruits[type] - GameManager.Instance.fedFruits[type]);
        }

        section.countText.text = "x" + availableCount;
        section.nameText.color = GameManager.FruitColors[type];

        Color baseColor = GameManager.FruitColors[type];
        Color iconColor = new Color(baseColor.r, baseColor.g, baseColor.b, availableCount > 0 ? 1f : dimAlpha);

        if (section.iconRenderer != null)
        {
            section.iconRenderer.material.color = iconColor;
            if (section.iconRenderer.material.HasProperty("_BaseColor"))
            {
                section.iconRenderer.material.SetColor("_BaseColor", iconColor);
            }
            if (section.iconRenderer.material.HasProperty("_EmissionColor"))
            {
                section.iconRenderer.material.SetColor("_EmissionColor", baseColor * (availableCount > 0 ? 0.55f : 0.05f));
            }
        }

        if (section.iconCollider != null)
        {
            section.iconCollider.enabled = availableCount > 0;
        }

        EnsureMiniFruitCount(section, availableCount, baseColor);

        if (section.miniFruits != null)
        {
            for (int i = 0; i < section.miniFruits.Count; i++)
            {
                GameObject miniFruit = section.miniFruits[i];
                if (miniFruit == null) continue;

                bool active = i < availableCount;
                miniFruit.SetActive(active);

                if (!active) continue;

                Renderer miniRenderer = miniFruit.GetComponent<Renderer>();
                if (miniRenderer != null)
                {
                    miniRenderer.material.color = baseColor;
                    if (miniRenderer.material.HasProperty("_BaseColor"))
                    {
                        miniRenderer.material.SetColor("_BaseColor", baseColor);
                    }
                    if (miniRenderer.material.HasProperty("_EmissionColor"))
                    {
                        miniRenderer.material.SetColor("_EmissionColor", baseColor * 0.45f);
                    }
                }
            }
        }

        if (section.trayRenderer != null)
        {
            Color trayColor = Color.Lerp(new Color(0.2f, 0.16f, 0.12f), baseColor, availableCount > 0 ? 0.35f : 0.1f);
            section.trayRenderer.material.color = trayColor;
            if (section.trayRenderer.material.HasProperty("_BaseColor"))
            {
                section.trayRenderer.material.SetColor("_BaseColor", trayColor);
            }
        }
    }

    void EnsureMiniFruitCount(BasketSection section, int desiredCount, Color baseColor)
    {
        while (section.miniFruits.Count < desiredCount)
        {
            int miniIndex = section.miniFruits.Count;
            GameObject miniFruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            miniFruit.name = section.fruitType + "_MiniFruit_" + miniIndex;
            miniFruit.transform.SetParent(section.root.transform, false);
            miniFruit.transform.localPosition = GetMiniFruitLocalPosition(miniIndex);
            miniFruit.transform.localScale = Vector3.one * miniFruitScale;
            Destroy(miniFruit.GetComponent<Collider>());

            Renderer miniRenderer = miniFruit.GetComponent<Renderer>();
            miniRenderer.material = CreateMaterial(baseColor, true);
            section.miniFruits.Add(miniFruit);
        }

        for (int i = 0; i < section.miniFruits.Count; i++)
        {
            if (section.miniFruits[i] == null) continue;
            section.miniFruits[i].transform.localPosition = GetMiniFruitLocalPosition(i);
        }
    }

    Vector3 GetMiniFruitLocalPosition(int index)
    {
        int columns = 2;
        int rowsPerLayer = 2;
        int perLayer = columns * rowsPerLayer;
        int layer = index / perLayer;
        int inLayerIndex = index % perLayer;
        int row = inLayerIndex / columns;
        int column = inLayerIndex % columns;

        float x = column == 0 ? -miniFruitSpread * 0.55f : miniFruitSpread * 0.55f;
        float z = row == 0 ? -miniFruitSpread * 0.15f : miniFruitSpread * 0.28f;
        float y = miniFruitHeight + (layer * miniFruitScale * 0.8f);

        return new Vector3(x, y, z);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnFruitCollected -= OnFruitChanged;
            GameManager.Instance.OnBirdFed -= OnFruitChanged;
        }
    }
}

public class FruitIconTag : MonoBehaviour
{
    public FruitType fruitType;
    public Renderer iconRenderer;
    public Renderer trayRenderer;
    public Vector3 defaultLocalScale;
    public Vector3 highlightedLocalScale;
    public Color defaultTrayColor;
    public Color highlightedTrayColor;
}
