using System.Collections;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>A bare scene with no walls: the dog at the origin facing south, one guard 8 m east, Rook placed per test.</summary>
    public sealed class PoliceDogSensesPlayTests
    {
        private Scene _scene;
        private PlayerStealthState _rook;
        private Rigidbody2D _rookBody;
        private PoliceDogBrain _dog;
        private GuardBrain _guard;
        private bool _sensesWereDisabled;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _sensesWereDisabled = GuardBrain.SensesDisabled;
            GuardBrain.SensesDisabled = false;
            ScentTrailSystem.Reset();
            _scene = SceneManager.CreateScene("PoliceDogSenses_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);

            var rook = new GameObject("Rook");
            rook.transform.position = new Vector2(30f, 30f); // out of sight until a test places him
            _rookBody = rook.AddComponent<Rigidbody2D>();
            _rookBody.bodyType = RigidbodyType2D.Kinematic;
            rook.AddComponent<CapsuleCollider2D>().size = new Vector2(0.48f, 0.62f);
            rook.AddComponent<PlayerMovementModifiers>();
            _rook = rook.AddComponent<PlayerStealthState>();

            var guard = new GameObject("Guard");
            guard.transform.position = new Vector2(8f, 0f);
            guard.AddComponent<Rigidbody2D>();
            guard.AddComponent<CapsuleCollider2D>().size = new Vector2(0.48f, 0.62f);
            _guard = guard.AddComponent<GuardBrain>();

            var dog = new GameObject("Dog");
            var dogBody = dog.AddComponent<Rigidbody2D>();
            dogBody.gravityScale = 0f;
            var capsule = dog.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Horizontal;
            capsule.size = new Vector2(0.6f, 0.4f);
            _dog = dog.AddComponent<PoliceDogBrain>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuardBrain.SensesDisabled = _sensesWereDisabled;
            ScentTrailSystem.Reset();
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private IEnumerator PlaceRook(Vector2 position)
        {
            _rookBody.position = position;
            _rook.transform.position = position;
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RookInFrontOfTheDog_StartsAChase_AndSendsGuards()
        {
            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase));
            Assert.That(_guard.State, Is.EqualTo(GuardState.Suspicious), "the guard 8 m away is sent to look");
        }

        [UnityTest]
        public IEnumerator RookBehindTheDog_OrWithSensesOff_IsNotSeen()
        {
            yield return PlaceRook(new Vector2(0f, 2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam), "behind the dog");

            GuardBrain.SensesDisabled = true;
            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam), "cheat turns the dog's eyes off too");
        }

        [UnityTest]
        public IEnumerator ReachingRook_BitesToHoldHim_AndGuardsGiveChase_ButTheDogNeverCatchesHim()
        {
            var modifiers = _rook.GetComponent<PlayerMovementModifiers>();
            var rookAt = new Vector2(0f, -0.5f);
            yield return PlaceRook(rookAt);
            yield return null;
            Assert.That(_dog.State, Is.EqualTo(DogState.Bite));
            Assert.That(modifiers.SpeedMultiplier, Is.Zero, "the bite holds Rook in place");
            Assert.That(_guard.State, Is.EqualTo(GuardState.Chase), "guards in range give chase at once");
            Assert.That(Vector2.Distance(_guard.LastKnownPosition, rookAt), Is.LessThan(0.01f), "guards are sent to Rook, not the dog");
            Assert.That(_rook.IsCaptured, Is.False, "the dog never catches Rook itself");
            _guard.gameObject.SetActive(false); // keep the guard from catching Rook during the rest of the test

            yield return new WaitForSeconds(1.6f);
            Assert.That(modifiers.SpeedMultiplier, Is.GreaterThan(0f), "the hold lasts 1.5 s");
            Assert.That(_dog.State, Is.EqualTo(DogState.Bite), "the dog stands over Rook for 3 s");

            yield return new WaitForSeconds(1.6f);
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase), "then it is back on Rook's heels");
            Assert.That(modifiers.SpeedMultiplier, Is.GreaterThan(0f), "no second bite inside the 5 s cooldown");

            yield return new WaitForSeconds(2f);
            Assert.That(_dog.State, Is.EqualTo(DogState.Bite), "after the cooldown it bites again");
        }

        [UnityTest]
        public IEnumerator TrackingBark_SendsGuardsToTheNewestScent_NotToTheDog()
        {
            ScentTrailSystem.RecordMovement(new Vector2(0f, -1f), Time.time);
            ScentTrailSystem.RecordMovement(new Vector2(0f, -2f), Time.time);
            ScentTrailSystem.RecordMovement(new Vector2(0f, -3f), Time.time);
            yield return null;
            yield return null;
            Assert.That(_guard.State, Is.EqualTo(GuardState.Suspicious));
            var investigate = (Vector2)typeof(GuardBrain)
                .GetField("_investigatePosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(_guard);
            Assert.That(Vector2.Distance(investigate, new Vector2(0f, -3f)), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator FollowingATrail_SniffsOnceThenRunsWithoutStopping()
        {
            for (var y = 1; y <= 12; y++) ScentTrailSystem.RecordMovement(new Vector2(0f, -0.5f * y), Time.time);
            yield return new WaitForSeconds(2f);
            Assert.That(_dog.transform.position.y, Is.LessThan(-5f), "one sniff to pick up the trail, then no stop at every crumb");
        }

        [UnityTest]
        public IEnumerator RookHidingInView_IsNotBitten_TheDogChecksTheSpotThenSniffsAround()
        {
            var spot = new GameObject("Barrel").AddComponent<HidingSpot>();
            spot.transform.position = new Vector2(0f, -1.5f);
            var modifiers = _rook.GetComponent<PlayerMovementModifiers>();
            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase));

            _rook.EnterHidingSpot(spot, witnessed: false);
            yield return new WaitForSeconds(1.5f);
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam), "the dog reached the spot and went back to its nose");
            Assert.That(modifiers.SpeedMultiplier, Is.GreaterThan(0f), "a hidden Rook is never bitten");
            Assert.That(_rook.IsCaptured, Is.False);
            Assert.That(_guard.State, Is.Not.EqualTo(GuardState.Patrol), "the guard was sent to look");
        }

        [UnityTest]
        public IEnumerator MeatThrownMidChase_PullsTheDogAway()
        {
            yield return PlaceRook(new Vector2(0f, -3.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase));

            var texture = new Texture2D(4, 4);
            var meatObject = new GameObject("Meat");
            meatObject.AddComponent<SpriteRenderer>();
            meatObject.AddComponent<MeatDistractionSource>()
                .Land(new Vector2(0.5f, -1f), Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f), Time.time);
            yield return new WaitForSeconds(1.5f);
            Assert.That(_dog.IsEating, Is.True, "meat beats the chase");
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam));
            MeatDistractionSource.ResetAllTransientSources();
        }

        [UnityTest]
        public IEnumerator MeatLandingOffTheGrid_IsStillReachedAndEaten()
        {
            var texture = new Texture2D(4, 4);
            var meatObject = new GameObject("Meat");
            meatObject.AddComponent<SpriteRenderer>();
            meatObject.AddComponent<MeatDistractionSource>()
                .Land(new Vector2(1.37f, -2.13f), Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f), Time.time);
            yield return new WaitForSeconds(1.5f);
            Assert.That(_dog.IsEating, Is.True, "the dog walks onto meat lying between path cells instead of freezing beside it");
            MeatDistractionSource.ResetAllTransientSources();
        }

        [UnityTest]
        public IEnumerator SightCone_IsShown_AndTurnsRedOnChase()
        {
            var vision = new GameObject("Vision", typeof(MeshFilter), typeof(MeshRenderer));
            vision.transform.SetParent(_dog.transform, false);
            var indicator = vision.AddComponent<GuardVisionIndicator>();
            typeof(PoliceDogBrain).GetField("visionIndicator", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_dog, indicator);
            var shown = typeof(GuardVisionIndicator).GetField("_state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var range = typeof(GuardVisionIndicator).GetField("_range", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            yield return null;
            Assert.That(shown.GetValue(indicator), Is.EqualTo(GuardState.Patrol));
            Assert.That(range.GetValue(indicator), Is.EqualTo(4f), "the cone matches the dog's 4 m sight");

            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(shown.GetValue(indicator), Is.EqualTo(GuardState.Chase));
        }

        [UnityTest]
        public IEnumerator Retry_PutsTheDogBackToRoaming()
        {
            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase));
            yield return PlaceRook(new Vector2(40f, 40f));
            PoliceDogBrain.ResetAllTransientState();
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam));
        }

        [UnityTest]
        public IEnumerator LosingSightForThreeSeconds_EndsTheChase()
        {
            yield return PlaceRook(new Vector2(0f, -2.5f));
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase));
            yield return PlaceRook(new Vector2(40f, 40f));
            yield return new WaitForSeconds(2.5f);
            Assert.That(_dog.State, Is.EqualTo(DogState.Chase), "still running to where Rook was last seen");
            yield return new WaitForSeconds(1f);
            Assert.That(_dog.State, Is.EqualTo(DogState.Roam));
        }
    }
}
