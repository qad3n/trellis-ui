using System;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Trellis
{
	internal static class GlyphCache
	{
		private static class Requests
		{
			internal const int kCacheMax = 1 << 10;
			internal const int kRefreshFrames = 120;
		}

		private readonly record struct RequestKey(IntPtr font, int fontSize, FontStyle style, string text);

		// verdana covers ascii and the legacy Font API is char based so surrogates cant be tested
		private const char kFirstTested = '\u0080';
		private const string kCodepointFormat = "X4";
		private const int kScanMax = 1 << 8;
		private const string kInjectedRequest = "RequestCharactersInTexture_Injected";
		private const BindingFlags kAnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

		private static readonly EvictingCache<string, bool> kScannedText = new EvictingCache<string, bool>(GlyphCache.kScanMax);

		// unity 6 passes the text through a span wrapper the interop layer generates broken so imgui fills its own glyphs there
		private static readonly Action<Font, string, int, FontStyle> kRequestCharacters = GlyphCache.bindRequest();

		private static readonly EvictingCache<RequestKey, int> kRequestedFrame = new EvictingCache<RequestKey, int>(Requests.kCacheMax);

		internal static void request(Font font, string text, int fontSize, FontStyle style)
		{
			if (GlyphCache.kRequestCharacters == null || !Live.alive(font))
				return;
			if (string.IsNullOrEmpty(text))
				return;

			RequestKey key = new RequestKey(font.Pointer, fontSize, style, text);

			int frame = Live.frameCount;
			if (GlyphCache.kRequestedFrame.tryFind(key, out int last) && frame - last < Requests.kRefreshFrames)
				return;

			GlyphCache.kRequestedFrame.set(key, frame);

			GlyphCache.kRequestCharacters(font, text, fontSize, style);
		}

		internal static void requestBoth(Font font, string text, int fontSize)
		{
			GlyphCache.request(font, text, fontSize, FontStyle.Normal);
			GlyphCache.request(font, text, fontSize, FontStyle.Bold);
		}

		// tofu copied out of the game arrives as 25A1 which the font covers lol
		internal static void logMissing(string text, string ctx)
		{
			if (!UiLog.debugEnabled)
				return;
			if (string.IsNullOrEmpty(text))
				return;
			if (GlyphCache.kScannedText.tryFind(text, out bool scanned))
				return;

			Font font = UiFont.resolved;
			if (!Live.alive(font))
				return;

			GlyphCache.kScannedText.set(text, true);

			StringBuilder missing = null;
			for (int i = 0; i < text.Length; i++)
			{
				char character = text[i];
				if (character < GlyphCache.kFirstTested || char.IsSurrogate(character))
					continue;
				if (font.HasCharacter(character))
					continue;

				missing ??= new StringBuilder();
				if (missing.Length > 0)
					missing.Append(' ');

				missing.Append("U+").Append(((int)character).ToString(GlyphCache.kCodepointFormat));
			}
			if (missing == null)
				return;

			UiLog.debug($"[GlyphCache.logMissing] {ctx}: missing {missing} in \"{text}\"");
		}

		private static Action<Font, string, int, FontStyle> bindRequest()
		{
			MethodInfo injected = typeof(Font).GetMethod(GlyphCache.kInjectedRequest, GlyphCache.kAnyStatic);
			if (injected == null || injected.GetParameters()[1].ParameterType.IsByRef)
				return null;

			MethodInfo request = typeof(Font).GetMethod(nameof(Font.RequestCharactersInTexture), new[] { typeof(string), typeof(int), typeof(FontStyle) });
			return request == null ? null : (Action<Font, string, int, FontStyle>)Delegate.CreateDelegate(typeof(Action<Font, string, int, FontStyle>), request);
		}
	}
}
