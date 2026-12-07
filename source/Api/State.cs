using System.Text;
using UnityEngine;

namespace Trellis
{
	// widget identity plus shared input state and the clipboard
	internal static partial class Ui
	{
		// mixes a caller's own key into a widget id so repeated rows stay apart
		internal static int keyMix => Widgets.kKeyMix;
		internal static bool capturingKeybind => Widgets.capturingKeybind;
		internal static bool overlayLayered => Widgets.overlayLayered;
		internal static string clipboard => GUIUtility.systemCopyBuffer ?? string.Empty;
		internal static string id(string prefix, int index) => Widgets.indexedId(prefix, index);
		internal static OptionHint[] hints(string[] tooltips) => Widgets.tooltipHints(tooltips);
		internal static void closeOverlay() => Widgets.closeOverlay();

		// claims the layered pass for this frame so a popup closing on this click still draws on top
		internal static void holdDropdown() => Widgets.m_dropdownFrame = Gui.frameCount;
		internal static void setClipboard(string text) => Widgets.setClipboard(text);
		internal static void copySelection(StringBuilder lines) => Widgets.copySelection(lines);
		internal static bool copyPressed(SelectionOwner owner) => Widgets.copyPressed(owner);
	}
}
