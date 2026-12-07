using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private static class AccentLayout
		{
			internal const float kStripeInset = 2f;
			internal const float kTintAlpha = ThemeConstants.kAlphaSubtle;
		}

		internal static void rowAccent(Rect rowRect, Color accentColor) => Widgets.rowAccent(rowRect, accentColor, AccentLayout.kTintAlpha);

		internal static void rowAccent(Rect rowRect, Color accentColor, float tintAlpha)
		{
			Gui.fillRect(rowRect, ColorMath.withAlpha(accentColor, tintAlpha));

			Rect stripeSpan = RectMath.create(RectMath.x(rowRect), RectMath.y(rowRect) + AccentLayout.kStripeInset, RectMath.w(rowRect), RectMath.h(rowRect) - AccentLayout.kStripeInset * 2f);
			Gui.drawStroke(Gui.leftEdge(stripeSpan, ThemeConstants.Chrome.kStatusStripe), accentColor);
		}

		internal static void drawHighlight(Rect rowRect, float accentWidth = 0f)
		{
			Gui.fillRect(rowRect, Theme.kSelectionTint);

			if (!(accentWidth > 0f))
				return;

			Gui.drawStroke(Gui.leftEdge(rowRect, accentWidth), Theme.accentBar);
		}
	}
}
