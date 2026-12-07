using System;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private static class SelectLayout
		{
			internal const float kH = 42f;
			internal const float kCompactH = 28f;
			internal const float kPadX = 10f;
			internal const float kTopPad = 4f;
			internal const float kTitleH = 18f;
			internal const float kDetailH = 16f;
			internal const float kChipGap = 8f;
			// the title keeps at least this much room before chips stop being added
			internal const float kTitleMin = 80f;
			internal const int kMaxVisible = 6;
			internal const int kMaxCompact = 8;
		}

		private static readonly Func<int, float> kSelectHeight = _ => SelectLayout.kH;
		private static readonly Func<int, float> kCompactHeight = _ => SelectLayout.kCompactH;
		private static readonly Action<int, Rect, float> kSelectDraw = Widgets.selectAt;

		// the list draws inside a clip so the row callback reads what it needs from here
		private static Func<int, SelectItem> m_selectItems;
		private static string[] m_selectChips;
		private static int m_selectSelected;
		private static bool m_selectCompact;

		// a compact list drops the detail line
		internal static int drawSelect(ref float y, float w, ref ScrollState scroll, int count, int selected, Func<int, SelectItem> items, string[] chips, bool compact, out int toggled)
		{
			toggled = -1;
			if (count == 0)
				return -1;

			Widgets.m_selectItems = items;
			Widgets.m_selectChips = chips;
			Widgets.m_selectSelected = selected;
			Widgets.m_selectCompact = compact;

			int clicked = Widgets.drawPane(ref y, w, Widgets.paneMax(compact), ref scroll, count, compact ? Widgets.kCompactHeight : Widgets.kSelectHeight, Widgets.kSelectDraw, out int hovered);

			Widgets.m_selectItems = null;
			if (clicked < 0 || clicked >= count)
				return -1;

			// the switch column takes the click instead of the row
			if (MenuHost.scrollMouse.x < MenuHost.m_blockOffset.x + SelectLayout.kPadX + Widgets.kToggleSize + Widgets.kToggleGap * 0.5f)
			{
				toggled = clicked;
				return -1;
			}
			return clicked;
		}

		// keeps a row the code just picked inside the visible window
		internal static void revealSelect(ref ScrollState scroll, int count, int index, bool compact)
		{
			if (index < 0 || index >= count)
				return;

			float rowH = compact ? SelectLayout.kCompactH : SelectLayout.kH;

			float paneH = FastMath.min(count * (rowH + ListLayout.kRowGap) - ListLayout.kRowGap, Widgets.paneMax(compact));

			float top = index * (rowH + ListLayout.kRowGap);
			if (top < scroll.m_position.y)
				scroll.m_position.y = top;
			else if (top + rowH > scroll.m_position.y + paneH)
				scroll.m_position.y = top + rowH - paneH;
		}

		private static float paneMax(bool compact)
		{
			if (compact)
				return SelectLayout.kMaxCompact * (SelectLayout.kCompactH + ListLayout.kRowGap) - ListLayout.kRowGap;

			return SelectLayout.kMaxVisible * (SelectLayout.kH + ListLayout.kRowGap) - ListLayout.kRowGap;
		}

		// rects here are clip local
		private static void selectAt(int index, Rect rowRect, float contentW)
		{
			SelectItem item = Widgets.m_selectItems(index);

			float x = RectMath.x(rowRect);

			float top = RectMath.y(rowRect);

			float rowH = RectMath.h(rowRect);
			if (index == Widgets.m_selectSelected)
				Widgets.drawHighlight(rowRect, ThemeConstants.Chrome.kAccentLine);

			Rect switchRect = RectMath.create(x + SelectLayout.kPadX, top + (rowH - Widgets.kToggleSize) * 0.5f, Widgets.kToggleSize, Widgets.kToggleSize);
			MenuAnimation.drawCheckbox(switchRect, item.m_enabled, RectMath.contains(switchRect, Widgets.listMouse), item.m_animId);

			float textX = RectMath.xMax(switchRect) + Widgets.kToggleGap;

			float rightX = x + contentW - SelectLayout.kPadX;

			// dimmed rather than disabled because a disabled scope would shift every widget id after the list
			Color prevColor = Gui.color;
			if (!item.m_enabled)
				Gui.color = ColorMath.fade(prevColor, ThemeConstants.Chrome.kInactiveAlpha);

			float titleTop = Widgets.m_selectCompact ? top + (rowH - SelectLayout.kTitleH) * 0.5f : top + SelectLayout.kTopPad;

			float chipsLeft = Widgets.m_selectChips == null ? rightX + SelectLayout.kChipGap : Widgets.rowChips(rightX, titleTop, Widgets.m_selectChips, item.m_chipMask, textX + SelectLayout.kTitleMin);
			UiText.fittedLabel(RectMath.create(textX, titleTop, chipsLeft - SelectLayout.kChipGap - textX, SelectLayout.kTitleH), item.m_title, Theme.label, TextAnchor.MiddleLeft);
			if (!Widgets.m_selectCompact)
				UiText.fittedLabel(RectMath.create(textX, top + SelectLayout.kTopPad + SelectLayout.kTitleH, rightX - textX, SelectLayout.kDetailH), item.m_detail, Theme.valueLabel, TextAnchor.MiddleLeft);

			Gui.color = prevColor;
		}

		// returns the left edge the right aligned chips reached
		private static float rowChips(float rightX, float chipY, string[] chips, int mask, float minLeft)
		{
			float x = rightX;
			for (int i = chips.Length - 1; i >= 0; i--)
			{
				if ((mask & (1 << i)) == 0)
					continue;
				if (x - Badges.width(chips[i]) < minLeft)
					break;

				x = Badges.draw(x, chipY, chips[i], Theme.m_accent, true);
			}
			return x;
		}
	}
}
