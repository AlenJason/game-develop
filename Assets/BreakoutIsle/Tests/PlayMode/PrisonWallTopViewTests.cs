using System.Collections;
using System.Linq;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Tests
{
    public sealed class PrisonWallTopViewTests
    {
        [UnityTest]
        public IEnumerator LaundryExitAndYardArrivalShareTheServicePassage()
        {
            yield return SceneManager.LoadSceneAsync("Level02_DiningLaundry");
            yield return null;

            var laundryGate = GameObject.Find("Yard Gate - Key Required").transform.position;
            var exit = Object.FindAnyObjectByType<CampaignExitTrigger>().transform.position;
            var drainOffset = GameObject.Find("Service Passage Drain").transform.position - laundryGate;
            var fenceRun = Sprites("Fence tiles", new Vector3Int(37, 15), 3);
            var floor = Sprites("Floor", new Vector3Int(37, 13), 5);
            var warnings = Sprites("Ground Detail", new Vector3Int(36, 13), 5);
            Assert.That(fenceRun, Is.EqualTo(new[] { "mesh_gate_joint", "mesh_a", "mesh_service_end" }));
            Assert.That(floor, Is.All.Not.Null);
            Assert.That(warnings.Count(sprite => sprite == "yard_hazard_paint"), Is.EqualTo(2));
            Assert.That(BarrierFootprints().OverlapPoint(new Vector2(38.5f, 14.65f)), Is.True);
            Assert.That(BarrierFootprints().OverlapPoint(new Vector2(38.5f, 15.4f)), Is.False);

            var session = Object.FindAnyObjectByType<LevelSession>();
            Assert.That(session.Progress.TryRestoreCompleted(session.Objectives.steps.Select(step => step.id).ToArray()), Is.True);
            Object.FindAnyObjectByType<PlayerMotor>().RestoreAt(exit);
            var deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name == "Level02_DiningLaundry" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level03_PrisonYard"));
            yield return null;

            var yardGate = GameObject.Find("Rear Yard Gate - Service Lane").transform.position;
            var arrival = GameObject.Find("Safe Spawn - prison-03-start").transform.position;
            Assert.That(arrival - yardGate, Is.EqualTo(exit - laundryGate));
            Assert.That(Vector3.Distance(Object.FindAnyObjectByType<PlayerMotor>().transform.position, arrival), Is.LessThan(.1f));
            Assert.That(Vector3.Distance(GameObject.Find("Service Passage Drain").transform.position - yardGate,
                drainOffset), Is.LessThan(.001f));
            Assert.That(Sprites("Fence tiles", new Vector3Int(9, 0), 3), Is.EqualTo(fenceRun));
            Assert.That(Sprites("Floor", new Vector3Int(9, -2), 5), Is.EqualTo(floor));
            Assert.That(Sprites("Ground Detail", new Vector3Int(8, -2), 5), Is.EqualTo(warnings));
        }

        [UnityTest]
        public IEnumerator PrisonWallCollisionStartsAtTheBrickFootAndLeavesSpaceBesideSideWalls()
        {
            yield return SceneManager.LoadSceneAsync("Level01_Prison");
            yield return null;

            var footprints = BarrierFootprints();
            Assert.That(footprints.OverlapPoint(new Vector2(28.5f, 17.45f)), Is.False);
            Assert.That(footprints.OverlapPoint(new Vector2(28.5f, 17.6f)), Is.True);
            Assert.That(footprints.OverlapPoint(new Vector2(22.5f, 15.5f)), Is.True);
            Assert.That(footprints.OverlapPoint(new Vector2(22.8f, 15.5f)), Is.False);
        }

        private static CompositeCollider2D BarrierFootprints() =>
            GameObject.Find("Walls and sight blockers").GetComponentInChildren<CompositeCollider2D>();

        private static string[] Sprites(string layer, Vector3Int first, int count)
        {
            var map = GameObject.Find(layer).GetComponent<Tilemap>();
            return Enumerable.Range(0, count).Select(index => map.GetSprite(first + Vector3Int.right * index)?.name).ToArray();
        }

        [UnityTest]
        public IEnumerator WorkshopWallsJoinAndFenceAttachesToMasonry()
        {
            yield return SceneManager.LoadSceneAsync("Level03_PrisonYard");
            yield return null;

            var visuals = GameObject.Find("Prison Wall Visuals");
            Assert.That(visuals, Is.Not.Null);
            var maps = visuals.GetComponentsInChildren<Tilemap>().ToDictionary(map => map.name);
            var junction = new Vector3Int(7, 1);
            var fence = junction + Vector3Int.right;
            Assert.That(maps["Top 1"].transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(maps["Top 1"].GetSprite(junction)?.name, Is.EqualTo("cap_b"));
            Assert.That(maps["Face 1"].GetSprite(junction)?.name, Is.EqualTo("front_b"));
            Assert.That(maps["Top 1"].HasTile(junction + Vector3Int.left), Is.True);
            Assert.That(maps["Top 2"].HasTile(junction + Vector3Int.up), Is.True);
            Assert.That(maps.TryGetValue("Face 2", out var sideRow) && sideRow.HasTile(junction + Vector3Int.up), Is.False);
            Assert.That(maps["Fence tiles"].HasTile(junction), Is.False);
            Assert.That(maps["Fence tiles"].GetSprite(fence)?.name, Is.EqualTo("mesh_c"));
            Assert.That(maps["Fence mounts"].GetSprite(fence)?.name, Is.EqualTo("tie_8"));
            Assert.That(maps["Fence tiles"].GetSprite(fence + Vector3Int.down)?.name, Is.EqualTo("mesh_3"));
            Assert.That(maps["Fence tiles"].GetSprite(new Vector3Int(9, 0))?.name, Is.EqualTo("mesh_gate_joint"));
            Assert.That(maps["Fence tiles"].GetSprite(new Vector3Int(11, 0))?.name, Is.EqualTo("mesh_service_end"));
            Assert.That(maps["Fence tiles"].HasTile(new Vector3Int(9, 1)), Is.False);
            Assert.That(maps["Fence tiles"].HasTile(new Vector3Int(12, 0)), Is.False);

            var blockers = Object.FindObjectsByType<Tilemap>().Single(map => map.name == "Walls and sight blockers");
            Assert.That(blockers.GetComponent<TilemapRenderer>().enabled, Is.False);
            Assert.That(blockers.GetComponent<TilemapCollider2D>().enabled, Is.False);
            var footprints = blockers.GetComponentInChildren<CompositeCollider2D>();
            Assert.That(footprints.OverlapPoint(new Vector2(7.5f, 1.5f)), Is.True);
            Assert.That(footprints.OverlapPoint(new Vector2(8.5f, -.34f)), Is.True);
            Assert.That(footprints.OverlapPoint(new Vector2(8.5f, .5f)), Is.True);
            Assert.That(footprints.OverlapPoint(new Vector2(8.8f, .5f)), Is.False);
            Assert.That(blockers.HasTile(new Vector3Int(9, 1)), Is.False);
            Assert.That(blockers.HasTile(new Vector3Int(12, 0)), Is.False);
        }
    }
}
