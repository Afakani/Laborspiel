using UnityEngine;
using UnityEngine.Rendering;

namespace PlanErfuellt
{
    /// <summary>Nebel, Umgebungslicht und Spiegelungen der Halle merken, für die Mine umstellen und danach zurückgeben (D263).</summary>
    public struct WeatherState
    {
        bool fog;
        Color fogColor, ambient;
        float density, reflections;
        FogMode mode;
        AmbientMode ambientMode;
        SphericalHarmonicsL2 probe;

        public static WeatherState Save() => new WeatherState
        {
            fog = RenderSettings.fog,
            fogColor = RenderSettings.fogColor,
            density = RenderSettings.fogDensity,
            mode = RenderSettings.fogMode,
            ambient = RenderSettings.ambientLight,
            ambientMode = RenderSettings.ambientMode,
            reflections = RenderSettings.reflectionIntensity,
            probe = RenderSettings.ambientProbe
        };

        public static void Apply(Color sky, float fogDensity, Color ambientLight)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientLight;
            var flat = new SphericalHarmonicsL2();
            flat.AddAmbientLight(ambientLight.linear);
            RenderSettings.ambientProbe = flat;
            // Sonst spiegelt sich die helle Halle in Eis und Fels
            RenderSettings.reflectionIntensity = 0f;
        }

        public void Restore()
        {
            RenderSettings.fog = fog;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = density;
            RenderSettings.fogMode = mode;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = reflections;
            RenderSettings.ambientProbe = probe;
        }
    }
}
