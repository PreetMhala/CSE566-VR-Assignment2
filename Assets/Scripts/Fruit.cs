using UnityEngine;

public class Fruit : MonoBehaviour
{
    [Header("Fruit Settings")]
    public FruitType fruitType;

    [Header("Visual Feedback")]
    public float pulseSpeed = 2f;
    public float pulseAmount = 0.08f;

    private Vector3 originalScale;
    private bool isHighlighted = false;
    private Renderer rend;
    private Color originalColor;
    private bool collected = false;

    void Start()
    {
        originalScale = transform.localScale;
        rend = GetComponent<Renderer>();
        if (rend != null)
            originalColor = rend.material.color;

        // Ensure we have a collider for raycasting
        if (GetComponent<Collider>() == null)
        {
            SphereCollider sc = gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = false;
        }
    }

    void Update()
    {
        if (collected) return;

        // Gentle floating pulse when highlighted (being gazed at)
        if (isHighlighted)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            transform.localScale = originalScale * pulse;
        }
    }

    /// <summary>Called by GazeSystem when the player is gazing at this fruit.</summary>
    public void SetHighlighted(bool state)
    {
        if (collected) return;
        isHighlighted = state;

        if (rend != null)
        {
            if (state)
            {
                // Brighten the fruit when gazed at
                rend.material.color = originalColor + new Color(0.3f, 0.3f, 0.3f, 0f);
                rend.material.SetColor("_EmissionColor", originalColor * 0.4f);
                rend.material.EnableKeyword("_EMISSION");
            }
            else
            {
                rend.material.color = originalColor;
                rend.material.SetColor("_EmissionColor", Color.black);
                transform.localScale = originalScale;
            }
        }
    }

    /// <summary>Collect this fruit. Called when gaze + button press is confirmed.</summary>
    public void Collect()
    {
        if (collected) return;
        collected = true;

        // Notify the GameManager
        if (GameManager.Instance != null)
            GameManager.Instance.CollectFruit(fruitType);

        // Quick collect animation: shrink and disappear
        StartCoroutine(CollectAnimation());
    }

    System.Collections.IEnumerator CollectAnimation()
    {
        float duration = 0.3f;
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + Vector3.up * 0.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            transform.position = Vector3.Lerp(startPos, targetPos, t);

            // Fade out
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = 1f - t;
                rend.material.color = c;
            }
            yield return null;
        }

        gameObject.SetActive(false);
    }
}
