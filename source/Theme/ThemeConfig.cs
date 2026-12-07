using UnityEngine;

namespace Trellis
{
	internal static class ThemeConfig
	{
		internal static class Limits
		{
			internal static class BorderStrength
			{
				internal const float kMin = 0f;
				internal const float kMax = 1.5f;
			}

			internal static class BorderWidth
			{
				internal const float kMin = 0.5f;
				internal const float kMax = 3f;
			}

			internal static class TextBrightness
			{
				internal const float kMin = 0.8f;
				internal const float kMax = 1.15f;
			}

			internal static class MenuOpacity
			{
				internal const float kMin = 0.3f;
				internal const float kMax = 1f;
			}

			internal const float kMinTint = 0f;
			internal const float kMaxTint = 0.12f;
			internal const float kMinContrast = 0f;
			internal const float kMaxContrast = 1.8f;
			internal const float kMinBrightness = 0.7f;
			internal const float kMaxBrightness = 1.35f;
			internal const float kMinAccent = 0.3f;
			internal const float kMaxAccent = 1.5f;
			internal const float kMinRadius = 0f;
			internal const float kMaxRadius = 8f;
			internal const float kMinDim = 0f;
			internal const float kMaxDim = 0.85f;
			internal const float kMinOpacity = 0.55f;
			internal const float kMaxOpacity = 1f;
		}

		private const float kDefaultDim = 0.35f;
		private const float kBlockOpacity = 0.92f;
		private const float kPanelOpacity = 0.92f;
		private const float kDefaultContrast = 0.85f;
		private const string kDefaultTint = "00AAFF";
		private const int kHashMix = 397;

		[Config]
		public static float SurfaceTint;

		[Config]
		public static float SurfaceContrast = ThemeConfig.kDefaultContrast;

		[Config]
		public static float Brightness = 1f;

		[Config]
		public static float BorderStrength = 1f;

		[Config]
		public static float BorderWidth = 1f;

		[Config]
		public static float AccentIntensity = 1f;

		[Config]
		public static float TextBrightness = 1f;

		[Config]
		public static float CornerRadius;

		[Config]
		public static bool TacticalHeaders;

		[Config]
		public static TintMode TintSource = TintMode.Accent;

		[Config]
		public static Color TintColor = ColorHex.parse(ThemeConfig.kDefaultTint);

		[Config]
		public static bool[] SlotOverride = new bool[ThemeSlots.kCount];

		[Config]
		public static Color[] SlotColor = new Color[ThemeSlots.kCount];

		[Config]
		public static BackdropMode BackgroundMode = BackdropMode.Solid;

		[Config]
		public static BackdropFit BackgroundFit = BackdropFit.Cover;

		[Config]
		public static string BackgroundImage = string.Empty;

		[Config]
		public static Color BackgroundTint = ColorMath.kWhite;

		[Config]
		public static float BackgroundDim = ThemeConfig.kDefaultDim;

		[Config]
		public static float MenuOpacity = 1f;

		[Config]
		public static float PanelOpacity = ThemeConfig.kPanelOpacity;

		[Config]
		public static float BlockOpacity = ThemeConfig.kBlockOpacity;

		internal static int bakeHash()
		{
			int hash = ThemeConfig.TacticalHeaders ? 1 : 0;

			hash = ThemeConfig.mixInt(hash, (int)ThemeConfig.BackgroundMode);
			hash = ThemeConfig.mixInt(hash, (int)ThemeConfig.TintSource);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.SurfaceTint);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.SurfaceContrast);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.Brightness);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.BorderStrength);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.AccentIntensity);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.TextBrightness);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.PanelOpacity);
			hash = ThemeConfig.mixFloat(hash, ThemeConfig.BlockOpacity);
			hash = ThemeConfig.mixColor(hash, ThemeConfig.TintColor);

			int slots = FastMath.min(ThemeConfig.SlotOverride.Length, ThemeConfig.SlotColor.Length);
			for (int i = 0; i < slots; i++)
			{
				if (!ThemeConfig.SlotOverride[i])
					continue;

				hash = ThemeConfig.mixColor(ThemeConfig.mixInt(hash, i), ThemeConfig.SlotColor[i]);
			}
			return hash;
		}

		private static int mixFloat(int hash, float value) => unchecked((hash * ThemeConfig.kHashMix) ^ value.GetHashCode());
		private static int mixColor(int hash, Color value) => ThemeConfig.mixFloat(ThemeConfig.mixFloat(ThemeConfig.mixFloat(ThemeConfig.mixFloat(hash, value.r), value.g), value.b), value.a);
		private static int mixInt(int hash, int value) => unchecked((hash * ThemeConfig.kHashMix) ^ value);
	}
}
