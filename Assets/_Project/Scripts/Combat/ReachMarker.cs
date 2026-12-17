using UnityEngine;
using UnityEngine.Rendering;

namespace Dungeon.Combat
{
    public sealed class ReachMarker : MonoBehaviour
    {
        const int Segments = 48;

        private LineRenderer line;
        private Material material;

        public void Show(float radius, Color color)
        {
            if (line == null)
                CreateLine();

            line.enabled = radius > 0.05f;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = Segments;
            if (material != null)
            {
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", color);
                material.color = color;
            }

            var points = new Vector3[Segments];
            for (var i = 0; i < Segments; i++)
            {
                var angle = i * Mathf.PI * 2f / Segments;
                points[i] = new Vector3(Mathf.Cos(angle) * radius, 0.06f, Mathf.Sin(angle) * radius);
            }

            line.SetPositions(points);
        }

        public void Hide()
        {
            if (line != null)
                line.enabled = false;
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }

        private void CreateLine()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.widthMultiplier = 0.12f;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.sortingOrder = 2;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            line.sharedMaterial = material;
        }
    }
}
