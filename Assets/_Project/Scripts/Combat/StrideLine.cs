using UnityEngine;
using UnityEngine.Rendering;

namespace Dungeon.Combat
{
    public sealed class StrideLine : MonoBehaviour
    {
        const float Lift = 0.02f;
        const float Width = 0.08f;

        static readonly Color Ink = new Color(0.86f, 0.93f, 0.96f, 1f);
        static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);

        private LineRenderer line;
        private Material material;
        private Transform stroke;

        public bool Visible => line != null && line.enabled;

        public void Show(Vector3[] worldPoints)
        {
            if (PathSpan.Length(worldPoints) <= 0.05f)
            {
                Hide();
                return;
            }

            Ensure();
            line.enabled = true;
            line.positionCount = worldPoints.Length;
            for (var i = 0; i < worldPoints.Length; i++)
            {
                var point = worldPoints[i];
                point.y += Lift;
                line.SetPosition(i, point);
            }

            stroke.rotation = Flat;
        }

        public void Hide()
        {
            if (line != null)
                line.enabled = false;
        }

        private void LateUpdate()
        {
            if (line != null && line.enabled)
                stroke.rotation = Flat;
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }

        private void Ensure()
        {
            if (line != null)
                return;

            var child = new GameObject("Stride");
            child.transform.SetParent(transform, false);
            stroke = child.transform;
            stroke.rotation = Flat;

            line = child.AddComponent<LineRenderer>();
            line.loop = false;
            line.useWorldSpace = true;
            line.widthMultiplier = Width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.TransformZ;
            line.textureMode = LineTextureMode.Stretch;
            line.sortingOrder = 0;
            line.enabled = false;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", Ink);
            material.color = Ink;
            line.startColor = Ink;
            line.endColor = Ink;
            line.sharedMaterial = material;
        }
    }
}
