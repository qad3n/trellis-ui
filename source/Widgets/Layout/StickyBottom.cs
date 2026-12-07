namespace Trellis
{
	internal sealed class StickyBottom
	{
		private const float kDefaultEpsilon = 4f;
		private const float kDefaultIdle = 2f;

		private readonly float m_epsilon;
		private readonly float m_idleSeconds;
		private bool m_stuck;
		private float m_scrollTime;

		internal StickyBottom(float idleSeconds = StickyBottom.kDefaultIdle, float epsilon = StickyBottom.kDefaultEpsilon)
		{
			m_epsilon = epsilon;
			m_idleSeconds = idleSeconds;
			m_stuck = true;
			m_scrollTime = float.NegativeInfinity;
		}

		internal bool stuck => m_stuck;

		internal void reset()
		{
			m_stuck = true;
			m_scrollTime = float.NegativeInfinity;
		}

		internal void noteScroll(float y, float maxY)
		{
			m_scrollTime = Gui.unscaledTime;

			if (maxY <= 0f)
			{
				m_stuck = true;
				return;
			}
			m_stuck = y >= maxY - m_epsilon;
		}

		internal float follow(float y, float maxY)
		{
			if (m_stuck)
				return maxY;

			return FastMath.clamp(y, 0f, maxY);
		}

		internal void onGrowth(bool grew, float maxY, ref float scroll)
		{
			if (!grew)
				return;
			if (!(m_stuck || Gui.unscaledTime - m_scrollTime >= m_idleSeconds))
				return;

			scroll = maxY;

			m_stuck = true;
		}
	}
}
