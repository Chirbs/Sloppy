using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrchardShift
{
    /// <summary>
    /// Dynamic environment director for the photo-reference farm.
    ///
    /// Time is continuous: the clock ([N] toggles flow, [O] changes speed,
    /// ,/. scrub) drives the sun/moon through keyframed dawn, day, dusk and
    /// night skies. Weather ([B] cycles Auto/Clear/Mist/Overcast/Rain/Storm/
    /// AfterRain) blends cloud cover, rain, mist banks, wind, wet soil and
    /// lightning over time. The six reference lighting presets plus Night
    /// ([T]) are bookmarks in that same flowing system: selecting one glides
    /// the clock to its hour, sets its weather and eases the colour grade —
    /// nothing snaps. [V] cycles camera filters and [H] the agrotech overlay.
    /// Settings persist in PlayerPrefs.
    /// </summary>
    public sealed class AtmosphereSystem : MonoBehaviour
    {
        public enum Preset
        {
            GoldenHour = 0,
            MorningFog = 1,
            Midday = 2,
            Overcast = 3,
            Dusk = 4,
            AfterRain = 5,
            Night = 6
        }

        public enum Filter
        {
            Normal = 0,
            Bodycam = 1,
            Vintage = 2,
            ArTint = 3
        }

        public enum Weather
        {
            Clear = 0,
            Mist = 1,
            Overcast = 2,
            Rain = 3,
            Storm = 4,
            AfterRain = 5
        }

        private sealed class PresetData
        {
            public string Name;
            public float Hour;
            public int Weather;
            public Color SunTint;
            public Color FogTint;
            public Color AmbientTint;
            public Color SkyTint;
            public float Exposure;
            public float Contrast;
            public float Saturation;
            public float BloomIntensity;
            public float BloomThreshold;
            public float Vignette;
            public float Grain;
            public float WindBias;
            public float WetBias;
            public bool Headlights;

            public PresetData Clone() => new PresetData
            {
                Name = Name, Hour = Hour, Weather = Weather, SunTint = SunTint, FogTint = FogTint,
                AmbientTint = AmbientTint, SkyTint = SkyTint, Exposure = Exposure, Contrast = Contrast,
                Saturation = Saturation, BloomIntensity = BloomIntensity, BloomThreshold = BloomThreshold,
                Vignette = Vignette, Grain = Grain, WindBias = WindBias, WetBias = WetBias, Headlights = Headlights
            };

            public void LerpTo(PresetData target, float t)
            {
                Name = target.Name;
                SunTint = Color.Lerp(SunTint, target.SunTint, t);
                FogTint = Color.Lerp(FogTint, target.FogTint, t);
                AmbientTint = Color.Lerp(AmbientTint, target.AmbientTint, t);
                SkyTint = Color.Lerp(SkyTint, target.SkyTint, t);
                Exposure = Mathf.Lerp(Exposure, target.Exposure, t);
                Contrast = Mathf.Lerp(Contrast, target.Contrast, t);
                Saturation = Mathf.Lerp(Saturation, target.Saturation, t);
                BloomIntensity = Mathf.Lerp(BloomIntensity, target.BloomIntensity, t);
                BloomThreshold = Mathf.Lerp(BloomThreshold, target.BloomThreshold, t);
                Vignette = Mathf.Lerp(Vignette, target.Vignette, t);
                Grain = Mathf.Lerp(Grain, target.Grain, t);
                WindBias = Mathf.Lerp(WindBias, target.WindBias, t);
                WetBias = Mathf.Lerp(WetBias, target.WetBias, t);
                Headlights = target.Headlights;
            }
        }

        private sealed class WeatherData
        {
            public string Name;
            public float CloudCover;
            public float RainIntensity;
            public float FogDensity;
            public float WindStrength;
            public float Wetness;
            public float SunDim;
            public float LightningRate;

            public WeatherData Clone() => new WeatherData
            {
                Name = Name, CloudCover = CloudCover, RainIntensity = RainIntensity, FogDensity = FogDensity,
                WindStrength = WindStrength, Wetness = Wetness, SunDim = SunDim, LightningRate = LightningRate
            };

            public void LerpTo(WeatherData target, float t)
            {
                Name = target.Name;
                CloudCover = Mathf.Lerp(CloudCover, target.CloudCover, t);
                RainIntensity = Mathf.Lerp(RainIntensity, target.RainIntensity, t);
                FogDensity = Mathf.Lerp(FogDensity, target.FogDensity, t);
                WindStrength = Mathf.Lerp(WindStrength, target.WindStrength, t);
                Wetness = Mathf.Lerp(Wetness, target.Wetness, t);
                SunDim = Mathf.Lerp(SunDim, target.SunDim, t);
                LightningRate = Mathf.Lerp(LightningRate, target.LightningRate, t);
            }
        }

        private sealed class FilterData
        {
            public string Name;
            public float Fov;
            public float Panini;
            public float Grain;
            public float Vignette;
            public float Chromatic;
            public float LensDistortion;
            public float MotionBlur;
            public float SaturationDelta;
            public float ContrastDelta;
            public float HueShift;
            public float WhiteTemp;
            public float WhiteTint;

            public FilterData Clone() => new FilterData
            {
                Name = Name, Fov = Fov, Panini = Panini, Grain = Grain, Vignette = Vignette,
                Chromatic = Chromatic, LensDistortion = LensDistortion, MotionBlur = MotionBlur,
                SaturationDelta = SaturationDelta, ContrastDelta = ContrastDelta, HueShift = HueShift,
                WhiteTemp = WhiteTemp, WhiteTint = WhiteTint
            };

            public void LerpTo(FilterData target, float t)
            {
                Name = target.Name;
                Fov = Mathf.Lerp(Fov, target.Fov, t);
                Panini = Mathf.Lerp(Panini, target.Panini, t);
                Grain = Mathf.Lerp(Grain, target.Grain, t);
                Vignette = Mathf.Lerp(Vignette, target.Vignette, t);
                Chromatic = Mathf.Lerp(Chromatic, target.Chromatic, t);
                LensDistortion = Mathf.Lerp(LensDistortion, target.LensDistortion, t);
                MotionBlur = Mathf.Lerp(MotionBlur, target.MotionBlur, t);
                SaturationDelta = Mathf.Lerp(SaturationDelta, target.SaturationDelta, t);
                ContrastDelta = Mathf.Lerp(ContrastDelta, target.ContrastDelta, t);
                HueShift = Mathf.Lerp(HueShift, target.HueShift, t);
                WhiteTemp = Mathf.Lerp(WhiteTemp, target.WhiteTemp, t);
                WhiteTint = Mathf.Lerp(WhiteTint, target.WhiteTint, t);
            }
        }

        private sealed class TimeKeyframe
        {
            public float Hour;
            public float Azimuth;
            public float Elevation;
            public Color SunColor;
            public float SunIntensity;
            public Color SkyTint;
            public float SkyExposure;
            public Color FogColor;
            public float FogDensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public float FillIntensity;
            public Color HorizonColor;
            public Color ZenithColor;
            public float Daylight;
            public float ProceduralSky;
        }

        private sealed class TimeState
        {
            public float Azimuth;
            public float Elevation;
            public Color SunColor;
            public float SunIntensity;
            public Color SkyTint;
            public float SkyExposure;
            public Color FogColor;
            public float FogDensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public float FillIntensity;
            public Color HorizonColor;
            public Color ZenithColor;
            public float Daylight;
            public float ProceduralSky;
        }

        private static readonly PresetData[] Presets =
        {
            new PresetData
            {
                Name = "ЗОЛОТОЙ ЧАС", Hour = 18.35f, Weather = (int)Weather.Clear,
                SunTint = new Color(1f, .82f, .60f), FogTint = new Color(.88f, .80f, .66f),
                AmbientTint = Color.white, SkyTint = Color.white,
                Exposure = .12f, Contrast = 12f, Saturation = 12f, BloomIntensity = .38f, BloomThreshold = .82f,
                Vignette = .22f, Grain = .06f, WindBias = .95f, WetBias = 0f, Headlights = false
            },
            new PresetData
            {
                Name = "УТРЕННИЙ ТУМАН", Hour = 6.7f, Weather = (int)Weather.Mist,
                SunTint = new Color(1f, .93f, .80f), FogTint = new Color(.86f, .87f, .84f),
                AmbientTint = new Color(.95f, .97f, 1f), SkyTint = new Color(.92f, .94f, .96f),
                Exposure = -.05f, Contrast = 4f, Saturation = 2f, BloomIntensity = .22f, BloomThreshold = .9f,
                Vignette = .12f, Grain = .05f, WindBias = .7f, WetBias = .4f, Headlights = false
            },
            new PresetData
            {
                Name = "СОЛНЕЧНЫЙ ПОЛДЕНЬ", Hour = 12.2f, Weather = (int)Weather.Clear,
                SunTint = new Color(1f, .97f, .92f), FogTint = new Color(.78f, .84f, .92f),
                AmbientTint = Color.white, SkyTint = Color.white,
                Exposure = 0f, Contrast = 8f, Saturation = 8f, BloomIntensity = .18f, BloomThreshold = .9f,
                Vignette = .10f, Grain = .03f, WindBias = .8f, WetBias = 0f, Headlights = false
            },
            new PresetData
            {
                Name = "ПАСМУРНЫЙ СЕВЕР", Hour = 11.2f, Weather = (int)Weather.Overcast,
                SunTint = new Color(.84f, .88f, .94f), FogTint = new Color(.62f, .66f, .70f),
                AmbientTint = new Color(.9f, .94f, 1f), SkyTint = new Color(.82f, .86f, .90f),
                Exposure = -.15f, Contrast = 6f, Saturation = -14f, BloomIntensity = .10f, BloomThreshold = .95f,
                Vignette = .18f, Grain = .07f, WindBias = 1f, WetBias = .5f, Headlights = false
            },
            new PresetData
            {
                Name = "СУМРАК · ФАРЫ", Hour = 19.15f, Weather = (int)Weather.Clear,
                SunTint = new Color(1f, .55f, .32f), FogTint = new Color(.22f, .28f, .38f),
                AmbientTint = new Color(.8f, .86f, 1f), SkyTint = new Color(.55f, .62f, .78f),
                Exposure = .22f, Contrast = 10f, Saturation = 6f, BloomIntensity = .65f, BloomThreshold = .7f,
                Vignette = .30f, Grain = .08f, WindBias = .85f, WetBias = .1f, Headlights = true
            },
            new PresetData
            {
                Name = "ПОСЛЕ ДОЖДЯ", Hour = 16.6f, Weather = (int)Weather.AfterRain,
                SunTint = new Color(.92f, .95f, .98f), FogTint = new Color(.80f, .84f, .86f),
                AmbientTint = new Color(.96f, .99f, 1f), SkyTint = new Color(.94f, .97f, 1f),
                Exposure = -.05f, Contrast = 9f, Saturation = 6f, BloomIntensity = .30f, BloomThreshold = .85f,
                Vignette = .16f, Grain = .05f, WindBias = .9f, WetBias = 1f, Headlights = false
            },
            new PresetData
            {
                Name = "НОЧНОЕ ПОЛЕ", Hour = 23.1f, Weather = (int)Weather.Clear,
                SunTint = new Color(.62f, .72f, 1f), FogTint = new Color(.10f, .13f, .22f),
                AmbientTint = new Color(.85f, .9f, 1f), SkyTint = new Color(.2f, .26f, .46f),
                Exposure = -.2f, Contrast = 14f, Saturation = -6f, BloomIntensity = .45f, BloomThreshold = .75f,
                Vignette = .34f, Grain = .1f, WindBias = .7f, WetBias = .1f, Headlights = true
            }
        };

        private static readonly WeatherData[] Weathers =
        {
            new WeatherData { Name = "ЯСНО", CloudCover = .16f, RainIntensity = 0f, FogDensity = .0003f, WindStrength = .55f, Wetness = 0f, SunDim = 1f, LightningRate = 0f },
            new WeatherData { Name = "ТУМАН", CloudCover = .5f, RainIntensity = 0f, FogDensity = .0048f, WindStrength = .32f, Wetness = .35f, SunDim = .55f, LightningRate = 0f },
            new WeatherData { Name = "ОБЛАЧНО", CloudCover = .92f, RainIntensity = 0f, FogDensity = .0013f, WindStrength = .55f, Wetness = .5f, SunDim = .36f, LightningRate = 0f },
            new WeatherData { Name = "ДОЖДЬ", CloudCover = 1f, RainIntensity = .65f, FogDensity = .0022f, WindStrength = .85f, Wetness = 1f, SunDim = .24f, LightningRate = 0f },
            new WeatherData { Name = "ГРОЗА", CloudCover = 1f, RainIntensity = 1f, FogDensity = .0028f, WindStrength = 1.35f, Wetness = 1f, SunDim = .16f, LightningRate = 1f },
            new WeatherData { Name = "ПОСЛЕ ДОЖДЯ", CloudCover = .42f, RainIntensity = 0f, FogDensity = .0007f, WindStrength = .5f, Wetness = 1f, SunDim = .78f, LightningRate = 0f }
        };

        private static readonly FilterData[] Filters =
        {
            new FilterData { Name = "ОБЫЧНАЯ", Fov = 75f, Panini = .12f },
            new FilterData { Name = "БОДИКАМ · ШИРОКИЙ УГОЛ", Fov = 88f, Panini = .38f, Grain = .06f, Vignette = .14f, Chromatic = .12f, LensDistortion = .18f, MotionBlur = .22f, SaturationDelta = 4f, ContrastDelta = 4f, WhiteTemp = 4f, WhiteTint = 2f },
            new FilterData { Name = "ВИНТАЖ 35 ММ", Fov = 52f, Panini = .05f, Grain = .30f, Vignette = .24f, Chromatic = .22f, LensDistortion = .06f, MotionBlur = .06f, SaturationDelta = -22f, ContrastDelta = 10f, WhiteTemp = 28f, WhiteTint = 12f },
            new FilterData { Name = "АГРОТЕХ · ТИНТ", Fov = 75f, Panini = .12f, LensDistortion = .04f, SaturationDelta = 10f, ContrastDelta = 6f, HueShift = 18f, WhiteTemp = -6f, WhiteTint = 6f }
        };

        // Sun/moon keyframes. Azimuth is unwrapped (360 = noon sun in the south,
        // 590 = the same direction at midnight) so the light rotates smoothly.
        private static readonly TimeKeyframe[] TimeKeys =
        {
            new TimeKeyframe { Hour = 0f, Azimuth = 590f, Elevation = 24f, SunColor = new Color(.55f, .66f, .95f), SunIntensity = .16f, SkyTint = new Color(.20f, .26f, .46f), SkyExposure = .48f, FogColor = new Color(.12f, .15f, .24f), FogDensity = .0011f, AmbientSky = new Color(.12f, .15f, .26f), AmbientEquator = new Color(.11f, .12f, .17f), AmbientGround = new Color(.05f, .05f, .06f), FillIntensity = .05f, HorizonColor = new Color(.16f, .20f, .32f), ZenithColor = new Color(.03f, .05f, .12f), Daylight = 0f, ProceduralSky = .55f },
            new TimeKeyframe { Hour = 4.6f, Azimuth = 612f, Elevation = 17f, SunColor = new Color(.55f, .66f, .95f), SunIntensity = .14f, SkyTint = new Color(.22f, .28f, .48f), SkyExposure = .5f, FogColor = new Color(.14f, .17f, .27f), FogDensity = .0013f, AmbientSky = new Color(.13f, .16f, .27f), AmbientEquator = new Color(.12f, .13f, .18f), AmbientGround = new Color(.05f, .05f, .06f), FillIntensity = .05f, HorizonColor = new Color(.20f, .24f, .36f), ZenithColor = new Color(.04f, .06f, .13f), Daylight = 0f, ProceduralSky = .5f },
            new TimeKeyframe { Hour = 5.8f, Azimuth = 632f, Elevation = 1f, SunColor = new Color(1f, .55f, .30f), SunIntensity = 1.1f, SkyTint = new Color(.85f, .62f, .50f), SkyExposure = .85f, FogColor = new Color(.72f, .58f, .48f), FogDensity = .0022f, AmbientSky = new Color(.38f, .40f, .48f), AmbientEquator = new Color(.50f, .42f, .34f), AmbientGround = new Color(.16f, .14f, .11f), FillIntensity = .10f, HorizonColor = new Color(1f, .62f, .34f), ZenithColor = new Color(.30f, .38f, .58f), Daylight = .08f, ProceduralSky = .25f },
            new TimeKeyframe { Hour = 7.2f, Azimuth = 655f, Elevation = 11f, SunColor = new Color(1f, .72f, .44f), SunIntensity = 2.2f, SkyTint = new Color(1f, .88f, .70f), SkyExposure = 1.0f, FogColor = new Color(.84f, .74f, .60f), FogDensity = .0015f, AmbientSky = new Color(.50f, .56f, .66f), AmbientEquator = new Color(.74f, .64f, .50f), AmbientGround = new Color(.26f, .22f, .16f), FillIntensity = .20f, HorizonColor = new Color(1f, .78f, .52f), ZenithColor = new Color(.42f, .55f, .78f), Daylight = .45f, ProceduralSky = .35f },
            new TimeKeyframe { Hour = 9f, Azimuth = 685f, Elevation = 30f, SunColor = new Color(1f, .87f, .62f), SunIntensity = 3.0f, SkyTint = new Color(1f, .97f, .88f), SkyExposure = 1.08f, FogColor = new Color(.82f, .78f, .66f), FogDensity = .0009f, AmbientSky = new Color(.56f, .64f, .74f), AmbientEquator = new Color(.80f, .72f, .58f), AmbientGround = new Color(.30f, .26f, .19f), FillIntensity = .25f, HorizonColor = new Color(.95f, .85f, .66f), ZenithColor = new Color(.34f, .52f, .82f), Daylight = .8f, ProceduralSky = .6f },
            new TimeKeyframe { Hour = 12.5f, Azimuth = 740f, Elevation = 54f, SunColor = new Color(1f, .96f, .90f), SunIntensity = 3.4f, SkyTint = Color.white, SkyExposure = 1.1f, FogColor = new Color(.76f, .83f, .92f), FogDensity = .0006f, AmbientSky = new Color(.62f, .72f, .86f), AmbientEquator = new Color(.80f, .78f, .68f), AmbientGround = new Color(.36f, .32f, .24f), FillIntensity = .18f, HorizonColor = new Color(.82f, .90f, .97f), ZenithColor = new Color(.22f, .45f, .82f), Daylight = 1f, ProceduralSky = .9f },
            new TimeKeyframe { Hour = 15.5f, Azimuth = 790f, Elevation = 40f, SunColor = new Color(1f, .94f, .84f), SunIntensity = 3.2f, SkyTint = new Color(1f, .99f, .94f), SkyExposure = 1.08f, FogColor = new Color(.78f, .82f, .86f), FogDensity = .0007f, AmbientSky = new Color(.60f, .70f, .84f), AmbientEquator = new Color(.80f, .76f, .64f), AmbientGround = new Color(.34f, .30f, .22f), FillIntensity = .20f, HorizonColor = new Color(.85f, .90f, .94f), ZenithColor = new Color(.26f, .48f, .82f), Daylight = 1f, ProceduralSky = .9f },
            new TimeKeyframe { Hour = 17.6f, Azimuth = 825f, Elevation = 17f, SunColor = new Color(1f, .85f, .58f), SunIntensity = 2.9f, SkyTint = new Color(1f, .94f, .80f), SkyExposure = 1.12f, FogColor = new Color(.85f, .79f, .64f), FogDensity = .0011f, AmbientSky = new Color(.56f, .63f, .72f), AmbientEquator = new Color(.82f, .72f, .56f), AmbientGround = new Color(.32f, .27f, .19f), FillIntensity = .27f, HorizonColor = new Color(.98f, .82f, .58f), ZenithColor = new Color(.36f, .50f, .76f), Daylight = .82f, ProceduralSky = .55f },
            new TimeKeyframe { Hour = 18.7f, Azimuth = 845f, Elevation = 4f, SunColor = new Color(1f, .68f, .40f), SunIntensity = 2.2f, SkyTint = new Color(1f, .80f, .58f), SkyExposure = 1.05f, FogColor = new Color(.86f, .72f, .54f), FogDensity = .0015f, AmbientSky = new Color(.50f, .56f, .68f), AmbientEquator = new Color(.78f, .64f, .48f), AmbientGround = new Color(.30f, .25f, .18f), FillIntensity = .22f, HorizonColor = new Color(1f, .66f, .36f), ZenithColor = new Color(.30f, .40f, .66f), Daylight = .45f, ProceduralSky = .3f },
            new TimeKeyframe { Hour = 19.5f, Azimuth = 862f, Elevation = -3f, SunColor = new Color(1f, .50f, .32f), SunIntensity = .7f, SkyTint = new Color(.72f, .50f, .48f), SkyExposure = .8f, FogColor = new Color(.55f, .42f, .40f), FogDensity = .0018f, AmbientSky = new Color(.30f, .36f, .52f), AmbientEquator = new Color(.48f, .38f, .36f), AmbientGround = new Color(.18f, .16f, .14f), FillIntensity = .12f, HorizonColor = new Color(.98f, .50f, .30f), ZenithColor = new Color(.16f, .24f, .48f), Daylight = .12f, ProceduralSky = .3f },
            new TimeKeyframe { Hour = 20.4f, Azimuth = 880f, Elevation = 20f, SunColor = new Color(.50f, .62f, .95f), SunIntensity = .18f, SkyTint = new Color(.18f, .24f, .44f), SkyExposure = .5f, FogColor = new Color(.13f, .16f, .26f), FogDensity = .0012f, AmbientSky = new Color(.12f, .15f, .26f), AmbientEquator = new Color(.11f, .12f, .17f), AmbientGround = new Color(.05f, .05f, .06f), FillIntensity = .06f, HorizonColor = new Color(.18f, .22f, .36f), ZenithColor = new Color(.03f, .05f, .12f), Daylight = 0f, ProceduralSky = .55f },
            new TimeKeyframe { Hour = 24f, Azimuth = 950f, Elevation = 30f, SunColor = new Color(.55f, .66f, .95f), SunIntensity = .16f, SkyTint = new Color(.20f, .26f, .46f), SkyExposure = .48f, FogColor = new Color(.12f, .15f, .24f), FogDensity = .0011f, AmbientSky = new Color(.12f, .15f, .26f), AmbientEquator = new Color(.11f, .12f, .17f), AmbientGround = new Color(.05f, .05f, .06f), FillIntensity = .05f, HorizonColor = new Color(.16f, .20f, .32f), ZenithColor = new Color(.03f, .05f, .12f), Daylight = 0f, ProceduralSky = .55f }
        };

        private static readonly float[] TimeSpeeds = { 1f / 60f, 1f / 6f, 1f, 4f }; // game-hours per real second
        private static readonly string[] TimeSpeedNames = { "×1 МИН/С", "×10 МИН/С", "×60 МИН/С", "×240 МИН/С" };

        private const string KeyPreset = "GoldenField.Preset";
        private const string KeyFilter = "GoldenField.Filter";
        private const string KeyWeather = "GoldenField.Weather";
        private const string KeyTime = "GoldenField.TimeOfDay";
        private const string KeyAutoTime = "GoldenField.AutoTime";
        private const string KeyAutoWeather = "GoldenField.AutoWeather";
        private const string KeyTimeSpeed = "GoldenField.TimeSpeed";

        private Light sun;
        private Light fill;
        private Material sky;
        private Material cloudMaterial;
        private Material puddleMaterial;
        private Material waterMaterial;
        private CloudField cloudField;
        private Volume volume;
        private Camera playerCamera;
        private SunGlare sunGlare;
        private WeatherEffects weatherEffects;
        private List<Light> headlights = new List<Light>();
        private readonly List<float> headlightBaseIntensity = new List<float>();
        private List<Material> groundMaterials = new List<Material>();
        private readonly List<float> groundBaseSmoothness = new List<float>();
        private readonly List<Color> groundBaseColors = new List<Color>();
        private readonly List<bool> groundHasGlossMap = new List<bool>();
        private List<Transform> puddleTransforms = new List<Transform>();
        private readonly List<Vector3> puddleBaseScales = new List<Vector3>();

        private ColorAdjustments colorAdjustments;
        private Bloom bloom;
        private Vignette vignette;
        private FilmGrain filmGrain;
        private ChromaticAberration chromatic;
        private PaniniProjection panini;
        private WhiteBalance whiteBalance;
        private LensDistortion lensDistortion;
        private MotionBlur motionBlur;

        private PresetData currentPreset = Presets[0].Clone();
        private FilterData currentFilter = Filters[0].Clone();
        private WeatherData currentWeather = Weathers[0].Clone();
        private readonly TimeState timeState = new TimeState();
        private int presetIndex;
        private int filterIndex;
        private int weatherIndex;
        private float timeOfDay = 18.35f;
        private bool autoTime = true;
        private bool timeAnimating;
        private int timeSpeedIndex = 1;
        private bool autoWeather = true;
        private float weatherTimer = 45f;
        private float weatherHold;
        private float currentWetness;
        private float headlightLevel;
        private float lightningIntensity;
        private float lightningTimer = 4f;
        private float thunderTimer;
        private float thunderVolume;
        private float thunderReadyVolume;
        private bool thunderPending;
        private float elapsed;

        /// <summary>Shared live state read by birds, windmill and the HUD.</summary>
        public static float CurrentDaylight = 1f;
        public static float CurrentRainIntensity;
        public static float CurrentWindStrength = .5f;
        public static float CurrentWetness;

        public string PresetName => Presets[presetIndex].Name;
        public string FilterName => Filters[filterIndex].Name;
        public string WeatherName => Weathers[weatherIndex].Name + (autoWeather && weatherHold <= 0f ? " · АВТО" : "");
        public int PresetIndex => presetIndex;
        public int FilterIndex => filterIndex;
        public int WeatherIndex => weatherIndex;
        public float TimeOfDay => timeOfDay;
        public string TimeLabel
        {
            get
            {
                int hour = Mathf.FloorToInt(timeOfDay) % 24;
                int minute = Mathf.FloorToInt((timeOfDay - Mathf.Floor(timeOfDay)) * 60f);
                return $"{hour:00}:{minute:00}";
            }
        }
        public bool AutoTime => autoTime;
        public string TimeSpeedName => TimeSpeedNames[Mathf.Clamp(timeSpeedIndex, 0, TimeSpeedNames.Length - 1)];
        public float RainIntensity => currentWeather.RainIntensity;
        public float Wetness => currentWetness;
        public float LightningIntensity => lightningIntensity;

        public void Initialize(Light sunLight, Material skyMaterial, Volume vol, Camera camera,
            List<Light> headlightList, List<Material> groundList, Light fillLight = null,
            Material clouds = null, CloudField cloudsField = null, Material puddles = null,
            List<Transform> puddleList = null, Material water = null)
        {
            sun = sunLight;
            fill = fillLight;
            sky = skyMaterial;
            volume = vol;
            playerCamera = camera;
            cloudMaterial = clouds;
            cloudField = cloudsField;
            puddleMaterial = puddles;
            waterMaterial = water;
            headlights = headlightList ?? new List<Light>();
            groundMaterials = groundList ?? new List<Material>();
            puddleTransforms = puddleList ?? new List<Transform>();
            sunGlare = FindAnyObjectByType<SunGlare>();

            headlightBaseIntensity.Clear();
            foreach (var lamp in headlights) headlightBaseIntensity.Add(lamp != null ? lamp.intensity : 0f);
            groundBaseSmoothness.Clear();
            groundBaseColors.Clear();
            groundHasGlossMap.Clear();
            foreach (var material in groundMaterials)
            {
                if (material == null)
                {
                    groundBaseSmoothness.Add(.08f);
                    groundBaseColors.Add(Color.white);
                    groundHasGlossMap.Add(false);
                    continue;
                }
                groundBaseSmoothness.Add(material.HasProperty("_Smoothness") ? material.GetFloat("_Smoothness") : .08f);
                groundBaseColors.Add(material.HasProperty("_BaseColor") ? material.color : Color.white);
                groundHasGlossMap.Add(material.HasProperty("_MetallicGlossMap") && material.GetTexture("_MetallicGlossMap") != null);
            }
            puddleBaseScales.Clear();
            foreach (var puddle in puddleTransforms) puddleBaseScales.Add(puddle != null ? puddle.localScale : Vector3.one);

            if (volume != null && volume.profile != null)
            {
                var profile = volume.profile;
                profile.TryGet(out colorAdjustments);
                profile.TryGet(out bloom);
                profile.TryGet(out vignette);
                profile.TryGet(out filmGrain);
                profile.TryGet(out chromatic);
                profile.TryGet(out panini);
                profile.TryGet(out whiteBalance);
                profile.TryGet(out lensDistortion);
                profile.TryGet(out motionBlur);
            }

            if (sky != null && sky.HasProperty("_SecondTex"))
            {
                var night = Resources.Load<Texture2D>("Skyboxes/night_blossom");
                if (night != null) sky.SetTexture("_SecondTex", night);
            }

            LoadSettings();
            currentPreset = Presets[presetIndex].Clone();
            currentFilter = Filters[filterIndex].Clone();
            currentWeather = Weathers[weatherIndex].Clone();
            currentWetness = Mathf.Max(currentWeather.Wetness, currentPreset.WetBias);

            var effectsObject = new GameObject("Dynamic weather effects");
            effectsObject.transform.SetParent(transform, false);
            weatherEffects = effectsObject.AddComponent<WeatherEffects>();
            if (playerCamera != null) weatherEffects.Initialize(playerCamera);

            ApplyEnvironment(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            elapsed += dt;
            UpdateClock(dt);
            UpdateWeather(dt);
            UpdateLightning(dt);
            currentPreset.LerpTo(Presets[presetIndex], 1f - Mathf.Exp(-2.4f * dt));
            currentFilter.LerpTo(Filters[filterIndex], 1f - Mathf.Exp(-3f * dt));
            ApplyEnvironment(dt);
        }

        // ------------------------------------------------------------------ public controls

        public void CyclePreset()
        {
            presetIndex = (presetIndex + 1) % Presets.Length;
            BeginPreset();
        }

        public void SetPreset(int index)
        {
            presetIndex = Mathf.Clamp(index, 0, Presets.Length - 1);
            BeginPreset();
        }

        private void BeginPreset()
        {
            timeAnimating = true;
            weatherIndex = Mathf.Clamp(Presets[presetIndex].Weather, 0, Weathers.Length - 1);
            weatherHold = 75f;
            SaveSettings();
        }

        public void CycleFilter()
        {
            filterIndex = (filterIndex + 1) % Filters.Length;
            SaveSettings();
        }

        public void SetFilter(int index)
        {
            filterIndex = Mathf.Clamp(index, 0, Filters.Length - 1);
            SaveSettings();
        }

        /// <summary>Cycles Auto → Clear → Mist → Overcast → Rain → Storm → AfterRain.</summary>
        public void CycleWeather()
        {
            weatherHold = 120f;
            weatherTimer = Random.Range(35f, 85f);
            if (autoWeather)
            {
                autoWeather = false;
                weatherIndex = (int)Weather.Clear;
            }
            else
            {
                weatherIndex++;
                if (weatherIndex >= Weathers.Length)
                {
                    weatherIndex = Mathf.Clamp(weatherIndex % Weathers.Length, 0, Weathers.Length - 1);
                    autoWeather = true;
                }
            }
            SaveSettings();
        }

        public void SetWeather(int index)
        {
            weatherIndex = Mathf.Clamp(index, 0, Weathers.Length - 1);
            weatherHold = 120f;
            SaveSettings();
        }

        public void ToggleAutoTime()
        {
            autoTime = !autoTime;
            if (autoTime) timeAnimating = false;
            SaveSettings();
        }

        public void CycleTimeSpeed()
        {
            timeSpeedIndex = (timeSpeedIndex + 1) % TimeSpeeds.Length;
            autoTime = true;
            timeAnimating = false;
            SaveSettings();
        }

        /// <summary>Scrubs the clock by the given number of hours (wraps around midnight).</summary>
        public void ScrubTime(float hours)
        {
            timeAnimating = false;
            timeOfDay = WrapHour(timeOfDay + hours);
            SaveSettings();
        }

        /// <summary>Returns (once) the volume of a thunderclap whose flash has passed.</summary>
        public float ConsumeThunder()
        {
            float volume = thunderReadyVolume;
            thunderReadyVolume = 0f;
            return volume;
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetInt(KeyPreset, presetIndex);
            PlayerPrefs.SetInt(KeyFilter, filterIndex);
            PlayerPrefs.SetInt(KeyWeather, weatherIndex);
            PlayerPrefs.SetFloat(KeyTime, timeOfDay);
            PlayerPrefs.SetInt(KeyAutoTime, autoTime ? 1 : 0);
            PlayerPrefs.SetInt(KeyAutoWeather, autoWeather ? 1 : 0);
            PlayerPrefs.SetInt(KeyTimeSpeed, timeSpeedIndex);
            PlayerPrefs.Save();
        }

        private void LoadSettings()
        {
            if (!PlayerPrefs.HasKey(KeyPreset)) return;
            presetIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyPreset, 0), 0, Presets.Length - 1);
            filterIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyFilter, 0), 0, Filters.Length - 1);
            weatherIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyWeather, 0), 0, Weathers.Length - 1);
            timeOfDay = WrapHour(PlayerPrefs.GetFloat(KeyTime, Presets[presetIndex].Hour));
            autoTime = PlayerPrefs.GetInt(KeyAutoTime, 1) != 0;
            autoWeather = PlayerPrefs.GetInt(KeyAutoWeather, 1) != 0;
            timeSpeedIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyTimeSpeed, 1), 0, TimeSpeeds.Length - 1);
        }

        // ------------------------------------------------------------------ clock & weather

        private static float WrapHour(float hour)
        {
            hour %= 24f;
            return hour < 0f ? hour + 24f : hour;
        }

        private static float ShortestHourDelta(float from, float to) =>
            Mathf.Repeat(to - from + 12f, 24f) - 12f;

        private void UpdateClock(float dt)
        {
            if (timeAnimating)
            {
                float target = Presets[presetIndex].Hour;
                float delta = ShortestHourDelta(timeOfDay, target);
                float step = 3.2f * dt;
                if (Mathf.Abs(delta) <= step)
                {
                    timeOfDay = target;
                    timeAnimating = false;
                }
                else timeOfDay = WrapHour(timeOfDay + Mathf.Sign(delta) * step);
            }
            else if (autoTime)
            {
                timeOfDay = WrapHour(timeOfDay + TimeSpeeds[timeSpeedIndex] * dt);
            }
        }

        private void UpdateWeather(float dt)
        {
            if (weatherHold > 0f) weatherHold -= dt;
            if (autoWeather && weatherHold <= 0f)
            {
                weatherTimer -= dt;
                if (weatherTimer <= 0f)
                {
                    ChooseAutoWeather();
                    weatherTimer = Random.Range(35f, 85f);
                }
            }
            currentWeather.LerpTo(Weathers[weatherIndex], 1f - Mathf.Exp(-1.6f * dt));
            float wetTarget = Mathf.Max(Weathers[weatherIndex].Wetness, currentPreset.WetBias);
            float wetRate = wetTarget > currentWetness ? .1f : .012f; // soil wets fast, dries slowly
            currentWetness = Mathf.MoveTowards(currentWetness, wetTarget, wetRate * dt);
        }

        private void ChooseAutoWeather()
        {
            bool lowSun = (timeOfDay > 5f && timeOfDay < 8.5f) || (timeOfDay > 17.5f && timeOfDay < 20.5f);
            float[] weights =
            {
                34f,
                8f + (lowSun ? 18f : 0f),
                18f,
                14f,
                weatherIndex == (int)Weather.Rain ? 7f : 3f,
                10f
            };
            float total = 0f;
            foreach (float w in weights) total += w;
            float roll = Random.value * total;
            int pick = weatherIndex;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0f)
                {
                    pick = i;
                    break;
                }
            }
            if (pick == weatherIndex) pick = (pick + 1 + Random.Range(0, Weathers.Length - 1)) % Weathers.Length;
            weatherIndex = pick;
        }

        private void UpdateLightning(float dt)
        {
            if (currentWeather.LightningRate > .01f && currentWeather.RainIntensity > .55f)
            {
                lightningTimer -= dt;
                if (lightningTimer <= 0f)
                {
                    lightningIntensity = 1f;
                    thunderPending = true;
                    thunderTimer = Random.Range(.8f, 1.9f);
                    thunderVolume = Random.Range(.5f, 1f);
                    lightningTimer = Random.Range(2.5f, 7f) / Mathf.Max(.2f, currentWeather.LightningRate);
                    if (Random.value < .4f) lightningTimer = .18f; // occasional double flash
                }
            }
            lightningIntensity = Mathf.MoveTowards(lightningIntensity, 0f, dt * 2.4f);
            if (thunderPending)
            {
                thunderTimer -= dt;
                if (thunderTimer <= 0f)
                {
                    thunderPending = false;
                    thunderReadyVolume = thunderVolume;
                }
            }
        }

        private void ComputeTimeState(float hour, TimeState state)
        {
            int i = 0;
            while (i < TimeKeys.Length - 2 && hour >= TimeKeys[i + 1].Hour) i++;
            var a = TimeKeys[i];
            var b = TimeKeys[i + 1];
            float t = Mathf.Clamp01((hour - a.Hour) / Mathf.Max(.0001f, b.Hour - a.Hour));
            state.Azimuth = Mathf.Lerp(a.Azimuth, b.Azimuth, t);
            state.Elevation = Mathf.Lerp(a.Elevation, b.Elevation, t);
            state.SunColor = Color.Lerp(a.SunColor, b.SunColor, t);
            state.SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t);
            state.SkyTint = Color.Lerp(a.SkyTint, b.SkyTint, t);
            state.SkyExposure = Mathf.Lerp(a.SkyExposure, b.SkyExposure, t);
            state.FogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            state.FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t);
            state.AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t);
            state.AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t);
            state.AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t);
            state.FillIntensity = Mathf.Lerp(a.FillIntensity, b.FillIntensity, t);
            state.HorizonColor = Color.Lerp(a.HorizonColor, b.HorizonColor, t);
            state.ZenithColor = Color.Lerp(a.ZenithColor, b.ZenithColor, t);
            state.Daylight = Mathf.Lerp(a.Daylight, b.Daylight, t);
            state.ProceduralSky = Mathf.Lerp(a.ProceduralSky, b.ProceduralSky, t);
        }

        // ------------------------------------------------------------------ application

        private void ApplyEnvironment(float dt)
        {
            ComputeTimeState(timeOfDay, timeState);
            float cloud = currentWeather.CloudCover;
            float rain = currentWeather.RainIntensity;
            float nightFactor = 1f - timeState.Daylight;
            float gust = 1f
                         + .28f * Mathf.Sin(elapsed * 1.27f)
                         + .16f * Mathf.Sin(elapsed * 3.71f + 1.3f)
                         + .12f * Mathf.Sin(elapsed * .31f);
            if (currentWeather.LightningRate > .01f) gust *= 1.25f;
            float wind = currentWeather.WindStrength * currentPreset.WindBias * Mathf.Clamp(gust, .55f, 1.7f);
            CurrentDaylight = timeState.Daylight;
            CurrentRainIntensity = rain;
            CurrentWindStrength = wind;
            CurrentWetness = currentWetness;

            float windAngle = .42f + .18f * Mathf.Sin(elapsed * .07f);
            var windDirection = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));
            Shader.SetGlobalFloat("_GoldenFieldWindStrength", wind);
            Shader.SetGlobalVector("_GoldenFieldWindDirection", windDirection);
            SpinBehavior.GlobalWindMultiplier = wind;

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(timeState.Elevation, timeState.Azimuth, 0f);
                Color sunColor = Color.Lerp(timeState.SunColor, currentPreset.SunTint, .28f);
                sunColor = Color.Lerp(sunColor, new Color(.62f, .66f, .72f), cloud * .45f);
                sun.color = sunColor;
                float intensity = timeState.SunIntensity * (1f - cloud * .72f) * (1f - rain * .25f);
                sun.intensity = Mathf.Max(0f, intensity + lightningIntensity * 1.8f);
                sun.shadows = cloud > .85f ? LightShadows.None : LightShadows.Soft;
                if (sunGlare != null)
                {
                    sunGlare.transform.position = -sun.transform.forward * 420f;
                    sunGlare.gameObject.SetActive(timeState.Daylight > .05f && cloud < .85f);
                }
            }
            if (fill != null)
                fill.intensity = timeState.FillIntensity * (1f + cloud * .5f) + lightningIntensity * .4f;

            Color horizon = Color.Lerp(timeState.HorizonColor, new Color(.42f, .46f, .52f), cloud * .7f);
            Color zenith = Color.Lerp(timeState.ZenithColor, new Color(.28f, .32f, .40f), cloud * .7f);
            if (sky != null)
            {
                sky.SetFloat("_Exposure", timeState.SkyExposure * Mathf.Lerp(1f, .62f, cloud));
                sky.SetColor("_Tint", Color.Lerp(timeState.SkyTint, currentPreset.SkyTint, .35f));
                if (sky.HasProperty("_Blend"))
                    sky.SetFloat("_Blend", nightFactor * .55f * (1f - cloud * .3f));
                if (sky.HasProperty("_ProceduralSky"))
                    sky.SetFloat("_ProceduralSky", Mathf.Clamp01(timeState.ProceduralSky + cloud * .3f));
                if (sky.HasProperty("_SkyHorizonColor")) sky.SetColor("_SkyHorizonColor", horizon);
                if (sky.HasProperty("_SkyZenithColor")) sky.SetColor("_SkyZenithColor", zenith);
                if (sun != null && sky.HasProperty("_SunDirection"))
                {
                    sky.SetVector("_SunDirection", -sun.transform.forward);
                    Color glow = sun.color;
                    float glowScale = timeState.Daylight > .05f ? 1f : .35f;
                    sky.SetColor("_SunGlowColor", new Color(glow.r * glowScale * 1.6f, glow.g * glowScale * 1.6f, glow.b * glowScale * 1.6f, 1f));
                }
                if (sky.HasProperty("_StarIntensity"))
                    sky.SetFloat("_StarIntensity", nightFactor * (1f - cloud * .85f) * (1f - rain * .5f));
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Color fogColor = Color.Lerp(timeState.FogColor, currentPreset.FogTint, .3f);
            fogColor = Color.Lerp(fogColor, new Color(.55f, .58f, .62f), cloud * .35f);
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = Mathf.Max(timeState.FogDensity * (.75f + cloud * .8f), currentWeather.FogDensity) * (1f + rain * .25f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            float ambientDim = (1f - cloud * .22f) + lightningIntensity * .3f;
            RenderSettings.ambientSkyColor = Multiply(timeState.AmbientSky, currentPreset.AmbientTint) * ambientDim;
            RenderSettings.ambientEquatorColor = Multiply(timeState.AmbientEquator, currentPreset.AmbientTint) * ambientDim;
            RenderSettings.ambientGroundColor = Multiply(timeState.AmbientGround, currentPreset.AmbientTint) * ambientDim;

            float headTarget = currentPreset.Headlights || nightFactor > .5f || rain > .3f ? 1f : 0f;
            float headStep = dt <= .001f ? 1f : dt * 1.8f;
            headlightLevel = Mathf.MoveTowards(headlightLevel, headTarget, headStep);
            for (int i = 0; i < headlights.Count; i++)
            {
                var lamp = headlights[i];
                if (lamp == null) continue;
                lamp.enabled = headlightLevel > .02f;
                lamp.intensity = (i < headlightBaseIntensity.Count ? headlightBaseIntensity[i] : 260f) * headlightLevel;
            }

            for (int i = 0; i < groundMaterials.Count; i++)
            {
                var material = groundMaterials[i];
                if (material == null || !material.HasProperty("_Smoothness")) continue;
                float baseSmoothness = i < groundBaseSmoothness.Count ? groundBaseSmoothness[i] : .08f;
                bool hasGloss = i < groundHasGlossMap.Count && groundHasGlossMap[i];
                float target = hasGloss
                    ? Mathf.Lerp(baseSmoothness, 3.4f, currentWetness)
                    : Mathf.Lerp(baseSmoothness, .62f, currentWetness);
                material.SetFloat("_Smoothness", target);
                if (material.HasProperty("_BaseColor") && i < groundBaseColors.Count)
                {
                    Color baseColor = groundBaseColors[i];
                    float wet = currentWetness;
                    material.color = new Color(baseColor.r * (1f - .30f * wet),
                                               baseColor.g * (1f - .30f * wet),
                                               baseColor.b * (1f - .24f * wet),
                                               baseColor.a);
                }
            }

            if (puddleMaterial != null && puddleMaterial.HasProperty("_Smoothness"))
            {
                puddleMaterial.SetFloat("_Smoothness", Mathf.Lerp(.75f, 1f, currentWetness));
                if (puddleMaterial.HasProperty("_BaseColor"))
                    puddleMaterial.color = new Color(.28f, .36f, .40f, Mathf.Lerp(.45f, .95f, currentWetness));
                if (puddleMaterial.HasProperty("_BumpMap"))
                {
                    float rippleSpeed = .01f + rain * .05f;
                    puddleMaterial.SetTextureOffset("_BumpMap", new Vector2(elapsed * rippleSpeed, elapsed * rippleSpeed * .7f));
                }
            }
            for (int i = 0; i < puddleTransforms.Count; i++)
            {
                var puddle = puddleTransforms[i];
                if (puddle == null || i >= puddleBaseScales.Count) continue;
                Vector3 baseScale = puddleBaseScales[i];
                float grow = Mathf.Lerp(.72f, 1.12f, currentWetness);
                puddle.localScale = new Vector3(baseScale.x * grow, baseScale.y, baseScale.z * grow);
            }
            if (waterMaterial != null && waterMaterial.HasProperty("_Smoothness"))
                waterMaterial.SetFloat("_Smoothness", Mathf.Lerp(.9f, 1f, Mathf.Max(currentWetness, rain)));

            if (cloudMaterial != null && cloudMaterial.HasProperty("_BaseColor"))
            {
                Color cloudColor = Color.Lerp(new Color(1f, 1f, 1f), new Color(.30f, .33f, .38f), cloud);
                cloudColor = Color.Lerp(cloudColor, new Color(.12f, .13f, .20f), nightFactor * .75f);
                cloudColor.a = Mathf.Lerp(.55f, .95f, cloud);
                cloudMaterial.SetColor("_BaseColor", cloudColor);
            }
            if (cloudField != null) cloudField.SpeedMultiplier = .6f + wind * 1.3f;

            if (colorAdjustments != null)
            {
                colorAdjustments.postExposure.Override(currentPreset.Exposure + lightningIntensity * .55f - rain * .04f);
                colorAdjustments.contrast.Override(currentPreset.Contrast + currentFilter.ContrastDelta + cloud * 2f);
                colorAdjustments.saturation.Override(currentPreset.Saturation + currentFilter.SaturationDelta - cloud * 10f - rain * 5f);
                colorAdjustments.hueShift.Override(currentFilter.HueShift);
            }
            if (bloom != null)
            {
                bloom.intensity.Override(currentPreset.BloomIntensity + nightFactor * .15f + lightningIntensity * .2f);
                bloom.threshold.Override(currentPreset.BloomThreshold);
            }
            if (vignette != null) vignette.intensity.Override(currentPreset.Vignette + currentFilter.Vignette);
            if (filmGrain != null) filmGrain.intensity.Override(currentPreset.Grain + currentFilter.Grain);
            if (chromatic != null) chromatic.intensity.Override(currentFilter.Chromatic);
            if (panini != null) panini.distance.Override(currentFilter.Panini);
            if (whiteBalance != null)
            {
                whiteBalance.temperature.Override(currentFilter.WhiteTemp);
                whiteBalance.tint.Override(currentFilter.WhiteTint);
            }
            if (lensDistortion != null) lensDistortion.intensity.Override(currentFilter.LensDistortion);
            if (motionBlur != null) motionBlur.intensity.Override(currentFilter.MotionBlur);

            if (playerCamera != null)
                playerCamera.fieldOfView = currentFilter.Fov;

            if (weatherEffects != null)
            {
                float mist = Mathf.Clamp01((RenderSettings.fogDensity - .0012f) * 220f);
                weatherEffects.SetConditions(rain, mist, wind, windDirection);
            }
        }

        private static Color Multiply(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, 1f);
    }
}
