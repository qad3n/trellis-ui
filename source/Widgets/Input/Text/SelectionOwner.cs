using System;

namespace Trellis
{
	// one per selectable surface so claiming focus can clear whoever held it
	internal sealed class SelectionOwner
	{
		private readonly Action m_clear;

		internal SelectionOwner(Action clear) => m_clear = clear;

		internal void clear() => m_clear();
	}
}
