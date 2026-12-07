using System.Collections.Generic;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		private static class CycleLayout
		{
			internal const float kLabelGap = 12f;
			internal const float kRowPad = 8f;
			internal const float kStatusPad = 8f;
		}

		private static class HintLayout
		{
			internal const float kNotePad = 8f;
			internal const float kNoteGap = 10f;
		}

		private const float kMultiCheck = 14f;
		private const float kMultiGap = 6f;
		private const float kMultiLeft = 10f;
		private const int kNeutralState = 0;

		private static readonly Dictionary<int, string> kSelectedCounts = new Dictionary<int, string>();

		internal static string m_multiId;
		internal static string m_multiAnim;
		private static string[] m_multiChecks;
		private static Rect m_multiAnchor;
		private static Vector2 m_multiOffset;
		private static string[] m_multiOptions;
		private static bool[] m_multiValues;
		private static OptionHint[] m_multiHints;
		private static int m_multiToggled = -1;
		private static int m_multiFrame = -1;
		private static bool m_multiFresh;
		private static bool m_multiUp;
		private static int[] m_cycleStates;
		private static string[] m_cycleLabels;
		private static bool m_multiCycle;

		internal static OptionHint[] tooltipHints(string[] tooltips) => RowTable.column(tooltips, Widgets.tooltipHint);

		internal static void closeMulti()
		{
			if (Widgets.m_multiAnim == null)
				return;

			MenuAnimation.close(Widgets.m_multiAnim);

			Widgets.m_multiId = null;
			Widgets.m_multiToggled = -1;
			Widgets.m_multiFresh = false;
		}

		internal static void snapMulti()
		{
			if (Widgets.m_multiAnim != null)
				MenuAnimation.snapClose(Widgets.m_multiAnim);

			Widgets.clearMulti();
			Widgets.m_multiFrame = -1;
		}

		internal static void readMulti(Rect viewRect, Vector2 scrollOffset)
		{
			if (Widgets.m_multiId == null)
				return;

			bool interactive = !MenuAnimation.closing(Widgets.m_multiAnim);

			Rect popupRect = Widgets.multiRect(viewRect, scrollOffset);
			if (interactive && MenuHost.mouseDown0)
			{
				if (RectMath.contains(popupRect, MenuHost.mousePosition))
				{
					int index = Widgets.rowAt(popupRect, MenuHost.mousePosition.y);
					bool valid = index >= 0 && index < Widgets.m_multiOptions.Length && Widgets.m_multiFrame != Gui.frameCount;
					if (valid)
					{
						if (Widgets.m_multiCycle)
							Widgets.applyCycle(index);
						else
						{
							Widgets.m_multiToggled = index;
							Widgets.m_multiFrame = Gui.frameCount;
						}
					}
				}
				else if (!Widgets.m_multiFresh)
				{
					Widgets.closeMulti();
					Widgets.m_dropdownFrame = Gui.frameCount;
				}
			}

			if (!Gui.repainting)
				return;

			Widgets.m_multiFresh = false;
		}

		internal static void multiPopup(Rect viewRect, Vector2 scrollOffset)
		{
			string animId = Widgets.m_multiAnim;
			if (animId == null)
				return;

			if (!MenuAnimation.sheetShown(animId, Widgets.m_multiId != null, out bool interactive))
			{
				Widgets.clearMulti();
				return;
			}

			if (Widgets.m_multiOptions == null)
				return;

			if (Widgets.m_multiCycle)
			{
				if (Widgets.m_cycleStates == null || Widgets.m_cycleLabels == null)
					return;
			}
			else if (Widgets.m_multiValues == null)
				return;

			string keyId = Widgets.m_multiId ?? animId;

			Rect popupRect = Widgets.multiRect(viewRect, scrollOffset);
			using (MenuAnimation.beginReveal(animId, popupRect, Widgets.m_multiUp))
			{
				Theme.drawSheet(popupRect);

				if (Widgets.m_multiCycle)
				{
					Widgets.drawCycles(popupRect, interactive);
					return;
				}

				Widgets.syncChecks(keyId, Widgets.m_multiOptions.Length);

				int animHash = animId.GetHashCode();
				for (int i = 0; i < Widgets.m_multiOptions.Length; i++)
				{
					Rect itemRect = Widgets.popupRow(popupRect, i);

					OptionHint hint = Widgets.hintAt(i);

					bool hovered = interactive && RectMath.contains(itemRect, MenuHost.mousePosition);
					if (hovered)
						MenuHost.showTooltip(hint.m_tooltip);

					// hover bg must land before the checkbox or it paints on top of it
					Widgets.drawItem(itemRect, unchecked(animHash * Widgets.kKeyMix) ^ i, hovered, false);

					Rect checkRect = RectMath.create(RectMath.x(itemRect) + Widgets.kMultiGap, RectMath.y(itemRect) + LayoutMath.centerOffset(MenuHost.kItemH, Widgets.kMultiCheck), Widgets.kMultiCheck, Widgets.kMultiCheck);
					MenuAnimation.drawCheckbox(checkRect, i < Widgets.m_multiValues.Length && Widgets.m_multiValues[i], hovered, Widgets.m_multiChecks[i]);

					float labelX = RectMath.xMax(checkRect) + Widgets.kMultiGap - Widgets.kMultiLeft;

					float labelRight = RectMath.xMax(itemRect);

					Color prevColor = Gui.color;
					if (hint.m_inactive)
						Gui.color = ColorMath.fade(prevColor, ThemeConstants.Chrome.kInactiveAlpha);

					if (!string.IsNullOrEmpty(hint.m_note))
					{
						float noteW = UiText.measuredWidth(Theme.valueLabel, hint.m_note);

						float noteX = RectMath.xMax(itemRect) - HintLayout.kNotePad - noteW;

						labelRight = noteX - HintLayout.kNoteGap;

						UiText.fittedLabel(RectMath.create(noteX, RectMath.y(itemRect), noteW, MenuHost.kItemH), hint.m_note, Theme.valueLabel, TextAnchor.MiddleLeft);
					}
					UiText.fittedLabel(RectMath.create(labelX, RectMath.y(itemRect), FastMath.max(0f, labelRight - labelX), MenuHost.kItemH), Widgets.m_multiOptions[i], Theme.dropdownItem, TextAnchor.MiddleLeft);

					Gui.color = prevColor;
				}
			}
		}

		internal static bool[] drawMulti(ref float y, float w, string label, string[] options, bool[] selected, float reserveRight = 0f, bool requireOne = false, string tooltip = null, OptionHint[] hints = null)
		{
			if (requireOne)
				Widgets.keepOne(selected);

			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kMultiSelect, label);

			Rect buttonRect = Widgets.dropdownLabel(y, w, label, options, reserveRight, tooltip, out float buttonW, out float anchorX);
			Widgets.multiButton(buttonRect, Widgets.widgetId("ms", label), anchorX, y, buttonW, options, selected, requireOne, hints);

			y += MenuHost.kFieldH + Widgets.kFieldGap;
			Widgets.endRow(ref y, ref row);
			return selected;
		}

		internal static bool toggleCycle(ref float y, float w, bool value, string label, string[] options, int[] states, string[] stateLabels, string tooltip = null)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kToggle, label);

			float offsetX = MenuHost.m_blockOffset.x;

			float offsetY = MenuHost.m_blockOffset.y;

			float buttonW = FastMath.clamp(Widgets.measureOptions(options), MenuHost.kDropdownW, w * DropdownLayout.kInlineShare);

			bool render = Widgets.inlineReveal(label, value, out float reveal);

			float reserveRight = render ? buttonW : 0f;

			float preY = y;

			value = Widgets.drawToggle(ref y, w, value, label, reserveRight, tooltip);
			if (!render)
			{
				Widgets.endRow(ref y, ref row);
				return value;
			}

			Widgets.beginReveal(reveal, value, out Color prevColor, out bool prevEnabled);

			float dropX = offsetX + w - buttonW;

			float anchorX = dropX - offsetX;

			Rect buttonRect = RectMath.create(dropX, offsetY + preY, buttonW, MenuHost.kFieldH);

			string id = Widgets.widgetId("cyms", label);
			if (!value && Widgets.m_multiId == id)
				Widgets.closeMulti();

			bool open = Widgets.m_multiId == id;
			if (open)
				Widgets.syncCycle(anchorX, preY, buttonW, options, states, stateLabels);

			GUIStyle style = open ? Theme.dropdownOpen : Theme.dropdownButton;
			if (Widgets.scaledButton(buttonRect, Widgets.dropdownCaption(Widgets.formatCycle(states)), style, MenuHost.scrollMouse))
			{
				if (open)
					Widgets.closeMulti();
				else
					Widgets.openCycle(id, anchorX, preY, buttonW, options, states, stateLabels);
			}

			Widgets.endReveal(prevColor, prevEnabled);

			Widgets.endRow(ref y, ref row);
			return value;
		}

		private static OptionHint tooltipHint(string tooltip) => new OptionHint(false, null, tooltip);

		private static OptionHint hintAt(int index)
		{
			bool missing = Widgets.m_multiHints == null || index < 0 || index >= Widgets.m_multiHints.Length;
			if (missing)
				return default;

			return Widgets.m_multiHints[index];
		}

		private static string multiAnim(string id) => $"ms:{id}";

		private static void clearMulti()
		{
			Widgets.m_multiId = null;
			Widgets.m_multiAnim = null;
			Widgets.m_multiOptions = null;
			Widgets.m_multiValues = null;
			Widgets.m_multiHints = null;
			Widgets.m_cycleStates = null;
			Widgets.m_cycleLabels = null;
			Widgets.m_multiChecks = null;
			Widgets.m_multiCycle = false;
			Widgets.m_multiToggled = -1;
			Widgets.m_multiFresh = false;
		}

		private static void syncChecks(string keyId, int count)
		{
			if (Widgets.m_multiChecks != null && Widgets.m_multiChecks.Length == count)
				return;

			Widgets.m_multiChecks = new string[count];
			for (int i = 0; i < count; i++)
				Widgets.m_multiChecks[i] = $"ms:{keyId}:{i}";
		}

		private static void syncAnchor(float anchorX, float y, float buttonW, string[] options)
		{
			Widgets.m_multiAnchor = RectMath.create(anchorX, y, buttonW, MenuHost.kFieldH);
			Widgets.m_multiOffset = MenuHost.m_blockOffset;
			Widgets.m_multiOptions = options;
		}

		private static void markOpened(string id)
		{
			Widgets.m_multiId = id;
			Widgets.m_multiAnim = Widgets.multiAnim(id);
			Widgets.m_multiToggled = -1;
			Widgets.m_multiFresh = true;
			Widgets.m_multiChecks = null;

			MenuAnimation.noteOpened(Widgets.m_multiAnim);
		}

		private static void syncMulti(float anchorX, float y, float buttonW, string[] options, bool[] values, OptionHint[] hints = null)
		{
			Widgets.syncAnchor(anchorX, y, buttonW, options);
			Widgets.m_multiValues = values;
			Widgets.m_multiHints = hints;
			Widgets.m_cycleStates = null;
			Widgets.m_cycleLabels = null;
			Widgets.m_multiCycle = false;
		}

		private static void openMulti(string id, float anchorX, float y, float buttonW, string[] options, bool[] values, OptionHint[] hints = null)
		{
			Widgets.syncMulti(anchorX, y, buttonW, options, values, hints);
			Widgets.markOpened(id);
		}

		private static void syncCycle(float anchorX, float y, float buttonW, string[] options, int[] states, string[] stateLabels)
		{
			Widgets.syncAnchor(anchorX, y, buttonW, options);
			Widgets.m_multiValues = null;
			Widgets.m_multiHints = null;
			Widgets.m_cycleStates = states;
			Widgets.m_cycleLabels = stateLabels;
			Widgets.m_multiCycle = true;
		}

		private static void openCycle(string id, float anchorX, float y, float buttonW, string[] options, int[] states, string[] stateLabels)
		{
			Widgets.syncCycle(anchorX, y, buttonW, options, states, stateLabels);
			Widgets.markOpened(id);
		}

		private static string selectionSummary(int count, int total)
		{
			if (count == 0)
				return "None";

			return count == total ? "All" : Widgets.numberDisplay(Widgets.kSelectedCounts, count, " selected");
		}

		private static string formatMulti(bool[] selected, string[] options) => Widgets.selectionSummary(Widgets.countSelected(selected), options.Length);

		private static string formatCycle(int[] states)
		{
			int count = 0;
			foreach (int state in states)
			{
				if (state == Widgets.kNeutralState)
					continue;

				count++;
			}
			return Widgets.selectionSummary(count, states.Length);
		}

		private static void keepOne(bool[] selected)
		{
			if (!(selected != null && selected.Length > 0 && Widgets.countSelected(selected) == 0))
				return;

			selected[0] = true;
		}

		private static void multiButton(Rect buttonRect, string id, float anchorX, float y, float buttonW, string[] options, bool[] selected, bool requireOne, OptionHint[] hints)
		{
			bool open = Widgets.m_multiId == id;
			if (open)
				Widgets.syncMulti(anchorX, y, buttonW, options, selected, hints);

			GUIStyle style = open ? Theme.dropdownOpen : Theme.dropdownButton;
			if (Widgets.scaledButton(buttonRect, Widgets.dropdownCaption(Widgets.formatMulti(selected, options)), style, MenuHost.scrollMouse))
			{
				if (open)
					Widgets.closeMulti();
				else
					Widgets.openMulti(id, anchorX, y, buttonW, options, selected, hints);
			}

			if (Widgets.m_multiId != id || Widgets.m_multiToggled < 0)
				return;

			int index = Widgets.m_multiToggled;

			Widgets.m_multiToggled = -1;

			// a saved selection can be shorter than a table that grew since
			if (index >= selected.Length)
				return;

			bool wouldEmpty = requireOne && selected[index] && Widgets.countSelected(selected) <= 1;
			if (wouldEmpty)
				return;

			selected[index] = !selected[index];
		}

		private static void applyCycle(int index)
		{
			int count = Widgets.m_cycleLabels.Length;
			Widgets.m_cycleStates[index] = (Widgets.m_cycleStates[index] + 1) % count;
			Widgets.m_multiFrame = Gui.frameCount;
		}

		private static void drawCycles(Rect popupRect, bool interactive)
		{
			Color prevColor = Gui.color;

			float statusW = Widgets.statusWidth();

			float statusX = RectMath.xMax(popupRect) - CycleLayout.kStatusPad - statusW;

			float labelX = RectMath.x(popupRect) + CycleLayout.kRowPad;

			float labelW = FastMath.max(0f, statusX - CycleLayout.kLabelGap - labelX);

			int animHash = Widgets.m_multiAnim.GetHashCode();
			for (int i = 0; i < Widgets.m_multiOptions.Length; i++)
			{
				Rect itemRect = Widgets.popupRow(popupRect, i);

				bool hovered = interactive && RectMath.contains(itemRect, MenuHost.mousePosition);
				Widgets.drawItem(itemRect, unchecked(animHash * Widgets.kKeyMix) ^ i, hovered, false);

				int state = Widgets.m_cycleStates[i];

				bool neutral = state == Widgets.kNeutralState;
				if (neutral)
					Gui.color = ColorMath.fade(prevColor, ThemeConstants.Chrome.kInactiveAlpha);

				UiText.fittedLabel(RectMath.create(labelX, RectMath.y(itemRect), labelW, MenuHost.kItemH), Widgets.m_multiOptions[i], Theme.label, TextAnchor.MiddleLeft);
				UiText.fittedLabel(RectMath.create(statusX, RectMath.y(itemRect), statusW, MenuHost.kItemH), Widgets.m_cycleLabels[state], Theme.valueLabel, TextAnchor.MiddleLeft);

				Gui.color = prevColor;
			}
		}

		private static Rect multiRect(Rect viewRect, Vector2 scrollOffset)
		{
			float popupH = Widgets.popupHeight(Widgets.m_multiOptions.Length);

			float itemW = Widgets.m_multiCycle ? Widgets.measureCycles(Widgets.m_multiOptions) : Widgets.measureChecks(Widgets.m_multiOptions);

			float popupW = Widgets.popupWidth(RectMath.w(Widgets.m_multiAnchor), itemW);

			float popupX = RectMath.x(Widgets.m_multiAnchor) + Widgets.m_multiOffset.x - scrollOffset.x + RectMath.x(viewRect);

			float rawY = RectMath.yMax(Widgets.m_multiAnchor) + Widgets.m_multiOffset.y - scrollOffset.y + RectMath.y(viewRect) + DropdownLayout.kPopupY;

			Rect clamped = MenuHost.clampPopup(RectMath.create(popupX, rawY, popupW, popupH));
			Widgets.m_multiUp = RectMath.y(clamped) < rawY - DropdownLayout.kUpTolerance;
			return clamped;
		}

		private static float measureChecks(string[] options)
		{
			float prefix = Widgets.kMultiCheck + Widgets.kMultiGap * 2f;

			float widest = 0f;
			for (int i = 0; i < options.Length; i++)
			{
				float optionWidth = UiText.measuredWidth(Theme.dropdownItem, options[i]) + prefix;

				string note = Widgets.hintAt(i).m_note;
				if (!string.IsNullOrEmpty(note))
					optionWidth += HintLayout.kNoteGap + UiText.measuredWidth(Theme.valueLabel, note) + HintLayout.kNotePad;
				if (!(optionWidth > widest))
					continue;

				widest = optionWidth;
			}
			return widest + DropdownLayout.kPopupPad;
		}

		private static float statusWidth()
		{
			float widest = 0f;
			for (int i = 0; i < Widgets.m_cycleLabels.Length; i++)
			{
				float statusW = UiText.measuredWidth(Theme.valueLabel, Widgets.m_cycleLabels[i]);
				if (!(statusW > widest))
					continue;

				widest = statusW;
			}
			return widest;
		}

		private static float measureCycles(string[] options)
		{
			float widestLabel = 0f;
			foreach (string option in options)
			{
				float labelW = UiText.measuredWidth(Theme.label, option);
				if (!(labelW > widestLabel))
					continue;

				widestLabel = labelW;
			}
			return CycleLayout.kRowPad + widestLabel + CycleLayout.kLabelGap + Widgets.statusWidth() + CycleLayout.kStatusPad;
		}
	}
}
