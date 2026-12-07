using System;

namespace Trellis
{
	internal sealed class SubTabHost
	{
		private readonly string m_animKey;
		private readonly string[] m_names;
		private readonly Func<int, float, float, float> m_drawPage;
		// the compiler only caches static method groups
		private readonly Func<int, float, float, float> m_guardedDraw;
		private int m_selected;

		internal SubTabHost(string animKey, string[] names, Func<int, float, float, float> drawPage)
		{
			m_animKey = animKey;
			m_names = names;
			m_drawPage = drawPage;
			m_guardedDraw = drawGuarded;
		}

		internal int selected => m_selected;
		internal static SubTabHost forPages(string animKey, (string label, Page page)[] pages) => new SubTabHost(animKey, RowTable.column(pages, page => page.label), (int index, float w, float viewH) => pages[index].page.draw(w, viewH));
		internal float draw(float w, float viewH) => MenuAnimation.drawSubTabs(m_animKey, m_selected, w, viewH, m_guardedDraw);

		// a page switch closes the host popups while the strip closes only the widget floats
		internal void drawHeader(float x, float y, float w)
		{
			int picked = Widgets.drawSubTabsFixed(x, y, w, m_names, m_selected, m_animKey);
			if (picked == m_selected)
				return;

			m_selected = picked;

			MenuHost.closePopups();
		}

		internal void select(int index)
		{
			if (index < 0 || index >= m_names.Length || index == m_selected)
				return;

			MenuAnimation.noteSwitch(m_animKey, m_selected, index);

			m_selected = index;
		}

		private float drawGuarded(int index, float w, float viewH) => index >= 0 && index < m_names.Length ? m_drawPage(index, w, viewH) : 0f;
	}
}
