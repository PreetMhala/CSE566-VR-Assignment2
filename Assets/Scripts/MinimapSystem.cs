using UnityEngine;

public class MinimapSystem : MonoBehaviour
{
    public static MinimapSystem Instance { get; private set; }

    [Header("References")]
    public Camera playerCamera;

    [Header("Settings")]
    public float mapHeight = 200f;
    public float orthoSize = 50f;
    public float mapSize = 0.45f;
    public Vector3 mapOffset = new Vector3(0.28f, -0.14f, 0.78f);

    private bool isVisible = false;
    private Camera minimapCamera;
    private RenderTexture minimapRT;
    private GameObject minimapQuad;
    private GameObject playerIcon;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        CreateCamera();
        CreateDisplay();
        CreatePlayerIcon();
        minimapQuad.SetActive(false);
    }

    void CreateCamera()
    {
        GameObject camObj = new GameObject("MinimapCamera");
        minimapCamera = camObj.AddComponent<Camera>();
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = orthoSize;
        minimapCamera.transform.position = new Vector3(0, mapHeight, 0);
        minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = new Color(0.05f, 0.08f, 0.12f, 1f);
        minimapCamera.depth = -10;
        minimapCamera.targetDisplay = 7;

        minimapRT = new RenderTexture(512, 512, 16);
        minimapRT.filterMode = FilterMode.Bilinear;
        minimapCamera.targetTexture = minimapRT;
    }

    void CreateDisplay()
    {
        minimapQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        minimapQuad.name = "MinimapDisplay";
        Destroy(minimapQuad.GetComponent<Collider>());

        MeshRenderer mr = minimapQuad.GetComponent<MeshRenderer>();
        Material mat = new Material(Shader.Find("Unlit/Texture"));
        mat.mainTexture = minimapRT;
        mr.material = mat;

        minimapQuad.transform.SetParent(playerCamera.transform, false);
        minimapQuad.transform.localScale = new Vector3(mapSize, mapSize, 1f);
        minimapQuad.transform.localPosition = mapOffset;
    }

    void CreatePlayerIcon()
    {
        playerIcon = new GameObject("MinimapPlayerIcon");
        playerIcon.transform.SetParent(minimapCamera.transform, false);

        TextMesh tm = playerIcon.AddComponent<TextMesh>();
        tm.text = "▼";
        tm.color = Color.yellow;
        tm.characterSize = 1f;
        tm.fontSize = 120;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        
        playerIcon.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        playerIcon.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        playerIcon.transform.localPosition = new Vector3(0, 0, 10f);
    }

    void Update()
    {
        // Toggle Map
        bool toggleMinimap = OVRInput.GetDown(OVRInput.RawButton.X);
        if (!toggleMinimap) toggleMinimap = Input.GetKeyDown(KeyCode.M);

        if (toggleMinimap)
        {
            isVisible = !isVisible;
            minimapQuad.SetActive(isVisible);
            minimapCamera.enabled = isVisible;
        }

        // Update Position
        if (isVisible && playerCamera != null)
        {
            Transform playerRoot = playerCamera.transform;
            PlayerController pc = playerCamera.GetComponentInParent<PlayerController>();
            if (pc != null) playerRoot = pc.transform;

            minimapCamera.transform.position = new Vector3(playerRoot.position.x, mapHeight, playerRoot.position.z);
            
            float yaw = playerRoot.eulerAngles.y;
            // Base Y=180 to face camera. Z is inverted because the camera looks down.
            // To make the downward-pointing ▼ act as a forward-facing arrow, we add 180 to Z.
            playerIcon.transform.localRotation = Quaternion.Euler(0, 180f, -yaw + 180f);
            playerIcon.transform.localPosition = new Vector3(0, 0, 10f); // Always strictly center of the moving camera
        }
    }
}
