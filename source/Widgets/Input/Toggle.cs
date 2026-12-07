using System.Collections.Generic;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private struct BoldEntry
		{
			internal GUIContent m_content;
			internal float m_width;
		}

		internal const float kFieldGap = ThemeConstants.Space.kSnug;
		internal const int kKeyMix = 397;
		private const float kToggleSize = 20f;
		private const float kToggleGap = 8f;
		private const float kToggleAdvance = 30f;
		private const float kToggleY = 1f;
		private const float kToggleSlack = 1f;
		private const float kInkTrail = 2f;

		private static readonly Dictionary<string, BoldEntry> kBoldLabels = new Dictionary<string, BoldEntry>();

		private static int m_boldVersion = -1;

		// bold label ink ends a slack plus its trailing bearing short of the width so the reader sees the box to label gap
		internal static float toggleGap => Widgets.kToggleGap - Widgets.kInkTrail;

		internal static bool drawToggle(ref float y, float w, bool value, string label, float reserveRight = 0f, string tooltip = null, bool disabled = false)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kToggle, label);
			value = Widgets.toggleCore(MenuHost.m_blockOffset.x, MenuHost.m_blockOffset.y + y, w, value, label, reserveRight, null, tooltip, disabled, out float rowH);
			y += rowH + (Widgets.kToggleAdvance - Widgets.kToggleSize);
			Widgets.endRow(ref y, ref row);
			return value;
		}

		internal static float toggleWidth(string label) => Widgets.kToggleSize + Widgets.kToggleGap + Widgets.boldLabel(label).m_width + Widgets.kToggleSlack;
		internal static float toggleTop(float y, float h) => y + LayoutMath.centerOffset(h, Widgets.kToggleSize) - Widgets.kToggleY;
		internal static bool toggleAt(float x, float y, float w, bool value, string label, string animId, string tooltip = null, bool disabled = false) => Widgets.toggleCore(x, y, w, value, label, 0f, animId, tooltip, disabled, out float rowH);

		internal static bool toggleColor(ref float y, float w, bool value, string label, string pickerId, ref Color color, string tooltip = null)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kToggle, label);

			float startY = y;

			bool render = Widgets.inlineReveal(label, value, out float reveal);
			value = Widgets.drawToggle(ref y, w, value, label, render ? MenuHost.kSwatchW : 0f, tooltip);
			if (!render)
			{
				Widgets.endRow(ref y, ref row);
				return value;
			}

			Widgets.beginReveal(reveal, value, out Color prevColor, out bool prevEnabled);

			ColorPicker.drawInline(pickerId, w - MenuHost.kSwatchW, startY, w, ref color);

			Widgets.endReveal(prevColor, prevEnabled);

			Widgets.endRow(ref y, ref row);
			return value;
		}

		internal static bool toggleDropdown(ref float y, float w, bool value, string label, string[] options, ref int styleIndex, string tooltip = null)
		{
			Color noColor = default;

			Color noSecondary = default;

			bool[] noSelection = null;
			return Widgets.toggleInline(ref y, w, ref value, label, null, ref noColor, null, ref noSecondary, options, ref styleIndex, ref noSelection, false, tooltip);
		}

		internal static bool toggleMultiSelectColor(ref float y, float w, bool value, string label, string pickerId, ref Color color, string[] options, ref bool[] selected, string tooltip = null, bool requireOne = false, OptionHint[] hints = null)
		{
			Color noSecondary = default;

			int noStyle = 0;
			return Widgets.toggleInline(ref y, w, ref value, label, pickerId, ref color, null, ref noSecondary, options, ref noStyle, ref selected, true, tooltip, requireOne, hints);
		}

		internal static bool toggleMultiSelect(ref float y, float w, bool value, string label, string[] options, ref bool[] selected, string tooltip = null, bool requireOne = false, OptionHint[] hints = null)
		{
			Color noColor = default;

			Color noSecondary = default;

			int noStyle = 0;
			return Widgets.toggleInline(ref y, w, ref value, label, null, ref noColor, null, ref noSecondary, options, ref noStyle, ref selected, true, tooltip, requireOne, hints);
		}

		internal static bool toggleDropdownColor(ref float y, float w, bool value, string label, string pickerId, ref Color color, string[] options, ref int styleIndex, string tooltip = null)
		{
			Color noSecondary = default;

			bool[] noSelection = null;
			return Widgets.toggleInline(ref y, w, ref value, label, pickerId, ref color, null, ref noSecondary, options, ref styleIndex, ref noSelection, false, tooltip);
		}

		internal static bool toggleDropdownColors(ref float y, float w, bool value, string label, string pickerId, ref Color color, string secondaryId, ref Color secondaryColor, string[] options, ref int styleIndex, string tooltip = null)
		{
			bool[] noSelection = null;
			return Widgets.toggleInline(ref y, w, ref value, label, pickerId, ref color, secondaryId, ref secondaryColor, options, ref styleIndex, ref noSelection, false, tooltip);
		}

		private static int countSelected(bool[] selected)
		{
			int count = 0;
			foreach (bool selectedItem in selected)
			{
				if (!selectedItem)
					continue;

				count++;
			}
			return count;
		}

		private static BoldEntry boldLabel(string label)
		{
			int version = Theme.layoutVersion;
			if (Widgets.m_boldVersion != version)
			{
				Widgets.kBoldLabels.Clear();

				Widgets.m_boldVersion = version;
			}

			if (Widgets.kBoldLabels.TryGetValue(label, out BoldEntry cached))
				return cached;

			BoldEntry entry;
			entry.m_content = new GUIContent($"<b>{label}</b>");
			entry.m_width = Theme.label.CalcSize(entry.m_content).x;
			Widgets.kBoldLabels[label] = entry;
			return entry;
		}

		private static void beginReveal(float reveal, bool value, out Color prevColor, out bool prevEnabled)
		{
			prevColor = Gui.color;
			prevEnabled = Gui.enabled;
			Gui.color = ColorMath.fade(prevColor, reveal);
			if (!value)
				Gui.enabled = false;
		}

		private static void endReveal(Color prevColor, bool prevEnabled)
		{
			Gui.enabled = prevEnabled;
			Gui.color = prevColor;
		}

		private static bool inlineReveal(string label, bool value, out float reveal)
		{
			string id = Widgets.widgetId("inlrev", label);
			if (value)
				MenuAnimation.noteRevealed(id);
			else
				MenuAnimation.close(id);

			reveal = MenuAnimation.alphaOf(id);

			bool render = value || MenuAnimation.shouldRender(id);
			if (!render)
				MenuAnimation.consumeClosed(id);
			return render;
		}

		private static bool toggleCore(float baseX, float baseY, float w, bool value, string label, float reserveRight, string animId, string tooltip, bool disabled, out float rowH)
		{
			Rect boxRect = RectMath.create(baseX, baseY + Widgets.kToggleY, Widgets.kToggleSize, Widgets.kToggleSize);

			bool scopeDisabled = !Gui.enabled;

			bool blocked = disabled || scopeDisabled;

			Widgets.beginDisabled(disabled);

			BoldEntry labelEntry = Widgets.boldLabel(label);

			GUIContent labelContent = labelEntry.m_content;

			float labelWidth = labelEntry.m_width;

			float maxW = FastMath.max(0f, w - Widgets.kToggleSize - Widgets.kToggleGap - reserveRight);

			bool wraps = labelWidth > maxW || label.IndexOf('\n') >= 0;

			GUIStyle labelStyle = wraps ? Theme.toggleWrap : Theme.toggleLabel;

			float labelW = wraps ? FastMath.min(labelWidth, maxW) : labelWidth;

			float labelH = wraps ? UiText.measuredHeight(labelStyle, label, labelContent, labelW) : Widgets.kToggleSize;
			rowH = FastMath.max(Widgets.kToggleSize, labelH);

			Rect labelRect = RectMath.create(baseX + Widgets.kToggleSize + Widgets.kToggleGap, baseY + Widgets.kToggleY, labelW, labelH);

			Rect clickRect = RectMath.create(baseX, baseY, Widgets.kToggleSize + Widgets.kToggleGap + labelW, rowH);

			bool rowHovered = !blocked && !Widgets.dragActive && RectMath.contains(clickRect, MenuHost.scrollMouse);

			if (!blocked)
				MenuHost.hoverTooltip(clickRect, tooltip);

			GUIStyle drawStyle = rowHovered ? (wraps ? Theme.wrapHover : Theme.toggleHover) : labelStyle;

			MenuAnimation.drawCheckbox(boxRect, value, rowHovered, animId ?? Widgets.widgetId("tgl", label));

			Gui.label(labelRect, labelContent, drawStyle);

			if (rowHovered && MenuHost.mouseDown0)
			{
				value = !value;
				UiLog.debug($"[Widgets.toggleCore] {label} = {(value ? "ON" : "OFF")}");
			}

			Widgets.endDisabled();
			return value;
		}

		private static bool toggleInline(ref float y, float w, ref bool value, string label, string pickerId, ref Color color, string secondaryId, ref Color secondaryColor, string[] options, ref int styleIndex, ref bool[] selected, bool multiSelect, string tooltip, bool requireOne = false, OptionHint[] hints = null)
		{
			// open the row before reading the block offset since a revealing row rebases it
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kToggle, label);

			float offsetX = MenuHost.m_blockOffset.x;

			float offsetY = MenuHost.m_blockOffset.y;

			bool colored = pickerId != null;

			bool secondary = colored && secondaryId != null;

			const float kSwatchGap = 6f;

			float secondaryReserve = secondary ? MenuHost.kSwatchW + kSwatchGap : 0f;

			float swatchReserve = colored ? MenuHost.kSwatchW + secondaryReserve : 0f;

			const float kInlineGap = 10f;

			float swatchGap = colored ? kInlineGap : 0f;

			float buttonW = FastMath.clamp(Widgets.measureOptions(options), MenuHost.kDropdownW, w * DropdownLayout.kInlineShare);

			bool render = Widgets.inlineReveal(label, value, out float reveal);

			float reserveRight = swatchReserve + (render ? buttonW + swatchGap : 0f);

			float preY = y;

			value = Widgets.drawToggle(ref y, w, value, label, reserveRight, tooltip);
			bool pinned = multiSelect && requireOne && value;
			if (pinned)
				Widgets.keepOne(selected);

			if (!render)
			{
				Widgets.endRow(ref y, ref row);
				return value;
			}

			Widgets.beginReveal(reveal, value, out Color prevColor, out bool prevEnabled);

			float dropX = offsetX + w - swatchReserve - swatchGap - buttonW;

			float anchorX = dropX - offsetX;

			Rect buttonRect = RectMath.create(dropX, offsetY + preY, buttonW, MenuHost.kFieldH);
			if (multiSelect)
			{
				string id = Widgets.widgetId("msi", label);
				if (!value && Widgets.m_multiId == id)
					Widgets.closeMulti();

				Widgets.multiButton(buttonRect, id, anchorX, preY, buttonW, options, selected, requireOne, hints);
			}
			else
			{
				string id = Widgets.widgetId("box", label);
				if (!value && Widgets.m_dropdownId == id)
					Widgets.closeDropdown();

				styleIndex = Widgets.dropdownButton(buttonRect, id, anchorX, preY, buttonW, options, styleIndex);
			}

			if (colored)
				ColorPicker.drawInline(pickerId, w - MenuHost.kSwatchW, preY, w, ref color, MenuHost.kSwatchW);

			if (secondary)
				ColorPicker.drawInline(secondaryId, w - MenuHost.kSwatchW - secondaryReserve, preY, w, ref secondaryColor, MenuHost.kSwatchW);

			Widgets.endReveal(prevColor, prevEnabled);

			Widgets.endRow(ref y, ref row);
			return value;
		}
	}
}
