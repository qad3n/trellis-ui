namespace Trellis
{
	internal readonly struct SolverToken
	{
		internal readonly float m_stepSeconds;
		internal readonly float m_maxCatchup;
		internal readonly float m_restPx;
		internal readonly float m_restLight;

		internal SolverToken(float stepSeconds, float maxCatchup, float restPx, float restLight)
		{
			m_stepSeconds = stepSeconds;
			m_maxCatchup = maxCatchup;
			m_restPx = restPx;
			m_restLight = restLight;
		}
	}
}
