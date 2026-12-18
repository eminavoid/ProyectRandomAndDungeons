using UnityEngine;

namespace Dungeon.View
{
    public readonly struct Glance
    {
        public readonly bool Visible;
        public readonly LightBand Band;
        public readonly bool Gray;
        public readonly bool LightlyObscured;

        public Glance(bool visible, LightBand band, bool gray, bool lightlyObscured)
        {
            Visible = visible;
            Band = band;
            Gray = gray;
            LightlyObscured = lightlyObscured;
        }
    }

    public static class Vision
    {
        public const float Horizon = 96f;

        public static void Refresh()
        {
            foreach (var source in LightSource.All)
                source.Cast();
        }

        public static LightBand Illumination(Vector3 point)
        {
            var best = LightBand.Dark;
            foreach (var source in LightSource.All)
            {
                var flat = point - source.transform.position;
                flat.y = 0f;
                var distance = flat.magnitude;
                if (distance > source.DimMeters)
                    continue;
                if (distance > source.ClearToward(point) + 0.02f)
                    continue;
                if (distance <= source.BrightMeters)
                    return LightBand.Bright;
                best = LightBand.Dim;
            }

            return best;
        }

        public static bool Sees(Vector3 fromFeet, Vector3 toFeet, float darkvisionMeters)
        {
            return GlanceAt(fromFeet, toFeet, darkvisionMeters).Visible;
        }

        public static Glance GlanceAt(Vector3 fromFeet, Vector3 toFeet, float darkvisionMeters)
        {
            Refresh();
            if (!SightQuery.Reaches(fromFeet, toFeet, Horizon))
                return default;

            var band = Illumination(toFeet);
            var offset = toFeet - fromFeet;
            offset.y = 0f;
            var inDarkvision = offset.magnitude <= darkvisionMeters;
            if (band == LightBand.Dark)
            {
                if (!inDarkvision)
                    return default;
                return new Glance(true, LightBand.Dim, true, true);
            }

            if (band == LightBand.Dim && inDarkvision)
                return new Glance(true, LightBand.Bright, false, false);

            var obscured = band == LightBand.Dim;
            return new Glance(true, band, false, obscured);
        }
    }
}
