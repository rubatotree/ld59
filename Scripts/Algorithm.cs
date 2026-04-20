using System;

public static class Algorithm
{
	public static void ResolveBeatState(float totalBeatsAbsolute, int signature, out int bar, out int beat, out int quarterBeat)
	{
		int safeSignature = Math.Max(1, signature);
		double totalBeats = Math.Max(0.0, totalBeatsAbsolute);
		int beatIndex = (int)Math.Floor(totalBeats);
		int quarterIndex = (int)Math.Floor(totalBeats * 4.0);

		bar = (beatIndex / safeSignature) + 1;
		beat = (beatIndex % safeSignature) + 1;
		quarterBeat = (quarterIndex % 4) + 1;
	}
}
