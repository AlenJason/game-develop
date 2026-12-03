using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Tests
{
    public sealed class PrisonBarrierLayoutTests
    {
        private const float SampleStep = 0.2f;
        private static readonly Vector2Int[] Neighbors =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        [UnityTest]
        public IEnumerator Level01SealsTheVentAndExitUntilTheyOpen()
        {
            yield return LoadScene("Level01_Prison");
            AssertBarrier("vent-route-gate", new Vector2(4.4f, 4.4f), new Vector2(11.4f, 8.4f));
            var exit = Object.FindAnyObjectByType<CampaignExitTrigger>();
            Assert.That((Vector2)exit.transform.position, Is.EqualTo(new Vector2(43f, 13.5f)));
            AssertBarrier("prison-exit-gate", new Vector2(35.4f, 13.4f), exit.transform.position);
            AssertGateSockets("Prison Exit Gate");
            AssertGateSockets("Open Exit Shutter Frame");
            AssertGateSockets("Locked Iron Cell Door");
        }

        [UnityTest]
        public IEnumerator Level01ExitGateDrawsBetweenTheTwoWallFaces()
        {
            yield return LoadScene("Level01_Prison");
            var gate = GameObject.Find("Prison Exit Gate").GetComponent<GateInteractable>();
            var leaf = gate.transform.Find("Exit Gate Rail and Reader").GetComponent<SpriteRenderer>();
            var wallBehind = GameObject.Find("Face 15").GetComponent<TilemapRenderer>();
            var wallInFront = GameObject.Find("Face 11").GetComponent<TilemapRenderer>();
            var renderers = gate.GetComponentsInChildren<SpriteRenderer>();
            var wasOpen = gate.IsOpen;
            try
            {
                foreach (var open in new[] { false, true })
                {
                    gate.SetOpen(open, false);
                    Assert.That(leaf.sprite, Is.Not.Null);
                    foreach (var renderer in renderers)
                    {
                        Assert.That(renderer.sortingLayerID, Is.EqualTo(wallBehind.sortingLayerID));
                        Assert.That(renderer.sortingOrder, Is.GreaterThan(wallBehind.sortingOrder));
                        Assert.That(renderer.sortingOrder, Is.LessThan(wallInFront.sortingOrder));
                    }
                }
            }
            finally { gate.SetOpen(wasOpen, false); }
        }

        [UnityTest]
        public IEnumerator Level01VentPortalsSortAgainstRooksFeet()
        {
            yield return LoadScene("Level01_Prison");
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var playerRenderer = player.GetComponent<SpriteRenderer>();
            var motor = player.GetComponent<PlayerMotor>();
            foreach (var portalName in new[] { "Vent Route Gate", "Vent Outlet" })
            {
                var portal = GameObject.Find(portalName).transform;
                var frame = portal.Find("Masonry and steel frame").GetComponent<SpriteRenderer>();
                var grille = portal.Find("Hinged grille").GetComponent<SpriteRenderer>();
                Assert.That(frame.sortingLayerID, Is.EqualTo(playerRenderer.sortingLayerID));
                Assert.That(grille.sortingLayerID, Is.EqualTo(playerRenderer.sortingLayerID));

                motor.RestoreAt(portal.position + Vector3.down);
                yield return null;
                Assert.That(playerRenderer.sortingOrder, Is.GreaterThan(grille.sortingOrder));

                motor.RestoreAt(portal.position + Vector3.up * 0.4f);
                yield return null;
                Assert.That(playerRenderer.sortingOrder, Is.LessThan(frame.sortingOrder));
            }
        }

        [UnityTest]
        public IEnumerator Level01VentGrillesOpenTogetherAndMatchRooksClearance()
        {
            yield return LoadScene("Level01_Prison");
            var gate = GameObject.Find("Vent Route Gate").GetComponent<GateInteractable>();
            var outlet = GameObject.Find("Vent Outlet");
            var entryGrille = gate.transform.Find("Hinged grille").GetComponent<SpriteRenderer>();
            var outletGrille = outlet.transform.Find("Hinged grille").GetComponent<SpriteRenderer>();
            var capsule = Object.FindAnyObjectByType<PlayerInteractor>().GetComponent<CapsuleCollider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(LayerMask.GetMask("Vision"));
            var hits = new Collider2D[8];

            bool IsBlocked(Vector2 footPosition) =>
                Physics2D.OverlapCapsule(footPosition + capsule.offset, capsule.size, capsule.direction, 0f, filter, hits) > 0;

            gate.SetOpen(false, false);
            Physics2D.SyncTransforms();
            var entry = (Vector2)gate.transform.position - capsule.offset;
            var exit = (Vector2)outlet.transform.position - capsule.offset;
            Assert.That(IsBlocked(entry) && IsBlocked(exit), Is.True);

            var closed = entryGrille.sprite;
            var switchedFrames = new HashSet<Sprite>();
            gate.SetOpen(true, true);
            Assert.That(gate.IsPassable, Is.False);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!gate.IsPassable && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(outletGrille.sprite, Is.SameAs(entryGrille.sprite));
                Assert.That(IsBlocked(entry) && IsBlocked(exit), Is.True);
                switchedFrames.Add(entryGrille.sprite);
                yield return null;
            }

            Assert.That(gate.IsPassable, Is.True);
            Assert.That(switchedFrames.Count, Is.GreaterThan(1));
            Assert.That(entryGrille.sprite, Is.Not.SameAs(closed));
            Assert.That(outletGrille.sprite, Is.SameAs(entryGrille.sprite));
            Physics2D.SyncTransforms();
            foreach (var center in new[] { entry, exit })
            {
                Assert.That(IsBlocked(center), Is.False);
                Assert.That(IsBlocked(center + Vector2.right * 0.46f), Is.False);
                Assert.That(IsBlocked(center + Vector2.left * 0.46f), Is.False);
                Assert.That(IsBlocked(center + Vector2.right * 0.63f), Is.True);
                Assert.That(IsBlocked(center + Vector2.left * 0.63f), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator Level01CrawlTracksMovementThroughTheVent()
        {
            yield return LoadScene("Level01_Prison");
            var entry = GameObject.Find("Vent Route Gate").GetComponent<GateInteractable>();
            entry.SetOpen(true, false);

            var player = Object.FindAnyObjectByType<PlayerActionAnimator>();
            var motor = player.GetComponent<PlayerMotor>();
            var input = player.GetComponent<PlayerInputReader>();
            var animator = player.GetComponent<Animator>();
            var renderer = player.GetComponent<SpriteRenderer>();
            var movement = player.GetComponent<PlayerMovementModifiers>();
            motor.RestoreAt(new Vector2(13f, 11.15f));
            input.SetScriptedInput(Vector2.zero);
            yield return null;
            yield return null;
            Assert.That(player.CurrentAction, Is.EqualTo("crawl"));
            Assert.That(movement.SpeedMultiplier, Is.EqualTo(0.65f));
            var restingSprite = renderer.sprite;
            yield return new WaitForSeconds(0.25f);
            Assert.That(renderer.sprite, Is.SameAs(restingSprite));

            input.SetScriptedInput(Vector2.right);
            yield return new WaitForSeconds(0.25f);
            Assert.That(renderer.sprite.name, Does.StartWith("crawl_E_"));
            var phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return new WaitForSeconds(0.15f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(phase));

            input.SetScriptedInput(Vector2.left);
            yield return new WaitForSeconds(0.2f);
            Assert.That(renderer.sprite.name, Does.StartWith("crawl_W_"));

            // Rooting simulates input that produces no displacement.
            movement.ApplyRoot(1f);
            yield return new WaitForSeconds(0.1f);
            var blockedSprite = renderer.sprite;
            yield return new WaitForSeconds(0.25f);
            Assert.That(renderer.sprite, Is.SameAs(blockedSprite));
            Assert.That(animator.GetFloat(PlayerActionAnimator.CrawlSpeedParameter), Is.Zero);

            input.SetScriptedInput(Vector2.zero);
            motor.RestoreAt(new Vector2(4.4f, 4.4f));
            yield return null;
            yield return null;
            Assert.That(player.CurrentAction, Is.Null);
            Assert.That(movement.SpeedMultiplier, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Level02YardCannotBeReachedAroundTheLockedGate()
        {
            yield return LoadScene("Level02_DiningLaundry");
            var exit = Object.FindAnyObjectByType<CampaignExitTrigger>();
            AssertBarrier("prison-02-yard-gate", new Vector2(35.6f, 11.2f), exit.transform.position);
            AssertGateSockets("Yard Gate - Key Required");
            AssertGateSockets("West Intake Rear Shutter");
        }

        [UnityTest]
        public IEnumerator Level03FenceKeepsTheOuterStripSealedUntilCut()
        {
            yield return LoadScene("Level03_PrisonYard");
            AssertBarrier("yard-fence", new Vector2(30.4f, 12.8f), new Vector2(30.4f, 15.8f));
            AssertGateSockets("Rear Yard Gate - Service Lane");
            var fence = Object.FindObjectsByType<GateInteractable>().Single(g => g.StableId == "yard-fence");
            var renderer = fence.GetComponent<SpriteRenderer>();
            var wasOpen = fence.IsOpen;
            try
            {
                foreach (var open in new[] { false, true })
                {
                    fence.SetOpen(open, false);
                    Assert.That(renderer.sprite.rect.size, Is.EqualTo(new Vector2(96, 47)));
                    Assert.That(renderer.sprite.pivot.y, Is.EqualTo(31).Within(.01f));
                }
            }
            finally { fence.SetOpen(wasOpen, false); }
        }

        [UnityTest]
        public IEnumerator Level03WorkshopPropsBlockFeetAndLeaveTheCuttersReachable()
        {
            yield return LoadScene("Level03_PrisonYard");
            var bench = GameObject.Find("Workshop Bench").GetComponent<BoxCollider2D>();
            Assert.That(bench.OverlapPoint(new Vector2(4.5f, 11.05f)), Is.True);
            foreach (var name in new[] { "Workshop Timber Offcuts", "Shed Service Supplies",
                "Workshop Yard Supplies", "South Maintenance Supplies" })
            {
                var prop = GameObject.Find(name);
                var footprint = prop.GetComponent<BoxCollider2D>();
                Assert.That(footprint, Is.Not.Null, name);
                Assert.That(footprint.isTrigger, Is.False, name);
                Assert.That(prop.layer, Is.EqualTo(LayerMask.NameToLayer("World")), name);
            }

            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var capsule = player.GetComponent<CapsuleCollider2D>();
            var approach = new Vector2(4.1f, 10.12f);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(player.gameObject.layer));
            var hits = new Collider2D[8];
            var count = Physics2D.OverlapCapsule(approach + capsule.offset, capsule.size, capsule.direction,
                0f, filter, hits);
            Assert.That(hits.Take(count), Is.Empty, "Rook needs room to stand at the front of the bench.");
            player.GetComponent<PlayerMotor>().RestoreAt(approach);
            Physics2D.SyncTransforms();
            player.TryInteract();
            Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.True);
        }

        private static void AssertGateSockets(string name)
        {
            var gate = GameObject.Find(name);
            Assert.That(gate, Is.Not.Null, name);
            foreach (var socketName in new[] { "South gate socket", "North gate socket" })
            {
                var socket = gate.transform.Find(socketName);
                Assert.That(socket, Is.Not.Null, name);
                Assert.That(socket.GetComponent<SpriteRenderer>().sprite, Is.Not.Null, name);
                Assert.That(socket.GetComponent<Collider2D>(), Is.Null, name);
            }
        }

        private static IEnumerator LoadScene(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            QaGhostMode.Apply();
        }

        private static void AssertBarrier(string id, Vector2 from, Vector2 to)
        {
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var capsule = player.GetComponent<CapsuleCollider2D>();
            var floor = Object.FindObjectsByType<Tilemap>().Single(t => t.name == "Floor");
            var gate = Object.FindObjectsByType<GateInteractable>().Single(g => g.StableId == id);
            var collisionMask = Physics2D.GetLayerCollisionMask(player.gameObject.layer);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(collisionMask);
            var results = new Collider2D[16];

            bool HasClearance(Vector2Int cell)
            {
                var point = (Vector2)cell * SampleStep;
                if (!floor.HasTile(floor.WorldToCell(point))) return false;
                var count = Physics2D.OverlapCapsule(point + capsule.offset, capsule.size, capsule.direction, 0f, filter, results);
                for (var i = 0; i < count; i++)
                    if (results[i] != capsule) return false;
                return true;
            }

            var start = Vector2Int.RoundToInt(from / SampleStep);
            var finish = Vector2Int.RoundToInt(to / SampleStep);
            var wasOpen = gate.IsOpen;
            try
            {
                gate.SetOpen(false, false);
                Physics2D.SyncTransforms();
                Assert.That(HasClearance(start) && HasClearance(finish), Is.True, $"Invalid test endpoints for {id}.");
                Assert.That(Reachable(start, finish, HasClearance), Is.False, $"A path bypasses locked {id}.");

                gate.SetOpen(true, false);
                Physics2D.SyncTransforms();
                Assert.That(Reachable(start, finish, HasClearance), Is.True, $"No path through open {id}.");
            }
            finally { gate.SetOpen(wasOpen, false); }
        }

        private static bool Reachable(Vector2Int from, Vector2Int to, System.Func<Vector2Int, bool> isWalkable)
        {
            var visited = new HashSet<Vector2Int> { from };
            var pending = new Queue<Vector2Int>();
            pending.Enqueue(from);
            while (pending.Count > 0)
            {
                var cell = pending.Dequeue();
                if (cell == to) return true;
                foreach (var direction in Neighbors)
                {
                    var next = cell + direction;
                    if (visited.Add(next) && isWalkable(next)) pending.Enqueue(next);
                }
            }
            return false;
        }
    }
}
