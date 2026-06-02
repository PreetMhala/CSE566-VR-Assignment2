using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("Cycle Settings")]
    public float dayDuration = 30f;
    public float nightDuration = 30f;

    [Header("Sun")]
    public Light sunLight;

    [Header("Night Lights")]
    public Light moonLight;
    public Light interiorLight;
    public Light spotLight1;
    public Light spotLight2;
    public Light burnerLight;

    [Header("Moon Object")]
    public GameObject moonObject;

    private float timer = 0f;
    private bool isDay = true;

    void Start()
    {
        SetDayMode();
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (isDay)
        {
            // Sun now rotates perfectly from horizon (0) to opposite horizon (180)
            float sunAngle = Mathf.Lerp(0f, 180f, timer / dayDuration);
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);

            // Gradually change ambient as sun moves
            float ambientFactor = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            RenderSettings.ambientIntensity = Mathf.Clamp(ambientFactor, 0.1f, 1f);

            if (timer >= dayDuration)
            {
                timer = 0f;
                isDay = false;
                SetNightMode();
            }
        }
        else
        {
            //  Keep rotating the sun UNDER the ground during the night (180 to 360 degrees)
            // This pulls the visual sun disk out of the sky so only the moon is left!
            float sunAngle = Mathf.Lerp(180f, 360f, timer / nightDuration);
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);

            if (timer >= nightDuration)
            {
                timer = 0f;
                isDay = true;
                SetDayMode();
            }
        }
    }

    void SetDayMode()
    {
        // Sun on - start from east
        sunLight.enabled = true;
        sunLight.transform.rotation = Quaternion.Euler(10f, -30f, 0f);
        sunLight.shadows = LightShadows.Soft;

        // Night lights off
        if (moonLight != null) moonLight.enabled = false;
        if (interiorLight != null) interiorLight.enabled = false;
        if (spotLight1 != null) spotLight1.enabled = false;
        if (spotLight2 != null) spotLight2.enabled = false;
        if (burnerLight != null) burnerLight.enabled = false;

        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 1f;
    }

    void SetNightMode()
    {
        // Sun off
        sunLight.enabled = false;

        // Night lights on
        if (moonLight != null) moonLight.enabled = true;
        if (interiorLight != null) interiorLight.enabled = true;
        if (spotLight1 != null) spotLight1.enabled = true;
        if (spotLight2 != null) spotLight2.enabled = true;
        if (burnerLight != null) burnerLight.enabled = true;

        // Dark ambient for night
        RenderSettings.ambientIntensity = 0.1f;
        RenderSettings.reflectionIntensity = 0.3f;
    }

    public bool IsDaytime()
    {
        return isDay;
    }
}
