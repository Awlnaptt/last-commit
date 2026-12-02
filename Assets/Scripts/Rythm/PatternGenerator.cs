using System.Collections.Generic;
using UnityEngine;

public static class PatternGenerator
{
    public static PatternData Generate(float bpm, int motifNotes, int repeats, float step,
                                       float startBeat = 4f, int seed = -1, float variation = 0.25f)
    {
        var rng = seed >= 0 ? new System.Random(seed) : new System.Random();
        var p = ScriptableObject.CreateInstance<PatternData>();
        p.bpm = bpm;

        int[] motif = new int[motifNotes];
        for (int i = 0; i < motifNotes; i++)
            motif[i] = i == 0 ? rng.Next(0, 3) : OtherLane(rng, motif[i - 1]);

        var list = new List<NoteEntry>();
        float beat = startBeat;

        for (int r = 0; r < repeats; r++)
        {
            for (int i = 0; i < motifNotes; i++)
            {
                int lane = motif[i];
                if (r > 0 && rng.NextDouble() < variation) lane = rng.Next(0, 3);

                list.Add(new NoteEntry { beat = beat, lane = lane });
                beat += step;
            }
            beat += step;   // jeda napas antar pengulangan
        }

        p.notes = list.ToArray();
        return p;
    }

    static int OtherLane(System.Random rng, int prev)
    {
        int n;
        do { n = rng.Next(0, 3); } while (n == prev);
        return n;
    }

    public static int StableSeed(string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return Mathf.Abs(h);
    }
}