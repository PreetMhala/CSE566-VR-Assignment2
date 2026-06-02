using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class BalloonMapSystem : MonoBehaviour
{
    public static BalloonMapSystem Instance { get; private set; }

    [Header("References")]
    public Camera playerCamera;
    
    [Header("Map Settings")]
    public float orthoSize = 150f;
    public float mapHeight = 200f;
    public float landingOffset = 35f; // Ensures landing is fully outside the 40-unit wide feeding zone
    public float mapPadding = 15f;

    private Camera mapCamera;
    private RenderTexture mapRT;
    private GameObject mapCanvasObj;
    private GameObject mapDisplayQuad;

    // Table UI
    private GameObject tableCanvasObj;
    private Text[] rowTexts;
    private Image highlightImage;
    public bool IsActive { get; private set; } = false;
    private RectTransform cursorRT;
    private RectTransform playerLocationRT;
    private float cursorSpeed = 300f; // Canvas units per second
    private float mapUiSize = 800f;   // Size of the RawImage
    private Vector3 mapWorldCenter = Vector3.zero;
    private float mapWorldHalfExtent = 150f;


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null)
            {
                var rig = FindObjectOfType<OVRCameraRig>();
                if (rig != null) playerCamera = rig.centerEyeAnchor.GetComponent<Camera>();
                if (playerCamera == null) playerCamera = FindObjectOfType<Camera>();
            }
        }
        
        if (playerCamera == null)
        {
            Debug.LogError("[BalloonMapSystem] CRITICAL ERROR: Could not find any player camera to attach UI to!");
            return;
        }

        CreateCamera();
        CreateUI();
        HideMap();
    }

    void ConfigureWorldBounds()
    {
        Terrain[] terrains = FindObjectsOfType<Terrain>();
        if (terrains != null && terrains.Length > 0)
        {
            Bounds combinedBounds = terrains[0].terrainData != null
                ? new Bounds(terrains[0].GetPosition() + terrains[0].terrainData.size * 0.5f, terrains[0].terrainData.size)
                : new Bounds(terrains[0].transform.position, Vector3.zero);

            foreach (Terrain terrain in terrains)
            {
                if (terrain == null || terrain.terrainData == null) continue;

                Bounds terrainBounds = new Bounds(
                    terrain.GetPosition() + terrain.terrainData.size * 0.5f,
                    terrain.terrainData.size);
                combinedBounds.Encapsulate(terrainBounds);
            }

            mapWorldCenter = combinedBounds.center;
            mapWorldHalfExtent = Mathf.Max(combinedBounds.extents.x, combinedBounds.extents.z) + mapPadding;
            orthoSize = mapWorldHalfExtent;

            Debug.Log("[BalloonMapSystem] World bounds fitted to terrain. Center: " + mapWorldCenter + " HalfExtent: " + mapWorldHalfExtent);
            return;
        }

        mapWorldCenter = Vector3.zero;
        mapWorldHalfExtent = orthoSize;
        Debug.LogWarning("[BalloonMapSystem] No terrain found. Falling back to inspector ortho size.");
    }

    Vector2 WorldToMapCanvasPosition(Vector3 worldPosition)
    {
        float normX = (worldPosition.x - mapWorldCenter.x) / mapWorldHalfExtent;
        float normY = (worldPosition.z - mapWorldCenter.z) / mapWorldHalfExtent;

        float maxExtents = mapUiSize * 0.5f;
        return new Vector2(
            Mathf.Clamp(normX * maxExtents, -maxExtents, maxExtents),
            Mathf.Clamp(normY * maxExtents, -maxExtents, maxExtents));
    }

    Vector3 MapCanvasToWorldPosition(Vector2 canvasPosition)
    {
        float normX = canvasPosition.x / (mapUiSize * 0.5f);
        float normY = canvasPosition.y / (mapUiSize * 0.5f);

        return new Vector3(
            mapWorldCenter.x + (normX * mapWorldHalfExtent),
            0f,
            mapWorldCenter.z + (normY * mapWorldHalfExtent));
    }

    void CreateCamera()
    {
        ConfigureWorldBounds();

        GameObject camObj = new GameObject("BalloonMapCamera");
        mapCamera = camObj.AddComponent<Camera>();
        mapCamera.orthographic = true;
        mapCamera.orthographicSize = mapWorldHalfExtent;
        mapCamera.transform.position = new Vector3(mapWorldCenter.x, mapHeight, mapWorldCenter.z);
        mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.1f, 0.1f, 0.15f, 1f);
        mapCamera.cullingMask = ~(1 << 5); // Ignore UI
        mapCamera.targetDisplay = 6;
        mapCamera.enabled = false;

        mapRT = new RenderTexture(1024, 1024, 16);
        mapCamera.targetTexture = mapRT;
    }

    void CreateUI()
    {
        // Main Canvas hovering in front of player
        mapCanvasObj = new GameObject("BalloonMapCanvas");
        // Inherit Default layer so the VR Camera (which we know renders Default layer) doesn't cull it
        Canvas canvas = mapCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        mapCanvasObj.AddComponent<GraphicRaycaster>();
        
        // This will be parented to the player camera so it stays in front
        mapCanvasObj.transform.SetParent(playerCamera.transform, false);
        // Position it closer (0.4f) so it doesn't clip into the balloon basket walls
        mapCanvasObj.transform.localPosition = new Vector3(0, 0, 0.4f);
        // Ensure it's facing the camera directly
        mapCanvasObj.transform.localRotation = Quaternion.identity;
        // Scale it down slightly since it's closer
        mapCanvasObj.transform.localScale = new Vector3(0.0005f, 0.0005f, 0.0005f);
        mapCanvasObj.AddComponent<CanvasScaler>();

        // Map Quad
        GameObject rawImgObj = new GameObject("MapDisplay");
        rawImgObj.transform.SetParent(mapCanvasObj.transform, false);
        RawImage rawImg = rawImgObj.AddComponent<RawImage>();
        rawImg.texture = mapRT;
        RectTransform rt = rawImg.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(mapUiSize, mapUiSize);

        GameObject cursorObj = new GameObject("MapCursor");
        cursorObj.transform.SetParent(rawImgObj.transform, false); // Child of Map graphic to inherit position
        Image cursorImg = cursorObj.AddComponent<Image>();
        cursorImg.color = Color.red; // High visibility red
        cursorRT = cursorObj.GetComponent<RectTransform>();
        cursorRT.sizeDelta = new Vector2(25, 25);
        cursorRT.anchoredPosition = Vector2.zero; // Start at center

        GameObject locObj = new GameObject("PlayerMarker");
        locObj.transform.SetParent(rawImgObj.transform, false);
        Text locTxt = locObj.AddComponent<Text>();
        locTxt.text = "▼";
        locTxt.color = Color.yellow;
        locTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        locTxt.fontSize = 24;
        locTxt.alignment = TextAnchor.MiddleCenter;
        playerLocationRT = locObj.GetComponent<RectTransform>();
        playerLocationRT.sizeDelta = new Vector2(40, 40);
        playerLocationRT.anchoredPosition = Vector2.zero;
    }

    public void ShowMap(bool show)
    {
        Debug.Log("[BalloonMapSystem] ShowMap() called with: " + show + " | mapCanvasObj is null? " + (mapCanvasObj == null));
        
        IsActive = show;
        if (mapCanvasObj) mapCanvasObj.SetActive(show);
        if (mapCamera) mapCamera.enabled = show;

        if (show)
        {
            Transform pRoot = playerCamera.transform.root;
            if (cursorRT != null)
            {
                cursorRT.anchoredPosition = WorldToMapCanvasPosition(pRoot.position);
            }

            if (mapCamera != null)
            {
                mapCamera.orthographicSize = mapWorldHalfExtent;
                mapCamera.transform.position = new Vector3(mapWorldCenter.x, mapHeight, mapWorldCenter.z);
            }

            Debug.Log("[BalloonMapSystem] Map shown with fixed center at XZ: " + mapWorldCenter.x + ", " + mapWorldCenter.z);
        }
    }

    public void HideMap()
    {
        Debug.Log("[BalloonMapSystem] HideMap() called.");
        IsActive = false;
        if (mapCanvasObj) mapCanvasObj.SetActive(false);
        if (mapCamera) mapCamera.enabled = false;
    }

    void Update()
    {
        if (!IsActive) return;

        if (playerLocationRT != null && playerCamera != null)
        {
            Transform pRoot = playerCamera.transform.root; // Will naturally be the balloon if inside it
            playerLocationRT.anchoredPosition = WorldToMapCanvasPosition(pRoot.position);
            
            float yaw = pRoot.eulerAngles.y;
            playerLocationRT.localRotation = Quaternion.Euler(0, 0, 180f - yaw);
        }

        Vector2 input = OVRInput.Get(OVRInput.RawAxis2D.LThumbstick);
        
        if (input == Vector2.zero)
        {
            input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        }

        if (input != Vector2.zero && cursorRT != null)
        {
            cursorRT.anchoredPosition += input * cursorSpeed * Time.deltaTime;
            float maxExtents = (mapUiSize / 2f) - (cursorRT.sizeDelta.x / 2f);
            float cx = Mathf.Clamp(cursorRT.anchoredPosition.x, -maxExtents, maxExtents);
            float cy = Mathf.Clamp(cursorRT.anchoredPosition.y, -maxExtents, maxExtents);
            cursorRT.anchoredPosition = new Vector2(cx, cy);
        }

        bool confirm = OVRInput.GetDown(OVRInput.RawButton.A);
        if (!confirm) confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);

        if (confirm && cursorRT != null)
        {
            Vector3 targetWorld = MapCanvasToWorldPosition(cursorRT.anchoredPosition);
            float targetWorldX = targetWorld.x;
            float targetWorldZ = targetWorld.z;

            Debug.Log("[BalloonMapSystem] Selection confirmed via Cursor. Flying to: X:" + targetWorldX + " Z:" + targetWorldZ);
            
            GazeSystem gazeSystem = FindObjectOfType<GazeSystem>();
            if (gazeSystem != null)
            {
                gazeSystem.StartTeleport(targetWorldX, targetWorldZ);
            }
            
            HideMap();
        }
    }
}
