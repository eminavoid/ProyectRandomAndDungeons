using System.Collections.Generic;
using UnityEngine;

namespace Dungeon.View
{
    public sealed class SightConcealment : MonoBehaviour
    {
        static readonly Color MemoryTint = new Color(0.48f, 0.48f, 0.50f, 1f);

        private struct Ink
        {
            public Renderer Renderer;
            public Color Color;
            public bool Line;
            public Color Start;
            public Color End;
        }

        private enum Veil
        {
            Present,
            Memory,
            Hidden
        }

        private SightMemory memory;
        private readonly List<Ink> inks = new List<Ink>();
        private int childCount = -1;
        private Veil veil = Veil.Present;

        public void Bind(SightMemory sight)
        {
            memory = sight;
        }

        private void LateUpdate()
        {
            if (childCount != transform.childCount)
            {
                if (veil != Veil.Present)
                    Apply(Veil.Present);
                Remember();
                childCount = transform.childCount;
                Apply(veil);
            }

            var next = Veil.Hidden;
            if (memory != null && memory.IsRevealed(transform.position))
                next = memory.IsVisible(transform.position) ? Veil.Present : Veil.Memory;
            if (next == veil && childCount >= 0)
                return;

            veil = next;
            Apply(veil);
        }

        private void Remember()
        {
            if (veil != Veil.Present)
                Apply(Veil.Present);

            inks.Clear();
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                renderer.forceRenderingOff = false;
                var ink = new Ink { Renderer = renderer, Color = renderer.sharedMaterial != null ? renderer.sharedMaterial.color : Color.white };
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_BaseColor"))
                    ink.Color = renderer.sharedMaterial.GetColor("_BaseColor");

                if (renderer is LineRenderer line)
                {
                    ink.Line = true;
                    ink.Start = line.startColor;
                    ink.End = line.endColor;
                }

                inks.Add(ink);
            }
        }

        private void Apply(Veil next)
        {
            var memoryGrey = next == Veil.Memory;
            for (var i = 0; i < inks.Count; i++)
            {
                var ink = inks[i];
                if (ink.Renderer == null)
                    continue;

                ink.Renderer.forceRenderingOff = next == Veil.Hidden;
                if (!memoryGrey)
                    ink.Renderer.SetPropertyBlock(null);
                else
                {
                    var color = Color.Lerp(Desaturate(ink.Color), MemoryTint, 0.72f);
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", color);
                    ink.Renderer.SetPropertyBlock(block);
                }

                if (!ink.Line || ink.Renderer is not LineRenderer line)
                    continue;

                var start = memoryGrey ? Color.Lerp(Desaturate(ink.Start), MemoryTint, 0.72f) : ink.Start;
                var end = memoryGrey ? Color.Lerp(Desaturate(ink.End), MemoryTint, 0.72f) : ink.End;
                line.startColor = start;
                line.endColor = end;
            }
        }

        private static Color Desaturate(Color color)
        {
            var luma = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
            return new Color(luma, luma, luma, color.a);
        }
    }
}
