namespace Trellis
{
	internal static partial class Widgets
	{
		private const float kDividerPad = 10f;
		private const float kDividerInset = 2f;
		private const float kDividerThickness = 1f;

		internal static void drawDivider(ref float y, float w)
		{
			RowFlow.Scope row = Widgets.beginRow(ref y, RowPrefix.kDivider, null);

			float offsetX = MenuHost.m_blockOffset.x;

			float offsetY = MenuHost.m_blockOffset.y;

			y += Widgets.kDividerPad;
			Gui.drawStroke(RectMath.create(offsetX + Widgets.kDividerInset, offsetY + y, w - Widgets.kDividerInset * 2f, Widgets.kDividerThickness), Theme.divider);

			y += Widgets.kDividerPad;
			Widgets.endRow(ref y, ref row);
		}
	}
}
