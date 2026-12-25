using System.Collections.Generic;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		internal static class InfoLayout
		{
			internal const float kRowHeight = 22f;
			internal const float kRowAdvance = 24f;
			// verdana line box is 1.215 em so 14px needs 18
			internal const float kSubHeight = 18f;
			internal const float kSubAdvance = 22f;
			internal const float kSubGap = 14f;
			internal const float kLabelRatio = 0.44f;
			internal const float kValueGap = ThemeConstants.Space.kBase;
			internal const float kStackedAdvance = 20f;
			internal const float kStackedIndent = ThemeConstants.Space.kWide;
		}

		internal static class CountLine
		{
			internal const float kHeight = 20f;
			internal const float kAdvance = 28f;
		}

		private const int kMarkupMax = 1 << 9;
		private const int kWidgetMax = 1 << 12;

		private static readonly Dictionary<(string prefix, int index), string> kIndexedIds = new Dictionary<(string prefix, int index), string>();
		private static readonly EvictingCache<(int block, string prefix, string label, int occurrence), string> kWidgetIds = new EvictingCache<(int block, string prefix, string label, int occurrence), string>(Widgets.kWidgetMax);
		private static readonly Dictionary<(int block, string prefix, string label), int> kOccurrences = new Dictionary<(int block, string prefix, string label), int>();
		private static readonly EvictingCache<(int count, string noun, string inner, string trailing), string> kCountLines = new EvictingCache<(int count, string noun, string inner, string trailing), string>(Widgets.kMarkupMax);

		internal static string indexedId(string prefix, int index)
		{
			(string, int) key = (prefix, index);
			if (Widgets.kIndexedIds.TryGetValue(key, out string id))
				return id;

			id = $"{prefix}{index}";
			Widgets.kIndexedIds[key] = id;
			return id;
		}

		internal static void resetOccurrences() => Widgets.kOccurrences.Clear();

		internal static float infoHeight(float w, string value) => Widgets.fitsInline(w, value) ? InfoLayout.kRowAdvance : InfoLayout.kStackedAdvance + Widgets.stackedHeight(w, value);

		internal static void infoAt(ref float y, float x, float w, string label, string value)
		{
			if (Widgets.fitsInline(w, value))
			{
				UiText.pair(RectMath.create(x, y, w, InfoLayout.kRowHeight), label, value, InfoLayout.kLabelRatio, InfoLayout.kValueGap, Theme.label, Theme.valueLabel);

				y += InfoLayout.kRowAdvance;
				return;
			}
			UiText.fittedLabel(RectMath.create(x, y, w, InfoLayout.kRowHeight), UiText.bold(label), Theme.label, TextAnchor.MiddleLeft);

			y += InfoLayout.kStackedAdvance;

			float valueH = Widgets.stackedHeight(w, value);
			UiText.alignedLabel(RectMath.create(x + InfoLayout.kStackedIndent, y, Widgets.stackedWidth(w), valueH), value, UiText.wrapStyle(Theme.valueLabel), TextAnchor.MiddleLeft);

			y += valueH;
		}

		internal static void drawInfo(ref float y, float w, string label, string value, string tooltip = null)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kInfo, label);

			float screenY = MenuHost.m_blockOffset.y + y;

			float start = screenY;

			Widgets.infoAt(ref screenY, MenuHost.m_blockOffset.x, w, label, value);
			if (tooltip != null && Gui.enabled)
				MenuHost.hoverTooltip(RectMath.create(MenuHost.m_blockOffset.x, start, w, screenY - start), tooltip);

			y += screenY - start;
			Widgets.endRow(ref y, ref row);
		}

		internal static void drawSubhead(ref float y, float w, string text, string tooltip = null)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kSubHeader, null);

			// the gap splits a subsection from the rows above but a block that opens on one needs none
			if (y > 0f)
				y += InfoLayout.kSubGap;

			float screenY = MenuHost.m_blockOffset.y + y;
			Widgets.subheadAt(ref screenY, MenuHost.m_blockOffset.x, w, text, tooltip);

			y += InfoLayout.kSubAdvance;
			Widgets.endRow(ref y, ref row);
		}

		internal static void subheadAt(ref float y, float x, float w, string text, string tooltip = null)
		{
			Rect rect = RectMath.create(x, y, w, InfoLayout.kSubHeight);
			MenuHost.hoverTooltip(rect, tooltip);

			Widgets.subgroupHeader(rect, text);

			y += InfoLayout.kSubAdvance;
		}

		internal static void countLine(ref float y, float x, float w, int count, string noun, string innerSuffix = "", string trailing = "", TextAnchor anchor = TextAnchor.MiddleLeft)
		{
			UiText.fittedLabel(RectMath.create(x, y, w, CountLine.kHeight), Widgets.countText(count, noun, innerSuffix, trailing), Theme.label, anchor);

			y += CountLine.kAdvance;
		}

		internal static void drawFaded(Rect rect, Texture texture, float alpha)
		{
			Color prev = Gui.color;
			Gui.color = ColorMath.fade(prev, alpha);
			Gui.drawSnapped(rect, texture);
			Gui.color = prev;
		}

		private static int nextOccurrence(string prefix, string label)
		{
			(int, string, string) occurrenceKey = (MenuHost.m_block, prefix, label);
			Widgets.kOccurrences.TryGetValue(occurrenceKey, out int occurrence);
			occurrence++;
			Widgets.kOccurrences[occurrenceKey] = occurrence;
			return occurrence;
		}

		private static string widgetId(string prefix, string label)
		{
			int occurrence = Widgets.nextOccurrence(prefix, label);

			(int, string, string, int) cacheKey = (MenuHost.m_block, prefix, label, occurrence);
			if (Widgets.kWidgetIds.tryFind(cacheKey, out string id))
				return id;

			id = occurrence == 1 ? $"{prefix}:{MenuHost.m_block}:{label}" : $"{prefix}:{MenuHost.m_block}:{label}#{occurrence}";
			Widgets.kWidgetIds.set(cacheKey, id);
			return id;
		}

		private static GUIStyle labelStyle(bool hovered) => hovered ? Theme.labelHover : Theme.label;

		private static bool hoverRow(Rect rowRect, string tooltip)
		{
			bool hovered = Widgets.hovering(rowRect);

			if (Gui.enabled)
				MenuHost.hoverTooltip(rowRect, tooltip);
			return hovered;
		}

		private static void subgroupHeader(Rect rect, string text)
		{
			if (!Gui.repainting)
				return;

			UiText.fittedLabel(rect, UiText.subgroup(text), Theme.subHeader, TextAnchor.MiddleLeft);
		}

		private static bool fitsInline(float w, string value)
		{
			if (string.IsNullOrEmpty(value))
				return true;

			return value.IndexOf('\n') < 0 && UiText.measuredWidth(Theme.valueLabel, value) <= w * (1f - InfoLayout.kLabelRatio) - InfoLayout.kValueGap;
		}

		private static float stackedWidth(float w) => FastMath.max(0f, w - InfoLayout.kStackedIndent);
		private static float stackedHeight(float w, string value) => FastMath.max(InfoLayout.kRowHeight, UiText.measuredHeight(UiText.wrapStyle(Theme.valueLabel), value, Widgets.stackedWidth(w)));

		private static string countText(int count, string noun, string innerSuffix, string trailing)
		{
			(int, string, string, string) key = (count, noun, innerSuffix, trailing);
			if (Widgets.kCountLines.tryFind(key, out string cached))
				return cached;

			string plural = count != 1 ? "s" : string.Empty;

			string text = $"<b>{count}</b> <color={Theme.Hex.kTextSecondary}>{noun}{plural}{innerSuffix}</color>{trailing}";
			Widgets.kCountLines.set(key, text);
			return text;
		}
	}
}
