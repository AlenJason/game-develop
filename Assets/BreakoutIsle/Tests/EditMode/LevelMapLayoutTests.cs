using NUnit.Framework;
using UnityEngine;
using BreakoutIsle.Editor;

namespace BreakoutIsle.Tests
{
    public sealed class LevelMapLayoutTests
    {
        [Test]
        public void DefaultMapLayoutIncludesLevel01ExitTunnel()
        {
            var layout = BreakoutUiBuilder.CreateLevel01MapLayout();

            Assert.That(layout.levelTitle, Is.EqualTo("NHÀ TÙ · MÀN 01/10"));
            Assert.That(layout.worldBounds, Is.EqualTo(new Rect(2f, 2f, 42f, 20f)));
            Assert.That(layout.useReadableFloorplan, Is.True);
            Assert.That(layout.regions, Has.Length.EqualTo(9));
            Assert.That(layout.markers, Has.Some.Matches<LevelMapMarker>(m =>
                m.name == "Vent entry marker" && m.worldPosition == new Vector2(8f, 10.5f)));
            Assert.That(layout.markers, Has.Some.Matches<LevelMapMarker>(m =>
                m.name == "Vent outlet marker" && m.worldPosition == new Vector2(19f, 10.5f)));
            Assert.That(layout.regions, Has.Some.Matches<LevelMapRegion>(
                region => region.name == "Vent duct" && region.worldRect == new Rect(7, 11, 13, 1)));
            Assert.That(layout.markers[0].worldPosition, Is.EqualTo(new Vector2(43f, 13.5f)));
            Assert.That(layout.regions, Has.Some.Matches<LevelMapRegion>(
                region => region.name == "Exit wing" && region.worldRect == new Rect(35, 12, 9, 3)));
        }

        [Test]
        public void NormalizedMarkersUseTheAuthoredLevelBounds()
        {
            var bounds = new Rect(2f, 2f, 42f, 26f);
            var gate = BreakoutUiBuilder.NormalizeMapPosition(bounds, new Vector2(38f, 13f));

            Assert.That(gate.x, Is.EqualTo(36f / 42f).Within(0.0001f));
            Assert.That(gate.y, Is.EqualTo(11f / 26f).Within(0.0001f));
            Assert.That(BreakoutUiBuilder.NormalizeMapPosition(bounds, new Vector2(2f, 2f)), Is.EqualTo(Vector2.zero));
            Assert.That(BreakoutUiBuilder.NormalizeMapPosition(bounds, new Vector2(44f, 28f)), Is.EqualTo(Vector2.one));
        }

        [Test]
        public void Level02LayoutUsesItsAuthoredBoundsRegionsAndExitMarker()
        {
            var yardTrigger = new Vector2(39.5f, 13.5f);
            var layout = BreakoutUiBuilder.CreateLevel02MapLayout(yardTrigger);

            Assert.That(layout.levelTitle, Is.EqualTo("NHÀ TÙ · MÀN 02/10"));
            Assert.That(layout.worldBounds, Is.EqualTo(new Rect(2f, 2f, 42f, 26f)));
            Assert.That(layout.regions, Has.Length.EqualTo(7));
            Assert.That(layout.regions, Has.Some.Matches<LevelMapRegion>(
                region => region.name == "Engineering hall" && region.worldRect.Contains(new Vector2(10f, 15f))));
            Assert.That(layout.regions, Has.Some.Matches<LevelMapRegion>(
                region => region.name == "Laundry passage" && region.worldRect.Contains(new Vector2(20f, 8f))));
            Assert.That(layout.regions, Has.Some.Matches<LevelMapRegion>(
                region => region.name == "Yard gate passage" && region.worldRect.Contains(new Vector2(37.5f, 13.5f))));
            Assert.That(layout.useReadableFloorplan, Is.True);
            Assert.That(layout.markers, Has.Length.EqualTo(3));
            Assert.That(layout.markers, Has.Some.Matches<LevelMapMarker>(m =>
                m.name == "Main power marker" && m.worldPosition == new Vector2(5f, 21f)));
            Assert.That(layout.markers, Has.Some.Matches<LevelMapMarker>(m =>
                m.name == "Chest marker" && m.worldPosition == new Vector2(10.5f, 5.5f)));
            Assert.That(layout.markers[0].worldPosition, Is.EqualTo(yardTrigger),
                "The RA marker must identify the actual Level 03 transition trigger.");
            Assert.That(BreakoutUiBuilder.NormalizeMapPosition(layout.worldBounds, layout.markers[0].worldPosition).x,
                Is.EqualTo(37.5f / 42f).Within(0.0001f));
        }

        [Test]
        public void MarkerNormalizationRejectsInvalidBounds()
        {
            Assert.Throws<System.ArgumentException>(() =>
                BreakoutUiBuilder.NormalizeMapPosition(new Rect(0f, 0f, 0f, 8f), Vector2.zero));
        }
    }
}
