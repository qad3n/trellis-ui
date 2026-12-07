using UnityEngine;

namespace Trellis
{
	internal static class Backdrop
	{
		private static Texture2D m_texture;
		private static ImagePreview m_preview;
		private static Vector2 m_imageSize;
		private static string m_loadedName;
		private static bool m_loadAttempted;
		private static bool m_loadedLinear;
		private static string m_status = string.Empty;

		internal static string status => string.IsNullOrEmpty(Backdrop.m_status) ? UiImages.hint : Backdrop.m_status;

		internal static Color backdropColor
		{
			get
			{
				if (!Backdrop.active)
					return Theme.Surfaces.m_base;

				return Backdrop.dimmed(Backdrop.m_preview.mean);
			}
		}

		internal static ImagePreview preview => Backdrop.active ? Backdrop.m_preview : null;
		private static bool active => ThemeConfig.BackgroundMode == BackdropMode.Image && Live.alive(Backdrop.m_texture);
		private static Color scrim => ColorMath.rgba(0f, 0f, 0f, Backdrop.scrimAlpha);
		private static Color dimmedTint => ColorMath.withAlpha(GraphicsInfo.guiOver(Backdrop.scrim, ColorMath.withAlpha(ThemeConfig.BackgroundTint, 1f)), ThemeConfig.BackgroundTint.a);
		private static float scrimAlpha => FastMath.clamp(ThemeConfig.BackgroundDim, ThemeConfig.Limits.kMinDim, ThemeConfig.Limits.kMaxDim);

		// what the window shows at a gui point including the image letterbox
		internal static Color backdropAt(Rect windowRect, float x, float y)
		{
			if (!Backdrop.active)
				return Theme.Surfaces.m_base;

			Rect image = Theme.windowInner(windowRect);

			Vector2 box = VectorMath.v2(RectMath.w(image), RectMath.h(image));

			Vector2 shown = Backdrop.shownSize(box);
			if (shown.x <= 0f || shown.y <= 0f)
				return Backdrop.backdropColor;

			float u = (x - RectMath.x(image) - LayoutMath.centerOffset(box.x, shown.x)) / shown.x;

			float v = 1f - (y - RectMath.y(image) - LayoutMath.centerOffset(box.y, shown.y)) / shown.y;
			bool outside = u < 0f || u > 1f || v < 0f || v > 1f;
			if (outside)
				return GraphicsInfo.guiOver(Backdrop.scrim, Theme.Surfaces.m_base);

			return Backdrop.dimmed(Backdrop.m_preview.sample(u, v));
		}

		internal static void invalidate() => Backdrop.m_loadAttempted = false;

		internal static void cleanup()
		{
			Textures.destroy(ref Backdrop.m_texture);

			Backdrop.m_preview = null;

			Backdrop.m_loadedName = null;
			Backdrop.m_loadAttempted = false;
		}

		internal static bool draw(Rect rect)
		{
			Backdrop.load();

			if (!Backdrop.active)
				return false;
			if (!Gui.repainting)
				return true;

			// the dim is folded into each layer so the window fades as one surface instead of a stack
			if (ThemeConfig.BackgroundFit == BackdropFit.Fit)
				Theme.fillWindow(rect, GraphicsInfo.guiOver(Backdrop.scrim, Theme.Surfaces.m_base));

			Theme.drawImage(rect, Backdrop.m_texture, Backdrop.scaleMode(), Backdrop.dimmedTint);
			return true;
		}

		private static Color dimmed(Color texel)
		{
			Color tinted = ColorMath.modulate(texel, GraphicsInfo.shaderColor(ThemeConfig.BackgroundTint));

			Color image = ColorMath.withAlpha(GraphicsInfo.fromTexel(tinted), 1f);
			return GraphicsInfo.guiOver(Backdrop.scrim, image);
		}

		private static Vector2 shownSize(Vector2 box)
		{
			switch (ThemeConfig.BackgroundFit)
			{
				case BackdropFit.Fit:
					return FitMath.contain(box, Backdrop.m_imageSize);

				case BackdropFit.Stretch:
					return box;

				default:
					return FitMath.cover(box, Backdrop.m_imageSize);
			}
		}

		private static void load()
		{
			if (ThemeConfig.BackgroundMode != BackdropMode.Image)
				return;
			bool loaded = Backdrop.m_loadAttempted && Backdrop.m_loadedName == ThemeConfig.BackgroundImage && Backdrop.m_loadedLinear == GraphicsInfo.linearTextures;
			if (loaded)
				return;

			Backdrop.m_loadAttempted = true;
			Backdrop.m_loadedName = ThemeConfig.BackgroundImage;
			Backdrop.m_loadedLinear = GraphicsInfo.linearTextures;
			Backdrop.load(Backdrop.m_loadedName);
		}

		private static void load(string name)
		{
			Textures.destroy(ref Backdrop.m_texture);
			if (UiImages.tryLoad(name, TextureWrapMode.Clamp, Backdrop.m_loadedLinear, out Backdrop.m_texture, out Backdrop.m_status, out Backdrop.m_preview))
				Backdrop.m_imageSize = VectorMath.v2(Backdrop.m_texture.width, Backdrop.m_texture.height);
		}

		private static ScaleMode scaleMode()
		{
			switch (ThemeConfig.BackgroundFit)
			{
				case BackdropFit.Fit:
					return ScaleMode.ScaleToFit;

				case BackdropFit.Stretch:
					return ScaleMode.StretchToFill;

				default:
					return ScaleMode.ScaleAndCrop;
			}
		}
	}
}
