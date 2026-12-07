using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace Trellis
{
	internal static class InputFocus
	{
		private const int kMissLimit = 2;
		private const int kNoControl = 0;

		private static string m_activeName;
		private static int m_seenFrame = -1;
		private static int m_missFrame = -1;
		private static int m_missedFrames;
		private static bool m_resyncTraced;
		private static Il2CppSystem.Type m_editorType;
		// two lists swap so the last full pass stays readable while the current one fills
		private static List<string> m_order = new List<string>();
		private static List<string> m_lastOrder = new List<string>();
		private static int m_orderPass = -1;

		internal static string activeName => InputFocus.m_activeName;
		private static Il2CppSystem.Type editorType => InputFocus.m_editorType ??= Il2CppType.Of<TextEditor>();

		internal static void focusOwned(Rect rect, string controlName)
		{
			if (!InputFocus.claim(rect, controlName))
				return;

			Event current = Event.current;
			if (!(current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape))
				return;

			UiLog.debug($"[InputFocus.focusOwned] escape released '{controlName}'");

			InputFocus.clear();

			current.Use();
		}

		internal static void endFrame()
		{
			int frame = Gui.frameCount;
			bool settled = InputFocus.m_activeName == null || InputFocus.m_seenFrame == frame || InputFocus.m_missFrame == frame;
			if (settled)
				return;

			InputFocus.m_missFrame = frame;

			InputFocus.m_missedFrames++;
			if (InputFocus.m_missedFrames < InputFocus.kMissLimit)
				return;

			UiLog.debug($"[InputFocus.endFrame] focused control '{InputFocus.m_activeName}' vanished, releasing focus");

			InputFocus.clear();
		}

		internal static void set(string controlName)
		{
			UiLog.trace($"[InputFocus.set] focus set to '{controlName}'");

			InputFocus.m_activeName = controlName;
			InputFocus.m_seenFrame = Gui.frameCount;
			InputFocus.m_missedFrames = 0;
			InputFocus.m_resyncTraced = false;

			FieldEditor.onFocusChanged();
		}

		// fields enlist in draw order so tab walks the last full pass and wraps
		internal static bool traverse(int direction)
		{
			List<string> order = InputFocus.m_lastOrder;

			int count = order.Count;
			if (count <= 1)
				return false;

			int index = order.IndexOf(InputFocus.m_activeName);
			if (index < 0)
				return false;

			int next = ((index + direction) % count + count) % count;
			InputFocus.set(order[next]);
			return true;
		}

		internal static void clearIf(string controlName)
		{
			if (InputFocus.m_activeName != controlName)
				return;

			InputFocus.clear();
		}

		internal static void clear()
		{
			InputFocus.m_activeName = null;
			InputFocus.m_seenFrame = -1;
			InputFocus.m_missedFrames = 0;
			InputFocus.m_resyncTraced = false;

			FieldEditor.onFocusChanged();

			GUIUtility.keyboardControl = InputFocus.kNoControl;
		}

		// unity DoTextField overwrites text but not cursorIndex so a shrunk value throws on the next edit
		internal static void syncEditor(string controlName, string text)
		{
			if (GUI.GetNameOfFocusedControl() != controlName)
				return;

			TextEditor editor = InputFocus.focusedEditor();
			if (editor == null)
				return;

			string safe = text ?? string.Empty;
			if (InputFocus.setText(editor, safe) && !InputFocus.m_resyncTraced)
			{
				InputFocus.m_resyncTraced = true;

				UiLog.debug($"[InputFocus.syncEditor] '{controlName}' editor resynced to text changed outside it");
			}

			InputFocus.clampIndices(editor, safe.Length);
		}

		internal static void clampFocused()
		{
			TextEditor editor = InputFocus.focusedEditor();
			if (editor == null)
				return;

			InputFocus.clampIndices(editor, (editor.text ?? string.Empty).Length);
		}

		internal static void moveEnd(string text)
		{
			TextEditor editor = InputFocus.focusedEditor();
			if (editor == null)
				return;

			string current = text ?? string.Empty;
			InputFocus.setText(editor, current);

			editor.cursorIndex = current.Length;
			editor.selectIndex = current.Length;
		}

		// event based claims miss real clicks depending on draw order
		private static bool claim(Rect rect, string controlName)
		{
			if (InputFocus.m_activeName == controlName)
			{
				InputFocus.m_seenFrame = Gui.frameCount;
				InputFocus.m_missedFrames = 0;
			}

			if (Widgets.disabledScoped && InputFocus.m_activeName == controlName)
			{
				UiLog.trace($"[InputFocus.claim] '{controlName}' drawn disabled, releasing focus");

				InputFocus.clear();
				return false;
			}
			if (!Gui.enabled)
				return false;

			InputFocus.enlist(controlName);
			if (MenuHost.rawDown0)
			{
				bool inside = RectMath.contains(rect, MenuHost.scrollMouse);
				if (inside && InputFocus.m_activeName != controlName)
					InputFocus.set(controlName);
				else if (!inside && InputFocus.m_activeName == controlName)
				{
					UiLog.trace($"[InputFocus.claim] click away from '{controlName}', releasing focus");

					InputFocus.clear();
					return false;
				}
			}
			return InputFocus.m_activeName == controlName;
		}

		private static void enlist(string controlName)
		{
			if (InputFocus.m_orderPass != Gui.passToken)
			{
				InputFocus.m_orderPass = Gui.passToken;

				(InputFocus.m_order, InputFocus.m_lastOrder) = (InputFocus.m_lastOrder, InputFocus.m_order);
				InputFocus.m_order.Clear();
			}
			InputFocus.m_order.Add(controlName);
		}

		private static bool setText(TextEditor editor, string text)
		{
			if (editor.text == text)
				return false;

			editor.text = text;
			if (editor.style != null)
				editor.UpdateTextHandle();
			return true;
		}

		// unity GetStateObject returns a plain wrapper so a managed cast to TextEditor always fails
		private static TextEditor focusedEditor()
		{
			int controlId = GUIUtility.keyboardControl;
			if (controlId == InputFocus.kNoControl)
				return null;

			return Il2CppCast.As<TextEditor>(GUIUtility.GetStateObject(InputFocus.editorType, controlId));
		}

		private static void clampIndices(TextEditor editor, int length)
		{
			int cursor = editor.cursorIndex;

			int clampedCursor = FastMath.clamp(cursor, 0, length);
			if (clampedCursor != cursor)
				editor.cursorIndex = clampedCursor;

			int select = editor.selectIndex;

			int clampedSelect = FastMath.clamp(select, 0, length);
			if (clampedSelect == select)
				return;

			editor.selectIndex = clampedSelect;
		}
	}
}
