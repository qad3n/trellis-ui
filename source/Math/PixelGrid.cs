using System.Runtime.CompilerServices;

namespace Trellis
{
	internal static class PixelGrid
	{
		// half to even gives equal spans different pixel counts
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float round(float value) => FastMath.floor(value + 0.5f);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float snap(float value, float density)
		{
			if (density <= 0f)
				return value;

			return PixelGrid.round(value * density) / density;
		}

		// the phase is where the local origin sits on the device grid in units
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float snap(float value, float density, float phase) => PixelGrid.snap(value + phase, density) - phase;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float snapSize(float size, float density)
		{
			if (density <= 0f)
				return size;

			return FastMath.max(1f, PixelGrid.round(size * density)) / density;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float ceil(float value, float density)
		{
			if (density <= 0f)
				return value;

			return FastMath.ceil(value * density) / density;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float snapBand(float start, float size, float snappedSize, float density)
		{
			if (density <= 0f)
				return start;

			float centre = (start + size * 0.5f) * density;
			return PixelGrid.round(centre - snappedSize * density * 0.5f) / density;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static float snapBand(float start, float size, float snappedSize, float density, float phase) => PixelGrid.snapBand(start + phase, size, snappedSize, density) - phase;
	}
}
