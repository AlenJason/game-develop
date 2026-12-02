using System.Collections;
using System.Linq;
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
        public IEnumerator LaundryYardFenceUsesSlimSidesAndConnectedCorners()
        {
            yield return SceneManager.LoadSceneAsync("Level02_DiningLaundry");
            yield return null;

            var fence = GameObject.Find("Fence tiles").GetComponent<Tilemap>();
            Assert.That(fence.GetSprite(new Vector3Int(48, 15))?.name, Is.EqualTo("mesh_5"));
            var horizontal = fence.GetSprite(new Vector3Int(46, 18));
            Assert.That(horizontal?.name, Is.EqualTo("mesh_a"));
            Assert.That(horizontal.rect.height, Is.EqualTo(39));
            Assert.That(horizontal.pivot.y, Is.EqualTo(23).Within(.01f));
            Assert.That(fence.GetSprite(new Vector3Int(43, 18))?.name, Is.EqualTo("mesh_6"));
            Assert.That(fence.GetSprite(new Vector3Int(48, 18))?.name, Is.EqualTo("mesh_c"));
            Assert.That(fence.GetComponent<TilemapCollider2D>(), Is.Null);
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
            Assert.That(blockers.GetComponent<TilemapCollider2D>().enabled, Is.True);
            Assert.That(Physics2D.OverlapPoint(new Vector2(7.5f, 1.5f), 1 << LayerMask.NameToLayer("Vision")), Is.Not.Null);
            Assert.That(Physics2D.OverlapPoint(new Vector2(8.5f, .5f), 1 << LayerMask.NameToLayer("Vision")), Is.Not.Null);
            Assert.That(blockers.HasTile(new Vector3Int(9, 1)), Is.False);
            Assert.That(blockers.HasTile(new Vector3Int(12, 0)), Is.False);
        }
    }
}
