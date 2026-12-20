using UnityEngine;
using UnityEngine.Rendering;

// Ending: the frozen neon night turns into a bright dawn as the Core is
// rebuilt — sun, sky, ambient, fog and a warm post-FX volume blend over time
public class DawnTransition : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField] private Volume dawnVolume;
    [SerializeField] private Material dawnSky;
    [Tooltip("Blend time, s")]
    [SerializeField] private float duration = 6f;
    [SerializeField] private Color sunColor = new(1f, 0.85f, 0.65f);
    [SerializeField] private float sunIntensity = 1.6f;
    [SerializeField] private Vector3 sunEuler = new(18f, -30f, 0f);
    [SerializeField] private Color ambientSky = new(0.85f, 0.7f, 0.6f);
    [SerializeField] private Color ambientEquator = new(0.6f, 0.5f, 0.5f);
    [SerializeField] private Color ambientGround = new(0.25f, 0.2f, 0.2f);
    [SerializeField] private Color fogColor = new(0.95f, 0.7f, 0.55f);

    private float t = -1f;
    private Color sunColor0, sky0, eq0, ground0, fog0;
    private float sunIntensity0;
    private Quaternion sunRot0;
    private Material night;

    public void Begin()
    {
        if (t >= 0f) return;
        t = 0f;
        sunColor0 = sun.color;
        sunIntensity0 = sun.intensity;
        sunRot0 = sun.transform.rotation;
        sky0 = RenderSettings.ambientSkyColor;
        eq0 = RenderSettings.ambientEquatorColor;
        ground0 = RenderSettings.ambientGroundColor;
        fog0 = RenderSettings.fogColor;
        night = RenderSettings.skybox;
    }

    // Straight to the dawn (continuing a finished story)
    public void Complete()
    {
        Begin();
        t = 1f;
    }

    void Update()
    {
        if (t < 0f || t > 1f) return;
        t += Time.unscaledDeltaTime / duration;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        sun.color = Color.Lerp(sunColor0, sunColor, k);
        sun.intensity = Mathf.Lerp(sunIntensity0, sunIntensity, k);
        sun.transform.rotation = Quaternion.Slerp(sunRot0, Quaternion.Euler(sunEuler), k);
        RenderSettings.ambientSkyColor = Color.Lerp(sky0, ambientSky, k);
        RenderSettings.ambientEquatorColor = Color.Lerp(eq0, ambientEquator, k);
        RenderSettings.ambientGroundColor = Color.Lerp(ground0, ambientGround, k);
        RenderSettings.fogColor = Color.Lerp(fog0, fogColor, k);
        if (dawnVolume != null) dawnVolume.weight = k;
        if (k > 0.5f && dawnSky != null && RenderSettings.skybox == night)
        {
            RenderSettings.skybox = dawnSky;
            DynamicGI.UpdateEnvironment();
        }
    }
}
