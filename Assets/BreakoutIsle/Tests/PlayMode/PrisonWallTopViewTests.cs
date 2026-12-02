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
            Assert.That(maps["Fence tiles"].HasTile(fence), Is.True);
            Assert.That(maps["Fence mounts"].GetSprite(fence)?.name, Is.EqualTo("tie_8"));

            var blockers = Object.FindObjectsByType<Tilemap>().Single(map => map.name == "Walls and sight blockers");
            Assert.That(blockers.GetComponent<TilemapRenderer>().enabled, Is.False);
            Assert.That(blockers.GetComponent<TilemapCollider2D>().enabled, Is.True);
            Assert.That(Physics2D.OverlapPoint(new Vector2(7.5f, 1.5f), 1 << LayerMask.NameToLayer("Vision")), Is.Not.Null);
        }
    }
}
