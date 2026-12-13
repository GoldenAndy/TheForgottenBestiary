using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BestiaryCheckpointValidation
{
    private sealed class MemoryStore : IBestiaryProgressStore
    {
        private readonly Dictionary<string, int> values = new Dictionary<string, int>();
        public int Read(string key) => values.TryGetValue(key, out int value) ? value : 0;
        public void Write(string key, int value) => values[key] = value;
        public void Save() { }
    }

    [MenuItem("Tools/The Forgotten Bestiary/Validar puntos de control")]
    public static void Run()
    {
        var store = new MemoryStore();
        BestiaryProgress.UseStore(store);
        try
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BestiaryCatalog>("Assets/Bestiary/BestiaryCatalog.asset");
            var batEntry = Array.Find(catalog.entries, entry => entry.species == BestiarySpecies.Murcielago);
            var bossEntry = Array.Find(catalog.entries, entry => entry.species == BestiarySpecies.MurcielagoUmbrio);
            BestiaryProgress.BeginNewRun();
            Repeat(BestiarySpecies.Murcielago, 5);
            Require(BestiaryProgress.IsUnlocked(batEntry), "Cinco murciélagos revelan su entrada");
            BestiaryProgress.RollbackAfterDeath("Nivel_1");
            Require(BestiaryProgress.Count(BestiarySpecies.Murcielago) == 0, "Nivel 1 debe perder sus cinco murciélagos");
            Require(!BestiaryProgress.IsUnlocked(batEntry), "La entrada debe volver a estar sellada");

            Repeat(BestiarySpecies.Murcielago, 5);
            Repeat(BestiarySpecies.Sapo, 2);
            BestiaryProgress.CommitLevel1();
            Repeat(BestiarySpecies.Murcielago, 5);
            Repeat(BestiarySpecies.Slime, 1);
            Repeat(BestiarySpecies.MurcielagoUmbrio, 1);
            Require(BestiaryProgress.Count(BestiarySpecies.Murcielago) == 10, "El jefe se desbloquea con diez");
            Require(BestiaryProgress.IsUnlocked(bossEntry), "La derrota del jefe revela su propia entrada");
            BestiaryProgress.RollbackAfterDeath("Nivel_2");
            BestiaryProgress.UseStore(store); // Simula una recarga de escena y caché.
            Require(BestiaryProgress.Count(BestiarySpecies.Murcielago) == 5, "Nivel 2 debe volver a cinco murciélagos");
            Require(BestiaryProgress.IsUnlocked(batEntry), "La entrada conseguida en nivel 1 permanece");
            Require(BestiaryProgress.Count(BestiarySpecies.Sapo) == 2, "Las victorias de nivel 1 se conservan");
            Require(BestiaryProgress.Count(BestiarySpecies.Slime) == 0, "Las victorias de nivel 2 se pierden");
            Require(BestiaryProgress.Count(BestiarySpecies.MurcielagoUmbrio) == 0, "La entrada del jefe vuelve a sellarse tras morir en nivel 2");
            Repeat(BestiarySpecies.Murcielago, 5);
            Require(BestiaryProgress.Count(BestiarySpecies.Murcielago) == 10, "Se puede volver a invocar al jefe jugando");
            BestiaryProgress.BeginNewRun();
            Require(BestiaryProgress.Count(BestiarySpecies.Murcielago) == 0, "Una partida nueva limpia el progreso");
            Debug.Log("PASS: derrota en nivel 1, control de nivel 1, derrota en nivel 2 y nueva partida.");
        }
        finally { BestiaryProgress.UseStore(new PlayerPrefsBestiaryStore()); }
    }

    private static void Repeat(BestiarySpecies species, int times)
    {
        for (int i = 0; i < times; i++) BestiaryProgress.RecordDefeat(species);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
