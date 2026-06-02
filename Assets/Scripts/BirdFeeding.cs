using UnityEngine;
using System.Collections;

public class BirdFeeding : MonoBehaviour
{
    private static readonly System.Collections.Generic.Dictionary<FruitType, GameObject> CachedFruitTemplates =
        new System.Collections.Generic.Dictionary<FruitType, GameObject>();

    [Header("Bird Settings")]
    public FruitType birdType;
    public bool useGazeSelection = false;

    [Header("References")]
    public FeedingZone myZone;
    public Transform handAnchor; // Player's right hand — set in Inspector

    [Header("Feeding Animation")]
    public float swoopSpeed = 12f;
    public float hoverTime = 1.0f;
    public float returnSpeed = 15f;
    public float fruitVisualScale = 0.14f;
    public Vector3 fruitLocalPosition = new Vector3(0.06f, -0.01f, 0.14f);
    public Vector3 fruitLocalEulerAngles = new Vector3(-20f, 0f, 0f);
    public Vector3 fallbackCameraLocalPosition = new Vector3(0.24f, -0.18f, 0.45f);

    public enum FeedState { Flying, WaitingForBird, Swooping, Feeding, Returning }
    [HideInInspector] public FeedState currentState = FeedState.Flying;

    private BirdFlight flight;
    private GameObject heldFruit; // The fruit shown on the player's hand
    private Vector3 swoopStartPos;
    private bool birdInZone = false;

    // ── Fruit prefab pool (simple primitive representation) ──
    void Start()
    {
        flight = GetComponent<BirdFlight>();
        EnsureFruitTemplateCached(birdType);
        ResolveHandAnchor();
    }

    void Update()
    {
        if (currentState == FeedState.Flying && myZone != null && myZone.playerInZone)
        {
            bool feedPressed = OVRInput.GetDown(OVRInput.RawButton.A);
            if (!feedPressed)
                feedPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);

            if (feedPressed)
            {
                TryStartFeeding();
            }
        }

        if (currentState == FeedState.WaitingForBird)
        {
            float distToZone = Vector3.Distance(transform.position, myZone.transform.position);
            float zoneRadius = 20f; // Zone sphere scale is 40 → radius = 20

            if (distToZone < zoneRadius)
            {
                // Bird entered the zone while we're waiting — start swooping!
                birdInZone = true;
                currentState = FeedState.Swooping;
                swoopStartPos = transform.position;

                // Pause waypoint flight
                if (flight != null) flight.PauseFlight();

                Debug.Log("[BirdFeeding] " + birdType + " bird entering zone — swooping to hand!");
            }
        }
    }

    void ResolveHandAnchor()
    {
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null && player.rightHandAnchor != null)
        {
            handAnchor = player.rightHandAnchor;
        }
    }

    Material CreateHeldFruitMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material mat = new Material(shader);
        Color fruitColor = GameManager.FruitColors[birdType];
        mat.color = fruitColor;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fruitColor);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", fruitColor * 0.5f);
            mat.EnableKeyword("_EMISSION");
        }

        return mat;
    }

    Material CreateAuxMaterial(Color color, float emission = 0.2f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", color * emission);
            mat.EnableKeyword("_EMISSION");
        }
        return mat;
    }

    GameObject CreateFruitPart(string partName, PrimitiveType primitiveType, Transform parent, Vector3 localPosition, Vector3 localScale, Vector3 localEulerAngles, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.transform.localRotation = Quaternion.Euler(localEulerAngles);

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null && material != null)
        {
            renderer.material = material;
        }

        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    void StripRuntimeComponents(GameObject root)
    {
        Fruit[] fruitScripts = root.GetComponentsInChildren<Fruit>(true);
        foreach (Fruit fruitScript in fruitScripts)
        {
            Destroy(fruitScript);
        }

        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders)
        {
            Destroy(collider);
        }

        Rigidbody[] rigidbodies = root.GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody body in rigidbodies)
        {
            Destroy(body);
        }
    }

    void NormalizeVisualToUnitBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        float maxDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (maxDimension <= 0.0001f) return;

        Vector3 boundsCenterWorld = bounds.center;
        root.transform.position -= boundsCenterWorld;
        float scaleFactor = 1f / maxDimension;
        root.transform.localScale *= scaleFactor;
    }

    void EnsureFruitTemplateCached(FruitType type)
    {
        if (CachedFruitTemplates.ContainsKey(type) && CachedFruitTemplates[type] != null) return;

        Fruit[] allFruits = FindObjectsOfType<Fruit>(true);
        foreach (Fruit fruit in allFruits)
        {
            if (fruit == null || fruit.fruitType != type || !fruit.gameObject.activeInHierarchy) continue;

            GameObject holder = new GameObject(type + "_HeldFruitTemplate");
            GameObject visualClone = Instantiate(fruit.gameObject);
            visualClone.name = type + "_VisualTemplate";
            visualClone.transform.SetParent(holder.transform, false);
            visualClone.transform.localPosition = Vector3.zero;
            visualClone.transform.localRotation = Quaternion.identity;
            visualClone.SetActive(true);

            StripRuntimeComponents(visualClone);
            NormalizeVisualToUnitBounds(visualClone);
            holder.SetActive(false);
            CachedFruitTemplates[type] = holder;
            return;
        }
    }

    GameObject CreateFallbackHeldFruitVisual()
    {
        GameObject root = new GameObject("HeldFruit_" + birdType);
        Material fruitMaterial = CreateHeldFruitMaterial();
        Material stemMaterial = CreateAuxMaterial(new Color(0.4f, 0.24f, 0.08f), 0.05f);
        Material leafMaterial = CreateAuxMaterial(new Color(0.2f, 0.7f, 0.18f), 0.12f);

        switch (birdType)
        {
            case FruitType.Apple:
                CreateFruitPart("AppleBody", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0f), new Vector3(1f, 0.95f, 1f), Vector3.zero, fruitMaterial);
                CreateFruitPart("AppleStem", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.08f, 0.18f, 0.08f), Vector3.zero, stemMaterial);
                CreateFruitPart("AppleLeaf", PrimitiveType.Cube, root.transform, new Vector3(0.16f, 0.5f, 0f), new Vector3(0.24f, 0.04f, 0.12f), new Vector3(15f, 0f, 32f), leafMaterial);
                break;

            case FruitType.Pear:
                CreateFruitPart("PearBottom", PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1f, 1.08f, 1f), Vector3.zero, fruitMaterial);
                CreateFruitPart("PearTop", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.7f, 0.62f), Vector3.zero, fruitMaterial);
                CreateFruitPart("PearStem", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.82f, 0f), new Vector3(0.06f, 0.18f, 0.06f), new Vector3(8f, 0f, 18f), stemMaterial);
                break;

            case FruitType.Fig:
                CreateFruitPart("FigBody", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0f), new Vector3(0.95f, 1.15f, 0.95f), Vector3.zero, fruitMaterial);
                CreateFruitPart("FigTip", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.28f, 0.34f, 0.28f), Vector3.zero, stemMaterial);
                break;

            case FruitType.Grape:
                Vector3[] grapeOffsets =
                {
                    new Vector3(0f, 0.3f, 0f),
                    new Vector3(-0.2f, 0.1f, 0f),
                    new Vector3(0.2f, 0.1f, 0f),
                    new Vector3(0f, -0.1f, 0.12f),
                    new Vector3(-0.15f, -0.28f, -0.08f),
                    new Vector3(0.15f, -0.28f, -0.08f)
                };
                for (int i = 0; i < grapeOffsets.Length; i++)
                {
                    CreateFruitPart("Grape_" + i, PrimitiveType.Sphere, root.transform, grapeOffsets[i], Vector3.one * 0.42f, Vector3.zero, fruitMaterial);
                }
                CreateFruitPart("GrapeStem", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.05f, 0.16f, 0.05f), Vector3.zero, stemMaterial);
                CreateFruitPart("GrapeLeaf", PrimitiveType.Cube, root.transform, new Vector3(0.18f, 0.72f, 0f), new Vector3(0.22f, 0.04f, 0.14f), new Vector3(10f, 0f, 24f), leafMaterial);
                break;

            case FruitType.Strawberry:
                CreateFruitPart("BerryBody", PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.9f, 1.15f, 0.9f), Vector3.zero, fruitMaterial);
                CreateFruitPart("BerryTip", PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.58f, 0f), new Vector3(0.38f, 0.48f, 0.38f), Vector3.zero, fruitMaterial);
                CreateFruitPart("BerryLeafA", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.5f, 0.16f), new Vector3(0.26f, 0.04f, 0.14f), new Vector3(-8f, 0f, 0f), leafMaterial);
                CreateFruitPart("BerryLeafB", PrimitiveType.Cube, root.transform, new Vector3(-0.14f, 0.5f, -0.06f), new Vector3(0.24f, 0.04f, 0.12f), new Vector3(-8f, 36f, 0f), leafMaterial);
                CreateFruitPart("BerryLeafC", PrimitiveType.Cube, root.transform, new Vector3(0.14f, 0.5f, -0.06f), new Vector3(0.24f, 0.04f, 0.12f), new Vector3(-8f, -36f, 0f), leafMaterial);
                break;
        }

        return root;
    }

    GameObject CreateHeldFruitVisual()
    {
        EnsureFruitTemplateCached(birdType);
        if (CachedFruitTemplates.TryGetValue(birdType, out GameObject template) && template != null)
        {
            GameObject instance = Instantiate(template);
            instance.name = "HeldFruit_" + birdType;
            instance.SetActive(true);
            return instance;
        }

        return CreateFallbackHeldFruitVisual();
    }

    public bool TryStartFeeding()
    {
        if (currentState != FeedState.Flying || myZone == null || !myZone.playerInZone) return false;
        if (!myZone.TryFeed()) return false;

        StartFeeding();
        return true;
    }

    void StartFeeding()
    {
        if (currentState != FeedState.Flying) return;

        currentState = FeedState.WaitingForBird;

        // Spawn a fruit on the player's hand
        SpawnFruitOnHand();

        Debug.Log("[BirdFeeding] Fruit placed on hand, waiting for " + birdType + " bird to enter zone...");
    }

    void SpawnFruitOnHand()
    {
        if (heldFruit != null)
        {
            Destroy(heldFruit);
            heldFruit = null;
        }

        ResolveHandAnchor();

        heldFruit = CreateHeldFruitVisual();
        heldFruit.transform.localScale = Vector3.one * fruitVisualScale;

        if (handAnchor == null)
        {
            // Fallback: find the camera and place it in front
            Camera cam = Camera.main;
            if (cam != null)
            {
                // Position slightly below and in front of camera (simulating right hand)
                heldFruit.transform.SetParent(cam.transform);
                heldFruit.transform.localPosition = fallbackCameraLocalPosition;
                heldFruit.transform.localRotation = Quaternion.Euler(fruitLocalEulerAngles);
            }
        }
        else
        {
            heldFruit.transform.SetParent(handAnchor);
            heldFruit.transform.localPosition = fruitLocalPosition;
            heldFruit.transform.localRotation = Quaternion.Euler(fruitLocalEulerAngles);
        }
    }

    void LateUpdate()
    {
        if (currentState == FeedState.Swooping && heldFruit != null)
        {
            // Fly bird toward the held fruit
            Vector3 targetPos = heldFruit.transform.position;
            Vector3 dir = (targetPos - transform.position).normalized;
            transform.position += dir * swoopSpeed * Time.deltaTime;

            // Face the fruit
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * Time.deltaTime);

            // Check if close enough to "eat" the fruit
            if (Vector3.Distance(transform.position, targetPos) < 0.8f)
            {
                StartCoroutine(FeedAndReturn());
            }
        }
    }

    IEnumerator FeedAndReturn()
    {
        currentState = FeedState.Feeding;

        if (heldFruit != null)
        {
            Destroy(heldFruit);
            heldFruit = null;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.FeedBird(birdType);

        Debug.Log("[BirdFeeding] " + birdType + " bird ate the fruit!");

        yield return new WaitForSeconds(hoverTime);

        currentState = FeedState.Returning;

        if (flight != null && flight.waypoints != null && flight.waypoints.Length > 0)
        {
            // Find nearest waypoint
            int nearestWP = 0;
            float nearestDist = float.MaxValue;
            for (int i = 0; i < flight.waypoints.Length; i++)
            {
                float d = Vector3.Distance(transform.position, flight.waypoints[i]);
                if (d < nearestDist) { nearestDist = d; nearestWP = i; }
            }

            // Fly back to nearest waypoint
            Vector3 returnTarget = flight.waypoints[nearestWP];
            while (Vector3.Distance(transform.position, returnTarget) > 1f)
            {
                Vector3 dir = (returnTarget - transform.position).normalized;
                transform.position += dir * returnSpeed * Time.deltaTime;
                if (dir != Vector3.zero)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * Time.deltaTime);
                yield return null;
            }

            // Resume normal flight from this waypoint
            flight.SetCurrentWaypoint(nearestWP);
            flight.ResumeFlight();
        }

        currentState = FeedState.Flying;
        Debug.Log("[BirdFeeding] " + birdType + " bird resumed flight path");
    }
}
