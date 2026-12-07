using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Trellis
{
	// unity TextEditor keys state to draw order control ids which is where the Substring throw came from
	internal static class FieldEditor
	{
		private static class Caret
		{
			internal const float kW = 1f;
			internal const float kInsetY = 3f;
			internal const float kBlinkSeconds = 0.53f;
		}

		private static class Limits
		{
			internal const int kDefaultMax = 256;
			internal const int kAreaMax = FieldEditor.kMaxLength;
		}

		// prefix measurement is quadratic so pastes need a ceiling
		internal const int kMaxLength = 4096;
		private const char kMinPrintable = ' ';
		private const char kDelChar = '\x7f';
		private const char kNewlineChar = '\n';
		private const string kNewline = "\n";
		private const int kGrowthFactor = 2;

		private static readonly FieldLayout kAreaLayout = new FieldLayout();
		private static readonly Dictionary<GUIStyle, GUIStyle> kStyles = new Dictionary<GUIStyle, GUIStyle>();

		private static string m_stateName;
		private static int m_cursor;
		private static int m_select;
		private static float m_scrollX;
		private static float m_scrollY;
		private static bool m_dragSelecting;
		private static float m_editTime;
		private static int m_pendingCaret = -1;
		private static GUIStyle m_measuredStyle;
		private static string m_measuredText;
		private static float[] m_prefixWidths = new float[Limits.kDefaultMax + 1];
		private static int m_prefixCount = 1;
		private static float m_padLeft;
		private static float m_padRight;
		private static float m_spaceWidth;
		private static int m_stylesVersion = -1;
		private static string m_maskCache = string.Empty;
		private static char m_maskChar;

		internal static int caretIndex => FieldEditor.m_cursor;
		internal static bool selected => FieldEditor.m_cursor != FieldEditor.m_select;
		internal static int selectionStart => FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select);
		internal static int selectionEnd => FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select);

		internal static string draw(Rect rect, string text, GUIStyle style, string controlName, bool password, char maskChar, int maxLength, bool multiline, string hint)
		{
			int cap = maxLength >= 0 ? FastMath.min(maxLength, FieldEditor.kMaxLength) : multiline ? Limits.kAreaMax : Limits.kDefaultMax;
			if (text.Length > cap)
				text = text[..cap];

			bool focused = InputFocus.activeName == controlName;
			if (FieldEditor.rightClicked(rect, text.Length))
			{
				text = string.Empty;

				if (focused)
					FieldEditor.clearState();
			}

			string display = password ? FieldEditor.maskedDisplay(text.Length, maskChar) : text;
			if (multiline)
				FieldEditor.kAreaLayout.build(display, RectMath.w(rect), style);

			if (focused)
			{
				FieldEditor.adoptState(controlName, text.Length);

				if (!multiline)
					FieldEditor.measureWidths(display, style);

				FieldEditor.readMouse(rect, multiline);

				string edited = FieldEditor.applyEvent(text, cap, password, multiline);
				if (!object.ReferenceEquals(edited, text))
				{
					text = edited;

					display = password ? FieldEditor.maskedDisplay(text.Length, maskChar) : text;
					FieldEditor.updateGeometry(display, rect, style, multiline);
				}
				FieldEditor.clampState(text.Length);
			}
			FieldEditor.render(rect, display, style, focused, multiline, hint);
			return text;
		}

		internal static void onFocusChanged()
		{
			FieldEditor.m_stateName = null;
			FieldEditor.m_dragSelecting = false;
			FieldEditor.m_pendingCaret = -1;
		}

		internal static void openAt(int caret) => FieldEditor.m_pendingCaret = FastMath.max(0, caret);

		internal static void setCaret(int index)
		{
			FieldEditor.m_cursor = FastMath.max(0, index);
			FieldEditor.m_select = FieldEditor.m_cursor;
			FieldEditor.m_editTime = Gui.unscaledTime;
		}

		internal static void moveEnd(string text) => FieldEditor.setCaret((text ?? string.Empty).Length);

		internal static string insert(string text, string insertion)
		{
			string safe = text ?? string.Empty;
			FieldEditor.clampState(safe.Length);
			return FieldEditor.insert(safe, insertion ?? string.Empty, FieldEditor.kMaxLength);
		}

		private static bool rightClicked(Rect rect, int length) => length > 0 && Gui.enabled && MenuHost.mouseDown1 && RectMath.contains(rect, MenuHost.scrollMouse);

		private static void clearState()
		{
			FieldEditor.m_cursor = 0;
			FieldEditor.m_select = 0;
			FieldEditor.resetView();
		}

		private static void adoptState(string controlName, int length)
		{
			if (FieldEditor.m_stateName == controlName)
				return;

			FieldEditor.m_stateName = controlName;
			FieldEditor.m_cursor = length;
			FieldEditor.m_select = 0;
			if (FieldEditor.m_pendingCaret >= 0)
			{
				FieldEditor.m_cursor = FastMath.min(FieldEditor.m_pendingCaret, length);
				FieldEditor.m_select = FieldEditor.m_cursor;
				FieldEditor.m_pendingCaret = -1;
			}

			FieldEditor.resetView();
		}

		private static void resetView()
		{
			FieldEditor.m_scrollX = 0f;
			FieldEditor.m_scrollY = 0f;
			FieldEditor.m_dragSelecting = false;
			FieldEditor.m_editTime = Gui.unscaledTime;
		}

		private static void selectAll(string text)
		{
			FieldEditor.m_select = 0;
			FieldEditor.m_cursor = text.Length;
		}

		private static void clampState(int length)
		{
			FieldEditor.m_cursor = FastMath.clamp(FieldEditor.m_cursor, 0, length);
			FieldEditor.m_select = FastMath.clamp(FieldEditor.m_select, 0, length);
		}

		private static void updateGeometry(string display, Rect rect, GUIStyle style, bool multiline)
		{
			if (multiline)
				FieldEditor.kAreaLayout.build(display, RectMath.w(rect), style);
			else
				FieldEditor.measureWidths(display, style);
		}

		private static void readMouse(Rect rect, bool multiline)
		{
			if (!Gui.enabled)
			{
				FieldEditor.m_dragSelecting = false;
				return;
			}

			Vector2 mouse = MenuHost.scrollMouse;
			if (MenuHost.rawDown0 && RectMath.contains(rect, mouse))
			{
				FieldEditor.m_cursor = FieldEditor.mouseIndex(rect, mouse, multiline);
				FieldEditor.m_select = FieldEditor.m_cursor;
				FieldEditor.m_dragSelecting = true;
				FieldEditor.m_editTime = Gui.unscaledTime;
			}
			else if (FieldEditor.m_dragSelecting)
			{
				if (MenuHost.mouseHeld0)
					FieldEditor.m_cursor = FieldEditor.mouseIndex(rect, mouse, multiline);
				else
					FieldEditor.m_dragSelecting = false;
			}
		}

		private static int mouseIndex(Rect rect, Vector2 mouse, bool multiline)
		{
			if (multiline)
				return FieldEditor.kAreaLayout.indexAt(mouse.x - RectMath.x(rect) - FieldEditor.kAreaLayout.padLeft, mouse.y - RectMath.y(rect) - FieldEditor.kAreaLayout.padTop + FieldEditor.m_scrollY);

			return FieldEditor.indexAt(mouse.x - RectMath.x(rect) - FieldEditor.m_padLeft + FieldEditor.m_scrollX);
		}

		private static string applyEvent(string text, int cap, bool password, bool multiline)
		{
			if (!Gui.enabled)
				return text;

			Event current = Event.current;
			if (current.type == EventType.ExecuteCommand)
				return FieldEditor.runCommand(current, text, cap, password, multiline);
			if (current.type != EventType.KeyDown || MenuHost.toggles(current.keyCode))
				return text;

			bool ctrl = current.control || current.command;

			bool shift = current.shift;

			char typed;
			switch (current.keyCode)
			{
				case KeyCode.LeftArrow:
					FieldEditor.moveCursor(text, -1, ctrl, shift);

					current.Use();
					return text;

				case KeyCode.RightArrow:
					FieldEditor.moveCursor(text, 1, ctrl, shift);

					current.Use();
					return text;

				case KeyCode.UpArrow:
					FieldEditor.moveVertical(text, -1, shift, multiline);

					current.Use();
					return text;

				case KeyCode.DownArrow:
					FieldEditor.moveVertical(text, 1, shift, multiline);

					current.Use();
					return text;

				case KeyCode.Home:
					FieldEditor.moveEdge(text, -1, ctrl, shift, multiline);

					current.Use();
					return text;

				case KeyCode.End:
					FieldEditor.moveEdge(text, 1, ctrl, shift, multiline);

					current.Use();
					return text;

				case KeyCode.Backspace:
					current.Use();
					return FieldEditor.deleteBackward(text, ctrl);

				case KeyCode.Delete:
					current.Use();
					return FieldEditor.deleteForward(text, ctrl);

				case KeyCode.A when ctrl:
					FieldEditor.selectAll(text);

					current.Use();
					return text;

				case KeyCode.C when ctrl:
					FieldEditor.copy(text, password);

					current.Use();
					return text;

				case KeyCode.X when ctrl:
					current.Use();
					return FieldEditor.cut(text, password);

				case KeyCode.V when ctrl:
					current.Use();
					return FieldEditor.paste(text, cap, multiline);

				case KeyCode.Return:
				case KeyCode.KeypadEnter:
					if (!multiline)
						return text;

					current.Use();
					return FieldEditor.insert(text, FieldEditor.kNewline, cap);

				case KeyCode.Escape:
					return text;

				case KeyCode.Tab:
					if (InputFocus.traverse(shift ? -1 : 1))
						current.Use();
					return text;

				default:
					if (ctrl)
						return text;

					typed = current.character;
					if (!FieldEditor.printable(typed))
						return text;

					current.Use();
					return FieldEditor.insert(text, typed.ToString(), cap);
			}
		}

		private static string runCommand(Event current, string text, int cap, bool password, bool multiline)
		{
			switch (current.commandName)
			{
				case "SelectAll":
					FieldEditor.selectAll(text);

					current.Use();
					return text;

				case "Copy":
					FieldEditor.copy(text, password);

					current.Use();
					return text;

				case "Cut":
					current.Use();
					return FieldEditor.cut(text, password);

				case "Paste":
					current.Use();
					return FieldEditor.paste(text, cap, multiline);

				default:
					return text;
			}
		}

		private static void moveCursor(string text, int direction, bool ctrl, bool shift)
		{
			FieldEditor.m_editTime = Gui.unscaledTime;

			if (!shift && FieldEditor.m_cursor != FieldEditor.m_select)
			{
				FieldEditor.m_cursor = direction < 0 ? FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select) : FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select);
				FieldEditor.m_select = FieldEditor.m_cursor;
				return;
			}

			int next;
			if (ctrl)
				next = direction < 0 ? FieldEditor.wordLeft(text, FieldEditor.m_cursor) : FieldEditor.wordRight(text, FieldEditor.m_cursor);
			else
				next = FieldEditor.m_cursor + direction;
			FieldEditor.m_cursor = FastMath.clamp(next, 0, text.Length);

			if (shift)
				return;

			FieldEditor.m_select = FieldEditor.m_cursor;
		}

		private static void moveVertical(string text, int direction, bool shift, bool multiline)
		{
			FieldEditor.m_editTime = Gui.unscaledTime;

			int target = direction < 0 ? 0 : text.Length;
			if (multiline)
			{
				int line = FieldEditor.kAreaLayout.lineOf(FieldEditor.m_cursor) + direction;
				if (line >= 0 && line < FieldEditor.kAreaLayout.lineCount)
					target = FieldEditor.kAreaLayout.indexAt(line, FieldEditor.kAreaLayout.caretX(FieldEditor.m_cursor));
			}
			FieldEditor.m_cursor = target;

			if (shift)
				return;

			FieldEditor.m_select = FieldEditor.m_cursor;
		}

		private static void moveEdge(string text, int direction, bool ctrl, bool shift, bool multiline)
		{
			FieldEditor.m_editTime = Gui.unscaledTime;

			int target = direction < 0 ? 0 : text.Length;
			if (multiline && !ctrl)
			{
				int line = FieldEditor.kAreaLayout.lineOf(FieldEditor.m_cursor);

				target = direction < 0 ? FieldEditor.kAreaLayout.lineStart(line) : FieldEditor.kAreaLayout.visibleEnd(line);
			}
			FieldEditor.m_cursor = target;

			if (shift)
				return;

			FieldEditor.m_select = FieldEditor.m_cursor;
		}

		private static string deleteBackward(string text, bool ctrl)
		{
			if (FieldEditor.m_cursor != FieldEditor.m_select)
				return FieldEditor.deleteSelection(text);
			if (FieldEditor.m_cursor == 0)
				return text;

			int start = ctrl ? FieldEditor.wordLeft(text, FieldEditor.m_cursor) : FieldEditor.m_cursor - 1;

			string result = text.Remove(start, FieldEditor.m_cursor - start);

			FieldEditor.m_cursor = start;
			FieldEditor.m_select = start;
			FieldEditor.m_editTime = Gui.unscaledTime;
			return result;
		}

		private static string deleteForward(string text, bool ctrl)
		{
			if (FieldEditor.m_cursor != FieldEditor.m_select)
				return FieldEditor.deleteSelection(text);
			if (FieldEditor.m_cursor >= text.Length)
				return text;

			int end = ctrl ? FieldEditor.wordRight(text, FieldEditor.m_cursor) : FieldEditor.m_cursor + 1;

			string result = text.Remove(FieldEditor.m_cursor, end - FieldEditor.m_cursor);

			FieldEditor.m_select = FieldEditor.m_cursor;
			FieldEditor.m_editTime = Gui.unscaledTime;
			return result;
		}

		private static string deleteSelection(string text)
		{
			int min = FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select);

			int max = FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select);

			string result = text.Remove(min, max - min);

			FieldEditor.m_cursor = min;
			FieldEditor.m_select = min;
			FieldEditor.m_editTime = Gui.unscaledTime;
			return result;
		}

		private static string insert(string text, string insertion, int cap)
		{
			if (FieldEditor.m_cursor != FieldEditor.m_select)
				text = FieldEditor.deleteSelection(text);

			int room = cap - text.Length;
			if (room <= 0)
				return text;

			if (insertion.Length > room)
				insertion = insertion[..room];

			string result = text.Insert(FieldEditor.m_cursor, insertion);

			FieldEditor.m_cursor += insertion.Length;
			FieldEditor.m_select = FieldEditor.m_cursor;
			FieldEditor.m_editTime = Gui.unscaledTime;
			return result;
		}

		private static void copy(string text, bool password)
		{
			if (password || FieldEditor.m_cursor == FieldEditor.m_select)
				return;

			int min = FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select);

			int max = FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select);
			GUIUtility.systemCopyBuffer = text[min..max];
		}

		private static string cut(string text, bool password)
		{
			if (password || FieldEditor.m_cursor == FieldEditor.m_select)
				return text;

			FieldEditor.copy(text, password);
			return FieldEditor.deleteSelection(text);
		}

		private static string paste(string text, int cap, bool multiline)
		{
			string clipboard = GUIUtility.systemCopyBuffer ?? string.Empty;
			if (clipboard.Length == 0)
				return text;

			StringBuilder filtered = new StringBuilder(clipboard.Length);
			foreach (char c in clipboard)
			{
				if (!(FieldEditor.printable(c) || multiline && c == FieldEditor.kNewlineChar))
					continue;

				filtered.Append(c);
			}

			if (filtered.Length == 0)
				return text;

			return FieldEditor.insert(text, filtered.ToString(), cap);
		}

		private static bool printable(char c) => c >= FieldEditor.kMinPrintable && c != FieldEditor.kDelChar;

		private static int wordLeft(string text, int index)
		{
			int i = index;
			while (i > 0 && char.IsWhiteSpace(text[i - 1]))
				i--;

			while (i > 0 && !char.IsWhiteSpace(text[i - 1]))
				i--;
			return i;
		}

		private static int wordRight(string text, int index)
		{
			int i = index;
			while (i < text.Length && !char.IsWhiteSpace(text[i]))
				i++;

			while (i < text.Length && char.IsWhiteSpace(text[i]))
				i++;
			return i;
		}

		private static void render(Rect rect, string display, GUIStyle style, bool focused, bool multiline, string hint)
		{
			if (!Gui.repainting)
				return;

			bool hovered = Widgets.hovering(rect);
			Theme.drawField(rect, hovered, focused);

			if (multiline)
			{
				FieldEditor.renderLines(rect, style, focused);
				return;
			}

			if (!focused)
			{
				if (display.Length == 0 && hint != null)
					FieldEditor.renderHint(rect, hint, style);
				else
					Gui.label(rect, display, FieldEditor.plainStyle(style));
				return;
			}

			FieldEditor.updateScroll(rect);

			Gui.beginGroup(rect);

			try
			{
				float baseX = FieldEditor.m_padLeft - FieldEditor.m_scrollX;
				if (FieldEditor.m_cursor != FieldEditor.m_select)
				{
					float startX = FieldEditor.offset(FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select));

					float endX = FieldEditor.offset(FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select));
					FieldEditor.drawAccent(RectMath.create(baseX + startX, Caret.kInsetY, endX - startX, RectMath.h(rect) - Caret.kInsetY * 2f), ThemeConstants.Chrome.kSelectionAlpha);
				}

				float textW = FastMath.max(RectMath.w(rect), FieldEditor.m_padLeft + FieldEditor.offset(FieldEditor.m_prefixCount - 1) + FieldEditor.m_padRight);
				Gui.label(RectMath.create(-FieldEditor.m_scrollX, 0f, FieldEditor.m_scrollX + textW, RectMath.h(rect)), display, FieldEditor.plainStyle(style));

				if (FieldEditor.caretVisible())
					FieldEditor.drawCaret(RectMath.create(baseX + FieldEditor.offset(FieldEditor.m_cursor), Caret.kInsetY, Caret.kW, RectMath.h(rect) - Caret.kInsetY * 2f));
			}
			finally
			{
				// unity BeginGroup writes GUI.color behind the shadow
				Gui.endGroup();

				Gui.reapplyColor();
			}
		}

		private static void renderLines(Rect rect, GUIStyle style, bool focused)
		{
			FieldLayout layout = FieldEditor.kAreaLayout;

			float lineH = layout.lineHeight;

			float visibleH = FastMath.max(0f, RectMath.h(rect) - layout.padTop - layout.padBottom);
			FieldEditor.updateScroll(layout, visibleH, focused);

			int lastLine = layout.lineCount - 1;

			int first = FastMath.clamp(FastMath.floorInt(FieldEditor.m_scrollY / lineH), 0, lastLine);

			int last = FastMath.clamp(FastMath.ceilInt((FieldEditor.m_scrollY + visibleH) / lineH), first, lastLine);

			float labelH = layout.padTop + lineH + layout.padBottom;

			float rowY = layout.padTop - FieldEditor.m_scrollY;

			GUIStyle lineStyle = FieldEditor.plainStyle(style);

			Gui.beginGroup(rect);

			try
			{
				if (focused && FieldEditor.m_cursor != FieldEditor.m_select)
					FieldEditor.drawSelection(layout, first, last, rowY);

				for (int line = first; line <= last; line++)
				{
					float labelW = FastMath.max(RectMath.w(rect), layout.padLeft + layout.lineWidth(line) + layout.padRight);
					Gui.label(RectMath.create(0f, rowY + line * lineH - layout.padTop, labelW, labelH), layout.lineText(line), lineStyle);
				}

				if (focused && FieldEditor.caretVisible())
				{
					int line = layout.lineOf(FieldEditor.m_cursor);
					FieldEditor.drawAccent(RectMath.create(layout.padLeft + layout.caretX(FieldEditor.m_cursor), rowY + line * lineH, Caret.kW, lineH), 1f);
				}
			}
			finally
			{
				Gui.endGroup();

				Gui.reapplyColor();
			}
		}

		private static void drawSelection(FieldLayout layout, int first, int last, float rowY)
		{
			int min = FastMath.min(FieldEditor.m_cursor, FieldEditor.m_select);

			int max = FastMath.max(FieldEditor.m_cursor, FieldEditor.m_select);

			int minLine = layout.lineOf(min);

			int maxLine = layout.lineOf(max);

			float lineH = layout.lineHeight;
			for (int line = FastMath.max(first, minLine); line <= FastMath.min(last, maxLine); line++)
			{
				float startX = line == minLine ? layout.caretX(min) : 0f;

				float endX = line == maxLine ? layout.caretX(max) : layout.lineWidth(line);
				if (endX <= startX)
					continue;

				FieldEditor.drawAccent(RectMath.create(layout.padLeft + startX, rowY + line * lineH, endX - startX, lineH), ThemeConstants.Chrome.kSelectionAlpha);
			}
		}

		private static void renderHint(Rect rect, string hint, GUIStyle style)
		{
			Color saved = Gui.color;
			Gui.color = ColorMath.fade(saved, Theme.hintAlpha);
			Gui.label(rect, hint, FieldEditor.plainStyle(style));
			Gui.color = saved;
		}

		private static void drawAccent(Rect rect, float alpha)
		{
			Color saved = Gui.color;
			Gui.color = ColorMath.fade(saved, alpha);
			Gui.drawSnapped(rect, Theme.accentBar);
			Gui.color = saved;
		}

		private static void drawCaret(Rect rect) => Gui.drawStroke(rect, Theme.accentBar);

		private static bool caretVisible()
		{
			float phase = (Gui.unscaledTime - FieldEditor.m_editTime) / Caret.kBlinkSeconds;
			return ((int)phase & 1) == 0;
		}

		private static void updateScroll(Rect rect)
		{
			float visibleW = FastMath.max(0f, RectMath.w(rect) - FieldEditor.m_padLeft - FieldEditor.m_padRight);

			float cursorX = FieldEditor.offset(FieldEditor.m_cursor);

			float maxScroll = FastMath.max(0f, FieldEditor.offset(FieldEditor.m_prefixCount - 1) - visibleW);
			FieldEditor.m_scrollX = FastMath.clamp(FieldEditor.m_scrollX, 0f, maxScroll);
			if (cursorX - FieldEditor.m_scrollX > visibleW)
				FieldEditor.m_scrollX = cursorX - visibleW;
			if (!(cursorX < FieldEditor.m_scrollX))
				return;

			FieldEditor.m_scrollX = cursorX;
		}

		private static void updateScroll(FieldLayout layout, float visibleH, bool focused)
		{
			float lineH = layout.lineHeight;

			float maxScroll = FastMath.max(0f, layout.lineCount * lineH - visibleH);
			FieldEditor.m_scrollY = FastMath.clamp(FieldEditor.m_scrollY, 0f, maxScroll);

			if (!focused)
				return;

			float caretTop = layout.lineOf(FieldEditor.m_cursor) * lineH;
			if (caretTop + lineH - FieldEditor.m_scrollY > visibleH)
				FieldEditor.m_scrollY = caretTop + lineH - visibleH;
			if (!(caretTop < FieldEditor.m_scrollY))
				return;

			FieldEditor.m_scrollY = caretTop;
		}

		private static float offset(int index)
		{
			if (index <= 0 || FieldEditor.m_prefixCount == 0)
				return 0f;

			return FieldEditor.m_prefixWidths[FastMath.min(index, FieldEditor.m_prefixCount - 1)] - FieldEditor.m_prefixWidths[0];
		}

		private static int indexAt(float x)
		{
			for (int i = 0; i < FieldEditor.m_prefixCount - 1; i++)
			{
				float mid = (FieldEditor.offset(i) + FieldEditor.offset(i + 1)) * 0.5f;
				if (x < mid)
					return i;
			}
			return FieldEditor.m_prefixCount - 1;
		}

		private static void measureWidths(string display, GUIStyle style)
		{
			if (!object.ReferenceEquals(style, FieldEditor.m_measuredStyle))
			{
				RectOffset pad = style.padding;
				FieldEditor.m_padLeft = pad.left;
				FieldEditor.m_padRight = pad.right;
				FieldEditor.m_spaceWidth = FieldLayout.spaceWidth(style);
				FieldEditor.m_measuredStyle = style;
				FieldEditor.m_measuredText = null;
			}
			if (display == FieldEditor.m_measuredText)
				return;

			int count = display.Length + 1;
			if (FieldEditor.m_prefixWidths.Length < count)
				Array.Resize(ref FieldEditor.m_prefixWidths, FastMath.max(count, FieldEditor.m_prefixWidths.Length * FieldEditor.kGrowthFactor));

			int start;
			if (FieldEditor.m_measuredText != null)
				start = FieldLayout.prefixLength(FieldEditor.m_measuredText, display) + 1;
			else
			{
				Theme.kScratchContent.text = string.Empty;
				FieldEditor.m_prefixWidths[0] = style.CalcSize(Theme.kScratchContent).x;

				start = 1;
			}

			for (int i = start; i < count; i++)
				FieldEditor.m_prefixWidths[i] = FieldLayout.measure(display, 0, i, style, FieldEditor.m_spaceWidth);

			FieldEditor.m_prefixCount = count;
			FieldEditor.m_measuredText = display;
		}

		// a second break would put glyphs past any caret
		private static GUIStyle plainStyle(GUIStyle source)
		{
			if (FieldEditor.m_stylesVersion != Theme.layoutVersion)
			{
				FieldEditor.kStyles.Clear();

				FieldEditor.m_stylesVersion = Theme.layoutVersion;
			}

			if (FieldEditor.kStyles.TryGetValue(source, out GUIStyle cached))
				return cached;

			GUIStyle textStyle = Theme.derive(source);
			textStyle.normal.background = null;
			textStyle.hover.background = null;
			textStyle.active.background = null;
			textStyle.focused.background = null;
			textStyle.wordWrap = false;
			FieldEditor.kStyles[source] = textStyle;
			return textStyle;
		}

		private static string maskedDisplay(int length, char maskChar)
		{
			if (FieldEditor.m_maskCache.Length != length || FieldEditor.m_maskChar != maskChar)
			{
				FieldEditor.m_maskCache = new string(maskChar, length);
				FieldEditor.m_maskChar = maskChar;
			}
			return FieldEditor.m_maskCache;
		}
	}
}
