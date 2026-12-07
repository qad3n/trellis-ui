using System;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private static class EmptyCard
		{
			internal const int kFadeSalt = 0x3AD3;
			internal const float kMinW = 240f;
			internal const float kMaxW = 380f;
			internal const float kSideInset = 80f;
			internal const float kPadX = 18f;
			internal const float kPadTop = 16f;
			internal const float kPadBot = 18f;
			internal const float kTitleH = 24f;
			internal const float kGap = 6f;
			internal const float kStripeH = 3f;
			internal const float kActionGap = 12f;
			internal const float kActionH = 28f;
			internal const float kActionW = 110f;
		}

		internal static void drawEmptyState(Rect area, string title, string message = null)
		{
			Color prev = Widgets.beginEmptyFade(title);

			Widgets.drawEmptyCard(area, title, message, 0f, false, out Rect cardRect, out float shift);

			Gui.color = prev;
		}

		internal static bool drawEmptyStateAction(Rect area, string title, string message, string actionLabel)
		{
			Color prev = Widgets.beginEmptyFade(title);

			float reservedH = EmptyCard.kActionGap + EmptyCard.kActionH;
			Widgets.drawEmptyCard(area, title, message, reservedH, false, out Rect cardRect, out float shift);

			float buttonY = RectMath.y(cardRect) + RectMath.h(cardRect) - EmptyCard.kPadBot - EmptyCard.kActionH;

			float buttonX = RectMath.x(cardRect) + (RectMath.w(cardRect) - EmptyCard.kActionW) * 0.5f;

			bool clicked = Widgets.scrollButton(RectMath.create(buttonX, buttonY, EmptyCard.kActionW, EmptyCard.kActionH), actionLabel, Theme.button);

			Gui.color = prev;
			return clicked;
		}

		// no card behind it, the content sits centred in the area it is handed and the caller draws the row of actions inside the fade
		internal static void drawEmptyStateRow(Rect area, string title, string message, float actionsH, Action<Rect> drawActions)
		{
			Color prev = Widgets.beginEmptyFade(title);

			try
			{
				Widgets.drawEmptyCard(area, title, message, Widgets.emptyActionsReserve(actionsH), true, out Rect cardRect, out float shift);
				if (actionsH <= 0f || drawActions == null)
					return;

				float rowY = RectMath.y(cardRect) + shift + Widgets.emptyStateHeight(RectMath.w(area), message, actionsH) - EmptyCard.kPadBot - actionsH;
				drawActions(RectMath.create(RectMath.x(cardRect) + EmptyCard.kPadX, rowY, RectMath.w(cardRect) - EmptyCard.kPadX * 2f, actionsH));
			}
			finally
			{
				Gui.color = prev;
			}
		}

		// a filling card is as wide as its area
		internal static float emptyStateInnerWidth(float areaW) => areaW - EmptyCard.kPadX * 2f;

		// the area width at which a filling card is wide enough for a row of actions of this width
		internal static float emptyStateWidth(float actionsW) => FastMath.max(EmptyCard.kMinW, actionsW + EmptyCard.kPadX * 2f);

		internal static float emptyStateHeight(float areaW, string message, float actionsH)
		{
			float messageH = string.IsNullOrEmpty(message) ? 0f : EmptyCard.kGap + UiText.measuredHeight(UiText.wrapStyle(Theme.valueLabel), message, Widgets.emptyStateInnerWidth(areaW));
			return EmptyCard.kPadTop + EmptyCard.kTitleH + messageH + Widgets.emptyActionsReserve(actionsH) + EmptyCard.kPadBot;
		}

		private static float emptyActionsReserve(float actionsH) => actionsH > 0f ? EmptyCard.kActionGap + actionsH : 0f;
		private static float emptyCardWidth(float areaW) => FastMath.clamp(areaW - EmptyCard.kSideInset, EmptyCard.kMinW, FastMath.min(EmptyCard.kMaxW, areaW));

		private static Color beginEmptyFade(string title)
		{
			Color prev = Gui.color;

			float alpha = MenuAnimation.fadeAlpha(unchecked(title.GetHashCode() * Widgets.kKeyMix) ^ EmptyCard.kFadeSalt);
			Gui.color = ColorMath.fade(prev, alpha);
			return prev;
		}

		// fill takes the whole area with no card behind the content and centres it, shift is how far the content moved down
		private static void drawEmptyCard(Rect area, string title, string message, float extraH, bool fill, out Rect cardRect, out float shift)
		{
			float cardW = fill ? RectMath.w(area) : Widgets.emptyCardWidth(RectMath.w(area));

			float innerW = cardW - EmptyCard.kPadX * 2f;

			// a wrapping copy so the shared value style is never flipped mid pass
			GUIStyle messageStyle = UiText.wrapStyle(Theme.valueLabel);

			bool anyMessage = !string.IsNullOrEmpty(message);

			float messageH = anyMessage ? UiText.measuredHeight(messageStyle, message, innerW) : 0f;

			float naturalH = EmptyCard.kPadTop + EmptyCard.kTitleH + (anyMessage ? EmptyCard.kGap + messageH : 0f) + extraH + EmptyCard.kPadBot;

			float cardH = fill ? FastMath.max(naturalH, RectMath.h(area)) : naturalH;

			shift = (cardH - naturalH) * 0.5f;

			float cardX = RectMath.x(area) + (RectMath.w(area) - cardW) * 0.5f;

			float cardY = fill ? RectMath.y(area) : RectMath.y(area) + FastMath.max(0f, (RectMath.h(area) - cardH) * 0.5f);
			cardRect = RectMath.create(cardX, cardY, cardW, cardH);
			if (!fill)
			{
				Theme.drawBlockBg(cardRect);
				Theme.drawTopAccent(cardRect, Theme.accentBar, 0f, EmptyCard.kStripeH);
			}

			float textY = cardY + shift + EmptyCard.kPadTop;
			UiText.alignedLabel(RectMath.create(cardX + EmptyCard.kPadX, textY, innerW, EmptyCard.kTitleH), title, Theme.title, TextAnchor.MiddleCenter);

			if (!anyMessage)
				return;

			textY += EmptyCard.kTitleH + EmptyCard.kGap;
			UiText.alignedLabel(RectMath.create(cardX + EmptyCard.kPadX, textY, innerW, messageH), message, messageStyle, TextAnchor.UpperCenter);
		}
	}
}
