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
            Dim,
            Darkvision,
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
            if (memory != null)
            {
                var glance = memory.GlanceAt(transform.position);
                if (glance.Visible)
                    next = glance.Gray ? Veil.Darkvision : glance.Band == LightBand.Dim ? Veil.Dim : Veil.Present;
                else if (memory.IsRevealed(transform.position))
                    next = Veil.Memory;
            }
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
            var tint = next == Veil.Memory || next == Veil.Darkvision || next == Veil.Dim;
            for (var i = 0; i < inks.Count; i++)
            {
                var ink = inks[i];
                if (ink.Renderer == null)
                    continue;

                ink.Renderer.forceRenderingOff = next == Veil.Hidden;
                if (!tint)
                    ink.Renderer.SetPropertyBlock(null);
                else
                {
                    var color = Paint(ink.Color, next);
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", color);
                    ink.Renderer.SetPropertyBlock(block);
                }

                if (!ink.Line || ink.Renderer is not LineRenderer line)
                    continue;

                line.startColor = tint ? Paint(ink.Start, next) : ink.Start;
                line.endColor = tint ? Paint(ink.End, next) : ink.End;
            }
        }

        private static Color Paint(Color color, Veil veil)
        {
            if (veil == Veil.Dim)
                return color * 0.58f;

            var luma = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
            var grey = new Color(luma, luma, luma, color.a);
            var mix = veil == Veil.Darkvision ? 0.45f : 0.72f;
            return Color.Lerp(grey, MemoryTint, mix);
        }
    }
}
