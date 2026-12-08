using System;
using System.Collections.Generic;
using BlacksmithMap.Crafting;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // While an untouched bar is on the anvil, the A button (P on the keyboard) changes the
    // pattern, and a white silhouette beside the bar shows what it will become.
    public class PatternPicker : IDisposable, IPatternChooser
    {
        const float Aside = 0.14f, Above = 0.04f;

        readonly ForgePattern[] patterns;
        readonly PatternChoice[] choices;
        readonly GameObject preview;
        readonly MeshFilter filter;

        Workpiece piece;        // null when there is nothing to choose
        Mesh mesh;
        int selected;           // kept from one bar to the next
        bool dirty;

        public ForgePattern Selected => patterns[selected];

        public PatternPicker(Material material, ForgePattern[] patterns)
        {
            this.patterns = patterns;
            choices = new PatternChoice[patterns.Length];
            for (int i = 0; i < patterns.Length; i++)
                choices[i] = new PatternChoice(patterns[i].Name, patterns[i].IsGuard ? "Guard" : patterns[i].Hafted ? "Head" : "Blade");
            preview = new GameObject("ForgePattern");
            filter = preview.AddComponent<MeshFilter>();
            preview.AddComponent<MeshRenderer>().sharedMaterial = material;
            preview.SetActive(false);
            PatternButton.Add(this);
        }

        public void Dispose() => PatternButton.Remove(this);

        public bool IsChoosing => piece;
        public Vector3 ChoicePoint => piece.transform.position;

        public bool IsChoosingFor(Workpiece work) => piece && work == piece;

        public IReadOnlyList<PatternChoice> Choices => choices;
        public int ChoiceIndex => selected;

        public void Choose(int index)
        {
            if (!piece || index < 0 || index >= patterns.Length) return;
            selected = index;
            dirty = true;
        }

        public void NextPattern()
        {
            if (!piece) return;
            selected = (selected + 1) % patterns.Length;
            dirty = true;
        }

        public void Tick(Workpiece onAnvil)
        {
            if (patterns.Length == 0) return;
            var open = onAnvil && onAnvil.Progress <= 0f && !onAnvil.IsFinished ? onAnvil : null;
            if (open != piece) dirty = true;
            piece = open;

            if (preview.activeSelf != (bool)piece) preview.SetActive(piece);
            if (!piece) return;

            piece.Style = Selected;
            if (dirty) Rebuild();
            Place();
        }

        void Rebuild()
        {
            dirty = false;
            if (mesh) UnityEngine.Object.Destroy(mesh);

            var shape = piece.CreateShape(Selected);
            shape.Build(1f);
            mesh = shape.Mesh;
            filter.sharedMesh = mesh;
        }

        // On the far side of the bar, so it does not hide where the hammer goes.
        void Place()
        {
            var bar = piece.transform;
            Vector3 away = Vector3.forward;
            var camera = Camera.main;
            if (camera) away = bar.position - camera.transform.position;
            away.y = 0f;

            preview.transform.SetPositionAndRotation(
                bar.position + away.normalized * Aside + Vector3.up * Above, bar.rotation);
            preview.transform.localScale = bar.lossyScale;
        }
    }
}
