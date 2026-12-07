using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private static class BarLayout
		{
			internal const float kHeight = 8f;
			internal const float kMinFill = 1f;
			internal const float kBusyFraction = 0.3f;
			internal const int kFillSalt = 0x9B0F;
		}

		internal static float barHeight => BarLayout.kHeight;

		internal static void drawProgress(string key, Rect area, float ratio, bool indeterminate)
		{
			Theme.drawBlock(area);

			Rect fill = indeterminate ? Widgets.busyRect(area) : Widgets.fillRect(key, area, ratio);
			if (RectMath.w(fill) < BarLayout.kMinFill)
				return;

			Theme.drawBox(fill, Theme.m_accent, ColorMath.kTransparent, Theme.cornerR, 0f);
		}

		private static Rect fillRect(string key, Rect area, float ratio)
		{
			int id = unchecked(key.GetHashCode() * Widgets.kKeyMix) ^ BarLayout.kFillSalt;

			float shown = MenuAnimation.displayed(id, FastMath.clamp01(ratio), false, RectMath.w(area));
			return RectMath.create(RectMath.x(area), RectMath.y(area), RectMath.w(area) * shown, RectMath.h(area));
		}

		private static Rect busyRect(Rect area)
		{
			float segmentW = RectMath.w(area) * BarLayout.kBusyFraction;
			return RectMath.create(RectMath.centerX(area) - segmentW * 0.5f, RectMath.y(area), segmentW, RectMath.h(area));
		}
	}
}
