using UnityEngine;

namespace Trellis
{
	internal static class SelectionFocus
	{
		internal static SelectionOwner m_current;

		internal static void claim(SelectionOwner owner)
		{
			if (SelectionFocus.m_current == owner)
				return;

			SelectionFocus.m_current?.clear();
			SelectionFocus.m_current = owner;

			GUIUtility.keyboardControl = 0;
		}

		internal static void release(SelectionOwner owner)
		{
			if (SelectionFocus.m_current != owner)
				return;

			SelectionFocus.m_current = null;
		}
	}
}
