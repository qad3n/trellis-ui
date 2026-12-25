using System.Collections.Generic;
using UnityEngine;

namespace Trellis
{
	internal static class ContentClip
	{
		private struct Frame
		{
			internal int m_depth;
			internal Vector2 m_blockOffset;
			internal Vector2 m_scrollMouse;
			internal bool m_enabled;
		}

		private static readonly List<Frame> kStack = new List<Frame>();

		// hit rects dont line up mid reveal so drop input
		internal static void push(float y, float revealH)
		{
			Vector2 offset = MenuHost.m_blockOffset;

			Rect clip = RectMath.create(offset.x - MenuHost.kContentPad, offset.y + y, MenuHost.m_contentW + MenuHost.kContentPad * 2f, revealH);
			ContentClip.kStack.Add(new Frame
			{
				m_depth = Gui.clipDepth,
				m_blockOffset = offset,
				m_scrollMouse = MenuHost.scrollMouse,
				m_enabled = Gui.enabled
			});

			Gui.beginClip(clip);

			MenuHost.m_blockOffset = VectorMath.v2(offset.x - RectMath.x(clip), offset.y - RectMath.y(clip));
			MenuHost.scrollMouse = MenuHost.kOffscreenMouse;

			Gui.enabled = false;
		}

		internal static void pop()
		{
			int top = ContentClip.kStack.Count - 1;
			if (top < 0)
				return;

			Gui.endClip();

			Frame frame = ContentClip.kStack[top];

			ContentClip.kStack.RemoveAt(top);

			ContentClip.restore(frame);
		}

		// drops the frames opened past this clip depth and Gui.unwind ends the clips themselves
		internal static void unwind(int depth)
		{
			for (int top = ContentClip.kStack.Count - 1; top >= 0 && ContentClip.kStack[top].m_depth >= depth; top--)
			{
				Frame frame = ContentClip.kStack[top];

				ContentClip.kStack.RemoveAt(top);

				ContentClip.restore(frame);
			}
		}

		internal static void reset() => ContentClip.kStack.Clear();

		private static void restore(in Frame frame)
		{
			MenuHost.m_blockOffset = frame.m_blockOffset;
			MenuHost.scrollMouse = frame.m_scrollMouse;

			Gui.enabled = frame.m_enabled;
		}
	}
}
