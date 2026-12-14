using System;
using UnityEngine;

// Remembers which keepsakes the player has collected.
// It is a static class, so it needs no object in the scene and it survives scene changes.
public static class GameProgress
{
    public const string WelcomeScene = "Welcome";
    public const string VillageScene = "village";

    // The ids you use when calling Collect(...)
    public static readonly string[] Ids = { "explorer", "potion", "gardener" };
    static readonly string[] Names = { "Star Charm", "Moon Vial", "Blossom Seed" };
    static readonly bool[] got = new bool[3];

    // FairyUI listens to this to show the pop-up
    public static event Action<string> OnCollected;

    public static int Count
    {
        get
        {
            int n = 0;
            foreach (bool b in got) if (b) n++;
            return n;
        }
    }

    public static bool HasAll => Count == Ids.Length;

    public static bool Has(string id)
    {
        int i = Array.IndexOf(Ids, id);
        return i >= 0 && got[i];
    }

    public static string NameOf(string id)
    {
        int i = Array.IndexOf(Ids, id);
        return i >= 0 ? Names[i] : id;
    }

    public static void Collect(string id)
    {
        int i = Array.IndexOf(Ids, id);
        if (i < 0)
        {
            Debug.LogWarning("GameProgress: unknown keepsake id '" + id + "'");
            return;
        }
        if (got[i]) return; // already have it, do nothing
        got[i] = true;
        Debug.Log("Keepsake collected: " + Names[i] + " (" + Count + "/3)");
        OnCollected?.Invoke(id);
    }

    public static void ResetAll()
    {
        Array.Clear(got, 0, got.Length);
    }

    // Makes sure every Play press starts fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        ResetAll();
        OnCollected = null;
    }
}