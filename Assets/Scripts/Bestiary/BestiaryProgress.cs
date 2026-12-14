using System;
using System.Collections.Generic;
using UnityEngine;

public interface IBestiaryProgressStore
{
    int Read(string key);
    void Write(string key, int value);
    void Save();
}

public sealed class PlayerPrefsBestiaryStore : IBestiaryProgressStore
{
    public const string DefaultPrefix = "TFB.Bestiary.v1.";
    private readonly string prefix;
    public PlayerPrefsBestiaryStore(string prefix = DefaultPrefix) { this.prefix = prefix; }
    public int Read(string key) => PlayerPrefs.GetInt(prefix + key, 0);
    public void Write(string key, int value) => PlayerPrefs.SetInt(prefix + key, value);
    public void Save() => PlayerPrefs.Save();
}

/// <summary>Only confirmed defeats count. Death restores the last completed level's snapshot.</summary>
public static class BestiaryProgress
{
    private const string CheckpointPrefix = "checkpoint.";
    private const string CheckpointValidKey = "checkpoint.valid";
    private static IBestiaryProgressStore store = new PlayerPrefsBestiaryStore();
    private static readonly Dictionary<BestiarySpecies, int> counts = new Dictionary<BestiarySpecies, int>();
    public static event Action<BestiarySpecies, int> DefeatRecorded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        store = new PlayerPrefsBestiaryStore();
        counts.Clear();
        DefeatRecorded = null;
    }

#if UNITY_EDITOR
    // Each press of Play in the editor is a new run, even when it starts in a level scene.
    // Scene changes during that Play session do not call this hook again.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeginFreshEditorPlaySession() => BeginNewRun();

    [UnityEditor.InitializeOnLoadMethod]
    private static void RegisterEditorPlayStop()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnEditorPlayModeChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnEditorPlayModeChanged;
    }

    private static void OnEditorPlayModeChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
        UseStore(new PlayerPrefsBestiaryStore());
        BeginNewRun();
    }
#endif

    // Explicit stable keys: renaming the display name does not lose saved progress.
    public static string SaveKey(BestiarySpecies species)
    {
        switch (species)
        {
            case BestiarySpecies.Murcielago: return "bat";
            case BestiarySpecies.Sapo: return "frog";
            case BestiarySpecies.Aguila: return "eagle";
            case BestiarySpecies.Slime: return "slime";
            case BestiarySpecies.MurcielagoUmbrio: return "shadow_bat";
            default: throw new ArgumentOutOfRangeException(nameof(species));
        }
    }

    public static int Count(BestiarySpecies species)
    {
        if (!counts.TryGetValue(species, out var count))
        {
            count = Mathf.Max(0, store.Read(SaveKey(species)));
            counts[species] = count;
        }
        return count;
    }

    public static bool IsUnlocked(BestiaryEntry entry) => entry != null && Count(entry.species) >= Mathf.Max(1, entry.defeatsRequired);

    public static int UnlockedCount(BestiaryCatalog catalog)
    {
        int result = 0;
        if (catalog != null)
            foreach (var entry in catalog.entries) if (IsUnlocked(entry)) result++;
        return result;
    }

    public static void RecordDefeat(BestiarySpecies species)
    {
        int previous = Count(species);
        int count = previous == int.MaxValue ? previous : previous + 1;
        counts[species] = count;
        store.Write(SaveKey(species), count);
        store.Save();
        DefeatRecorded?.Invoke(species, count);
    }

    /// <summary>Starting from the main menu begins a fresh run and clears the old checkpoint.</summary>
    public static void BeginNewRun()
    {
        foreach (BestiarySpecies species in Enum.GetValues(typeof(BestiarySpecies)))
        {
            counts[species] = 0;
            store.Write(SaveKey(species), 0);
            store.Write(CheckpointPrefix + SaveKey(species), 0);
        }
        store.Write(CheckpointValidKey, 0);
        store.Save();
    }

    /// <summary>Finishing level 1 locks in every species count earned so far.</summary>
    public static void CommitLevel1()
    {
        foreach (BestiarySpecies species in Enum.GetValues(typeof(BestiarySpecies)))
            store.Write(CheckpointPrefix + SaveKey(species), Count(species));
        store.Write(CheckpointValidKey, 1);
        store.Save();
    }

    /// <summary>Level 1 starts over; level 2 keeps only the level 1 checkpoint.</summary>
    public static void RollbackAfterDeath(string sceneName)
    {
        bool keepCheckpoint = sceneName == "Nivel_2" && store.Read(CheckpointValidKey) == 1;
        foreach (BestiarySpecies species in Enum.GetValues(typeof(BestiarySpecies)))
        {
            int restored = keepCheckpoint ? Mathf.Max(0, store.Read(CheckpointPrefix + SaveKey(species))) : 0;
            counts[species] = restored;
            store.Write(SaveKey(species), restored);
        }
        if (!keepCheckpoint && sceneName == "Nivel_1")
        {
            foreach (BestiarySpecies species in Enum.GetValues(typeof(BestiarySpecies)))
                store.Write(CheckpointPrefix + SaveKey(species), 0);
            store.Write(CheckpointValidKey, 0);
        }
        store.Save();
    }

    /// <summary>Allows isolated validation and future save slots without changing the game's saved counts.</summary>
    public static void UseStore(IBestiaryProgressStore progressStore)
    {
        store = progressStore ?? throw new ArgumentNullException(nameof(progressStore));
        counts.Clear();
    }
}
