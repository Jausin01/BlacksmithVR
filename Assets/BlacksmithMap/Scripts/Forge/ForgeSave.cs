using System;
using System.Collections.Generic;
using BlacksmithMap.Collect;
using BlacksmithMap.Player;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Saves the work in progress: bars, blades, forged guards, swords with their parts and gem, and the loose
    // ready made parts. Loading removes what is there and builds the saved pieces again, where they were.
    public class ForgeSave : MonoBehaviour, ISaveable
    {
        [Serializable]
        class SavedPiece
        {
            public string metal;
            public Vector3 position;
            public Quaternion rotation;
            public Workpiece.State state;
        }

        [Serializable]
        class SavedPart
        {
            public int kind;
            public string style, wood;
            public Vector3 position;
            public Quaternion rotation;
        }

        [Serializable]
        class Saved
        {
            public SavedPiece[] pieces = Array.Empty<SavedPiece>();
            public SavedPart[] parts = Array.Empty<SavedPart>();
        }

        [SerializeField] ItemCatalog catalog;
        [SerializeField] AnvilForging anvil;
        [SerializeField] PartLibrary library;

        public string SaveKey => "forge";

        void OnEnable() => SaveSystem.Register(this);
        void OnDisable() => SaveSystem.Unregister(this);

        public string Capture()
        {
            var pieces = new List<SavedPiece>();
            foreach (var ingot in Ingot.All)
            {
                if (!ingot.TryGetComponent<Workpiece>(out var work) || !work.Metal) continue;
                pieces.Add(new SavedPiece
                {
                    metal = work.Metal.name,
                    position = ingot.transform.position,
                    rotation = ingot.transform.rotation,
                    state = work.Capture()
                });
            }

            var parts = new List<SavedPart>();
            foreach (var carryable in Carryable.Carryables)
            {
                if (!(carryable is SwordPart part)) continue;   // parts on a sword are inside the piece
                parts.Add(new SavedPart
                {
                    kind = (int)part.kind, style = part.style, wood = part.wood ? part.wood.name : "",
                    position = part.transform.position, rotation = part.transform.rotation
                });
            }
            return JsonUtility.ToJson(new Saved { pieces = pieces.ToArray(), parts = parts.ToArray() });
        }

        public void Restore(string json)
        {
            if (!catalog || !catalog.inventory) return;
            var saved = JsonUtility.FromJson<Saved>(json);

            Clear();
            foreach (var piece in saved.pieces) RestorePiece(piece);
            foreach (var part in saved.parts) RestoreLoosePart(part);
        }

        // What is in the forge now goes away: the saved game replaces it.
        static void Clear()
        {
            foreach (var carryable in new List<Carryable>(Carryable.Carryables))
            {
                if (!(carryable is Ingot) && !(carryable is SwordPart)) continue;
                foreach (var hand in PlayerHand.All)
                    if (hand.Carried == carryable) hand.Carried = null;
                Destroy(carryable.gameObject);
            }
        }

        void RestorePiece(SavedPiece saved)
        {
            var work = Build(saved.metal, saved.position, saved.rotation, saved.state, FindPattern(saved.state.pattern));
            if (!work || !work.TryGetComponent<SwordAssembly>(out var assembly)) return;

            var state = saved.state;
            if (state.hasGuard && state.guard != null) RestoreGuard(assembly, state.guard);
            if (state.hasGrip && state.grip != null) RestoreLoose(assembly, state.grip);
            if (!string.IsNullOrEmpty(state.gem))
            {
                var gem = catalog.Spawn(FindItem(state.gem), saved.position, false);
                if (gem) assembly.RestoreGem(gem);
            }
        }

        // A fresh bar of the metal, shaped as the save says.
        Workpiece Build(string metalName, Vector3 position, Quaternion rotation, Workpiece.State state, ForgePattern pattern)
        {
            var metal = FindMetal(metalName);
            if (!metal || !metal.barPrefab) return null;

            var bar = Instantiate(metal.barPrefab, position, rotation);
            bar.gameObject.SetActive(true);
            var work = bar.GetComponent<Workpiece>();
            work.Restore(state, pattern);
            return work;
        }

        void RestoreGuard(SwordAssembly assembly, Workpiece.PartRecord record)
        {
            if (!record.forged) { RestoreLoose(assembly, record); return; }

            // A finished guard of its own metal and pattern, then fitted where it was on the sword.
            var state = new Workpiece.State { pattern = record.style, progress = 1f, hits = 1, finished = true, celsius = 20f };
            var guard = Build(record.metal, assembly.transform.position, assembly.transform.rotation, state, FindPattern(record.style));
            if (guard) assembly.RestoreForgedGuard(guard, record);
        }

        void RestoreLoose(SwordAssembly assembly, Workpiece.PartRecord record)
        {
            var prefab = library ? library.Find((PartKind)record.kind, record.style) : null;
            if (prefab) assembly.RestorePart(prefab, FindItem(record.wood));
        }

        void RestoreLoosePart(SavedPart saved)
        {
            var prefab = library ? library.Find((PartKind)saved.kind, saved.style) : null;
            if (!prefab) return;

            var part = Instantiate(prefab, saved.position, saved.rotation);
            part.gameObject.SetActive(true);
            part.wood = FindItem(saved.wood);
        }

        ItemDefinition FindItem(string itemName)
        {
            if (string.IsNullOrEmpty(itemName)) return null;
            foreach (var item in catalog.inventory.Items)
                if (item && item.name == itemName) return item;
            return null;
        }

        // The metals are the ones the ores melt into.
        MetalDefinition FindMetal(string metalName)
        {
            foreach (var item in catalog.inventory.Items)
                if (item && item.melts && item.melts.name == metalName) return item.melts;
            return null;
        }

        ForgePattern FindPattern(string patternName)
        {
            if (string.IsNullOrEmpty(patternName) || !anvil) return null;
            foreach (var pattern in anvil.patterns)
                if (pattern && pattern.name == patternName) return pattern;
            return null;
        }
    }
}
