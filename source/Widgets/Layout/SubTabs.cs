using System.Collections.Generic;
using UnityEngine;

namespace Trellis
{
	internal static partial class Widgets
	{
		internal const float kSubBar = Widgets.kSubH + MenuHost.kContentMargin;
		private const float kSubAccent = 2f;
		private const float kSubEpsilon = 0.5f;
		private const float kSubH = 28f;

		private static readonly Dictionary<string, string> kUpperTabs = new Dictionary<string, string>();
		private static readonly Dictionary<int, float> kSubWidths = new Dictionary<int, float>();

		internal static int drawSubs(float x, float y, float w, string[] names, int selected, string animKey = null) => Widgets.drawSubs(x, y, w, names, selected, animKey, MenuHost.mousePosition);

		// a strip inside a scroll region or sheet passes the mouse it maps so hover and clicks and the marker origin line up
		internal static int drawSubs(float x, float y, float w, string[] names, int selected, string animKey, Vector2 mouse)
		{
			const float kGap = MenuHost.kContentMargin;

			float totalGaps = kGap * (names.Length - 1);

			float tabW = (w - totalGaps) / names.Length;
			for (int i = 0; i < names.Length; i++)
			{
				float tabX = x + i * (tabW + kGap);

				GUIStyle style = i == selected ? Theme.activeSub : Theme.subTab;

				Rect tabRect = RectMath.create(tabX, y, tabW, Widgets.kSubH);

				string label = UiText.cachedMarkup(Widgets.kUpperTabs, names[i], string.Empty, string.Empty, true);
				if (!(Widgets.scaledButton(tabRect, label, style, mouse) && i != selected))
					continue;

				if (animKey != null)
					MenuAnimation.noteSwitch(animKey, selected, i);

				selected = i;

				MenuHost.closeFloats();
			}

			Rect target = RectMath.create(selected * (tabW + kGap), Widgets.kSubH - Widgets.kSubAccent, tabW, Widgets.kSubAccent);

			int key = animKey != null ? animKey.GetHashCode() : names.GetHashCode();
			Widgets.kSubWidths.TryGetValue(key, out float lastW);

			bool barResized = FastMath.abs(lastW - w) > Widgets.kSubEpsilon;

			Widgets.kSubWidths[key] = w;

			MarkerFrame line = MenuAnimation.displayedMarker(key, target, mouse.x - x, true, barResized);
			Widgets.drawMarker(line, VectorMath.v2(x, y), Theme.accentBar);
			return selected;
		}
	}
}
