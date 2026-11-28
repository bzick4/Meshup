using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.Core
{
    public static class ScreenOrientationService
    {
        public static bool Portrait(LayoutSettings settings, Rect area)
        {
            return settings.Orientation switch
            {
                ScreenOrientationMode.Portrait => true,
                ScreenOrientationMode.Landscape => false,
                _ => area.width < area.height
            };
        }

        public static void Apply(LayoutSettings settings)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Screen.orientation = settings.Orientation switch
            {
                ScreenOrientationMode.Portrait => ScreenOrientation.Portrait,
                ScreenOrientationMode.Landscape => ScreenOrientation.LandscapeLeft,
                _ => ScreenOrientation.AutoRotation
            };
#endif
        }
    }

    public static class SafeAreaController
    {
        public static void Apply(RectTransform content, Rect safe, Vector2 size)
        {
            Ui.Place(content, safe.xMin / size.x, safe.yMin / size.y, safe.xMax / size.x, safe.yMax / size.y);
        }
    }

    public sealed class AdaptiveLayoutController
    {
        public GameplayLayoutMode Mode { get; private set; }
        public void Apply(RectTransform mechanics, RectTransform world, bool portrait,
            LayoutSettings settings, LayoutConfiguration configuration)
        {
            Mode = portrait ? GameplayLayoutMode.PortraitBottom :
                settings.ControlsRight ? GameplayLayoutMode.LandscapeRight : GameplayLayoutMode.LandscapeLeft;
            float split = settings.Split > 0 ? settings.Split :
                configuration != null ? (portrait ? configuration.Portrait : configuration.Landscape) : portrait ? .5f : .45f;
            split = Mathf.Clamp(split, .4f, .6f);
            switch (Mode)
            {
                case GameplayLayoutMode.PortraitBottom:
                    Ui.Place(mechanics, 0, 0, 1, split, 5);
                    Ui.Place(world, 0, split, 1, 1, 5);
                    break;
                case GameplayLayoutMode.LandscapeRight:
                    Ui.Place(mechanics, 1 - split, 0, 1, 1, 5);
                    Ui.Place(world, 0, 0, 1 - split, 1, 5);
                    break;
                default:
                    Ui.Place(mechanics, 0, 0, split, 1, 5);
                    Ui.Place(world, split, 0, 1, 1, 5);
                    break;
            }
        }
    }

    public static class GameplayViewportController
    {
        public static void Fit(RectTransform viewport, float aspect)
        {
            var fitter = viewport.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = aspect;
        }

        public static void Apply(Camera camera, RectTransform world, Canvas canvas)
        {
            var corners = new Vector3[4];
            world.GetWorldCorners(corners);
            var renderCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var start = RectTransformUtility.WorldToScreenPoint(renderCamera, corners[0]);
            var end = RectTransformUtility.WorldToScreenPoint(renderCamera, corners[2]);
            camera.rect = new Rect(start.x / Screen.width, start.y / Screen.height,
                (end.x - start.x) / Screen.width, (end.y - start.y) / Screen.height);
        }
    }
}
