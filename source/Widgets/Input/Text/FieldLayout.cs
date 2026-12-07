using System;
using UnityEngine;

namespace Trellis
{
	internal sealed class FieldLayout
	{
		private struct Line
		{
			internal int m_start;
			internal int m_end;
			internal float m_width;
			internal string m_text;
		}

		private const int kLineCapacity = 8;
		private const int kCharCapacity = 256;
		private const int kGrowthFactor = 2;
		private const float kMinHeight = 1f;
		private const char kSpace = ' ';
		private const char kNewline = '\n';
		private const string kOneLine = "a";
		private const string kTwoLines = "a\na";
		private const string kSpacedPair = "a a";
		private const string kPair = "aa";

		private string m_text;
		private float m_areaWidth = -1f;
		private float m_wrapWidth;
		private GUIStyle m_measuredStyle;
		private float m_emptyWidth;
		private float m_spaceWidth;
		private int m_lineCount;
		private Line[] m_lines = new Line[FieldLayout.kLineCapacity];
		private float[] m_charX = new float[FieldLayout.kCharCapacity];

		internal int lineCount => m_lineCount;

		internal float lineHeight { get; private set; } = FieldLayout.kMinHeight;
		internal float padLeft { get; private set; }
		internal float padTop { get; private set; }
		internal float padRight { get; private set; }
		internal float padBottom { get; private set; }

		// calcsize drops trailing spaces so they are added back by count
		internal static float measure(string text, int start, int count, GUIStyle style, float spaceWidth)
		{
			int trimmed = count;
			while (trimmed > 0 && text[start + trimmed - 1] == FieldLayout.kSpace)
				trimmed--;

			Theme.kScratchContent.text = text.Substring(start, trimmed);
			return style.CalcSize(Theme.kScratchContent).x + (count - trimmed) * spaceWidth;
		}

		internal static float spaceWidth(GUIStyle style)
		{
			Theme.kScratchContent.text = FieldLayout.kSpacedPair;
			float spaced = style.CalcSize(Theme.kScratchContent).x;

			Theme.kScratchContent.text = FieldLayout.kPair;
			return spaced - style.CalcSize(Theme.kScratchContent).x;
		}

		internal static int prefixLength(string first, string second)
		{
			int limit = FastMath.min(first.Length, second.Length);

			int index = 0;
			while (index < limit && first[index] == second[index])
				index++;
			return index;
		}

		internal int lineStart(int line) => m_lines[line].m_start;
		internal float lineWidth(int line) => m_lines[line].m_width;
		internal string lineText(int line) => m_lines[line].m_text;
		internal float caretX(int index) => m_charX[index];

		internal void build(string text, float width, GUIStyle style)
		{
			bool styleChanged = !object.ReferenceEquals(style, m_measuredStyle);
			if (styleChanged)
				measureStyle(style);

			bool widthChanged = width != m_areaWidth;
			bool unchanged = !styleChanged && !widthChanged && text == m_text;
			if (unchanged)
				return;

			int firstLine = 0;
			bool incremental = !styleChanged && !widthChanged && m_text != null;
			if (incremental)
				firstLine = FastMath.max(0, lineOf(FieldLayout.prefixLength(m_text, text)) - 1);

			m_areaWidth = width;
			m_wrapWidth = FastMath.max(0f, width - padLeft - padRight);
			growChars(text.Length + 1);

			int start = firstLine < m_lineCount ? m_lines[firstLine].m_start : 0;
			relayout(text, style, firstLine, start);
			m_text = text;
		}

		internal int lineOf(int index)
		{
			int line = m_lineCount - 1;
			while (line > 0 && m_lines[line].m_start > index)
				line--;
			return FastMath.max(line, 0);
		}

		internal int indexAt(float x, float y)
		{
			if (m_lineCount == 0)
				return 0;

			int line = FastMath.clamp(FastMath.floorInt(y / lineHeight), 0, m_lineCount - 1);
			return indexAt(line, x);
		}

		internal int indexAt(int line, float x)
		{
			int start = m_lines[line].m_start;

			int end = visibleEnd(line);
			for (int index = start; index < end; index++)
			{
				float mid = (m_charX[index] + xAfter(line, index)) * 0.5f;
				if (x < mid)
					return index;
			}
			return end;
		}

		internal int visibleEnd(int line)
		{
			int end = m_lines[line].m_end;

			bool softWrapped = line + 1 < m_lineCount && m_lines[line + 1].m_start == end;
			bool trailing = softWrapped && end > m_lines[line].m_start && m_text[end - 1] == FieldLayout.kSpace;
			if (trailing)
				return end - 1;

			return end;
		}

		private float xAfter(int line, int index) => index + 1 == m_lines[line].m_end ? m_lines[line].m_width : m_charX[index + 1];

		private void relayout(string text, GUIStyle style, int line, int start)
		{
			int next = start;

			bool hardBreak;
			do
			{
				growLines(line + 1);

				next = layoutLine(text, style, line, next, out hardBreak);

				line++;
			}
			while (next < text.Length || hardBreak);
			m_lineCount = line;
		}

		private int layoutLine(string text, GUIStyle style, int line, int start, out bool hardBreak)
		{
			hardBreak = false;

			int length = text.Length;

			int end = length;

			int next = length;

			m_charX[start] = 0f;

			int lastSpace = -1;
			for (int index = start; index < length; index++)
			{
				char c = text[index];
				if (c == FieldLayout.kNewline)
				{
					end = index;

					next = index + 1;

					hardBreak = true;
					break;
				}

				float x = measureWidth(text, style, start, index + 1 - start);
				m_charX[index + 1] = x;

				if (c == FieldLayout.kSpace)
				{
					lastSpace = index;
					continue;
				}

				if (x <= m_wrapWidth || index == start)
					continue;

				end = lastSpace >= start ? lastSpace + 1 : index;

				next = end;
				break;
			}

			m_lines[line].m_start = start;
			m_lines[line].m_end = end;
			m_lines[line].m_width = m_charX[end];
			m_lines[line].m_text = text[start..end];
			return next;
		}

		private float measureWidth(string text, GUIStyle style, int start, int count) => FieldLayout.measure(text, start, count, style, m_spaceWidth) - m_emptyWidth;

		private void measureStyle(GUIStyle style)
		{
			RectOffset pad = style.padding;
			padLeft = pad.left;
			padTop = pad.top;
			padRight = pad.right;
			padBottom = pad.bottom;

			Theme.kScratchContent.text = string.Empty;
			m_emptyWidth = style.CalcSize(Theme.kScratchContent).x;
			m_spaceWidth = FieldLayout.spaceWidth(style);

			Theme.kScratchContent.text = FieldLayout.kOneLine;

			float oneLine = style.CalcSize(Theme.kScratchContent).y;

			Theme.kScratchContent.text = FieldLayout.kTwoLines;

			float twoLines = style.CalcSize(Theme.kScratchContent).y;
			lineHeight = FastMath.max(twoLines - oneLine, FieldLayout.kMinHeight);
			m_measuredStyle = style;
		}

		private void growChars(int count)
		{
			if (m_charX.Length >= count)
				return;

			Array.Resize(ref m_charX, FastMath.max(count, m_charX.Length * FieldLayout.kGrowthFactor));
		}

		private void growLines(int count)
		{
			if (m_lines.Length >= count)
				return;

			Array.Resize(ref m_lines, FastMath.max(count, m_lines.Length * FieldLayout.kGrowthFactor));
		}
	}
}
