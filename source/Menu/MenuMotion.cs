namespace Trellis
{
	internal readonly record struct MenuMotion(string label, float scale, float shiftX, float shiftY)
	{
		// config stores the row index so rows are append only
		internal static readonly MenuMotion[] kRows = new[] { new MenuMotion("Fade", 1f, 0f, 0f), new MenuMotion("Zoom", 0.94f, 0f, 0f), new MenuMotion("Zoom Far", 0.8f, 0f, 0f), new MenuMotion("Swell", 1.06f, 0f, 0f), new MenuMotion("Slide Below", 1f, 0f, 0.05f), new MenuMotion("Slide Above", 1f, 0f, -0.05f), new MenuMotion("Slide Left", 1f, -0.05f, 0f), new MenuMotion("Slide Right", 1f, 0.05f, 0f) };
		internal static readonly string[] kLabels = RowTable.column(MenuMotion.kRows, (MenuMotion row) => row.label);

		internal static MenuMotion at(int index) => RowTable.at(MenuMotion.kRows, index, MenuMotion.kRows[0]);
	}
}
