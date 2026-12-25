using UnityEngine;

namespace Trellis
{
	// what a draw that throws can leave behind
	internal readonly struct GuiState
	{
		internal readonly int m_clips;
		internal readonly int m_disabled;
		internal readonly Color m_color;
		internal readonly bool m_enabled;
		internal readonly Matrix4x4 m_matrix;

		internal GuiState(int clips, int disabled, Color color, bool enabled, Matrix4x4 matrix)
		{
			m_clips = clips;
			m_disabled = disabled;
			m_color = color;
			m_enabled = enabled;
			m_matrix = matrix;
		}
	}
}
