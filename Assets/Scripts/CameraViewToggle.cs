using UnityEngine;
public class CameraViewToggle : MonoBehaviour
{
    public static CameraViewToggle Instance { get; private set; }

    [Header("References")]
    public Camera playerCamera;
    public GameObject playerAvatar;
    public Transform thirdPersonPivot;

    [Header("Fallback Third Person Settings")]
    public Vector3 thirdPersonOffset = new Vector3(0f, 2f, -4f);

    [Header("Visibility")]
    public bool hideAvatarInFirstPerson = true;

    [Header("Third Person Anchors")]
    public Vector3 thirdPersonBasketAnchorLocalPosition = new Vector3(-0.52f, 0.82f, 0.2f);
    public Vector3 thirdPersonBasketAnchorLocalEulerAngles = new Vector3(0f, 0f, 0f);
    public Vector3 thirdPersonFruitAnchorLocalPosition = new Vector3(0.38f, 1.05f, 0.28f);
    public Vector3 thirdPersonFruitAnchorLocalEulerAngles = new Vector3(-12f, -18f, 24f);

    private bool isFirstPerson = true;
    private Transform rigRoot;
    private Vector3 rigOriginalLocalPos;
    private Quaternion rigOriginalLocalRot;
    private Shader fallbackAvatarShader;
    private Transform thirdPersonBasketAnchor;
    private Transform thirdPersonFruitAnchor;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return;

        OVRCameraRig rig = playerCamera.GetComponentInParent<OVRCameraRig>();
        if (rig != null) rigRoot = rig.transform;
        if (rigRoot == null) rigRoot = playerCamera.transform.parent;
        if (rigRoot == null) return;

        rigOriginalLocalPos = rigRoot.localPosition;
        rigOriginalLocalRot = rigRoot.localRotation;

        if (thirdPersonPivot == null && rigRoot.parent != null)
        {
            Transform foundPivot = rigRoot.parent.Find("ThirdPersonPivot");
            if (foundPivot != null) thirdPersonPivot = foundPivot;
        }

        if (playerAvatar == null && rigRoot.parent != null)
        {
            Transform avatarRoot = rigRoot.parent.Find("AvatarRoot");
            if (avatarRoot != null && avatarRoot.childCount > 0)
            {
                playerAvatar = avatarRoot.GetChild(0).gameObject;
            }
        }

        fallbackAvatarShader = Shader.Find("Universal Render Pipeline/Lit");
        if (fallbackAvatarShader == null) fallbackAvatarShader = Shader.Find("Standard");
        EnsureThirdPersonAnchors();
        PrepareAvatarMaterials();
        ApplyViewState();
    }

    void Update()
    {
        bool togglePressed = OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger);
        if (!togglePressed) togglePressed = Input.GetKeyDown(KeyCode.V);

        if (!togglePressed) return;

        isFirstPerson = !isFirstPerson;
        ApplyViewState();
        Debug.Log("[CameraViewToggle] Switched to " + (isFirstPerson ? "First Person" : "Third Person"));
    }

    void ApplyViewState()
    {
        if (rigRoot == null) return;

        if (isFirstPerson)
        {
            rigRoot.localPosition = rigOriginalLocalPos;
            rigRoot.localRotation = rigOriginalLocalRot;
            SetAvatarVisibility(!hideAvatarInFirstPerson);
        }
        else
        {
            if (thirdPersonPivot != null)
            {
                rigRoot.localPosition = thirdPersonPivot.localPosition;
                rigRoot.localRotation = thirdPersonPivot.localRotation;
            }
            else
            {
                rigRoot.localPosition = thirdPersonOffset;
                rigRoot.localRotation = Quaternion.identity;
            }

            SetAvatarVisibility(true);
        }
    }

    void SetAvatarVisibility(bool visible)
    {
        if (playerAvatar == null) return;

        Renderer[] renderers = playerAvatar.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            renderer.enabled = visible;
        }
    }

    void PrepareAvatarMaterials()
    {
        if (playerAvatar == null || fallbackAvatarShader == null) return;

        Renderer[] renderers = playerAvatar.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;

                string shaderName = material.shader != null ? material.shader.name : string.Empty;
                bool needsFallback = material.shader == null || !shaderName.Contains("Universal Render Pipeline");
                if (needsFallback && fallbackAvatarShader != null)
                {
                    Color color = material.HasProperty("_Color") ? material.color : Color.white;
                    Texture mainTexture = material.HasProperty("_BaseMap")
                        ? material.GetTexture("_BaseMap")
                        : (material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null);

                    material.shader = fallbackAvatarShader;
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                    if (material.HasProperty("_BaseMap") && mainTexture != null) material.SetTexture("_BaseMap", mainTexture);
                    material.color = color;
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.materials = materials;
            }
        }
    }

    void EnsureThirdPersonAnchors()
    {
        if (thirdPersonBasketAnchor == null)
        {
            Transform parentForBasketAnchor = playerAvatar != null
                ? playerAvatar.transform
                : (rigRoot != null && rigRoot.parent != null ? rigRoot.parent : transform);
            GameObject basketAnchorObject = new GameObject("ThirdPersonBasketAnchor");
            thirdPersonBasketAnchor = basketAnchorObject.transform;
            thirdPersonBasketAnchor.SetParent(parentForBasketAnchor, false);
        }

        if (thirdPersonFruitAnchor == null)
        {
            Transform parentForFruitAnchor = playerAvatar != null
                ? playerAvatar.transform
                : (rigRoot != null && rigRoot.parent != null ? rigRoot.parent : transform);
            GameObject fruitAnchorObject = new GameObject("ThirdPersonFruitAnchor");
            thirdPersonFruitAnchor = fruitAnchorObject.transform;
            thirdPersonFruitAnchor.SetParent(parentForFruitAnchor, false);
        }

        if (thirdPersonBasketAnchor != null)
        {
            thirdPersonBasketAnchor.localPosition = thirdPersonBasketAnchorLocalPosition;
            thirdPersonBasketAnchor.localRotation = Quaternion.Euler(thirdPersonBasketAnchorLocalEulerAngles);
        }

        if (thirdPersonFruitAnchor != null)
        {
            thirdPersonFruitAnchor.localPosition = thirdPersonFruitAnchorLocalPosition;
            thirdPersonFruitAnchor.localRotation = Quaternion.Euler(thirdPersonFruitAnchorLocalEulerAngles);
        }
    }

    public bool IsFirstPerson()
    {
        return isFirstPerson;
    }

    public Transform GetActiveBasketAnchor(Transform firstPersonAnchor)
    {
        EnsureThirdPersonAnchors();
        return isFirstPerson ? firstPersonAnchor : thirdPersonBasketAnchor;
    }

    public Transform GetActiveFruitAnchor(Transform firstPersonAnchor)
    {
        EnsureThirdPersonAnchors();
        return isFirstPerson ? firstPersonAnchor : thirdPersonFruitAnchor;
    }
}
