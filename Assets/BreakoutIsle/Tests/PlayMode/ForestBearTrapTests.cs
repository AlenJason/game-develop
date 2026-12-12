using System.Collections;
using System.Linq;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    public sealed class ForestBearTrapTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator SteppingOnATrap_HoldsRook_UntilEIsMashed()
        {
            var sensesWereDisabled = GuardBrain.SensesDisabled;
            GuardBrain.SensesDisabled = true;   // keep patrols from catching Rook mid-test
            try
            {
                SceneManager.LoadScene("Level04_ForestEdge");
                yield return null;
                yield return null;
                var trap = Object.FindObjectsByType<BearTrapHazard>().OrderBy(t => t.PersistentId).First();
                var trapSprite = trap.GetComponent<SpriteRenderer>();
                var motor = Object.FindAnyObjectByType<PlayerMotor>();
                var body = motor.GetComponent<Rigidbody2D>();
                var input = motor.GetComponent<PlayerInputReader>();
                var actions = motor.GetComponent<PlayerActionAnimator>();
                trap.Reveal();

                body.position = trap.transform.position;
                for (var i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                Assert.That(trap.IsTriggered, Is.True, "stepping on the revealed trap springs it");
                Assert.That(BearTrapEscape.Holds(motor), Is.True, "Rook is caught");
                Assert.That(actions.CurrentAction, Is.EqualTo(BearTrapEscape.StruggleAction), "the struggle loop plays");
                yield return new WaitForSeconds(0.3f);
                Assert.That(trapSprite.sprite.name, Does.StartWith("bear_trap_02"), "the jaws close");

                var caughtAt = body.position;
                input.SetScriptedInput(Vector2.right);
                yield return new WaitForSeconds(0.4f);
                Assert.That(Vector2.Distance(body.position, caughtAt), Is.LessThan(0.05f), "a caught leg cannot walk away");
                input.ClearScriptedInput();

                var escape = motor.GetComponent<BearTrapEscape>();
                for (var i = 0; i < 4; i++) { input.PressScriptedInteract(); yield return null; }
                Assert.That(escape.Progress, Is.GreaterThan(0.3f));
                yield return new WaitForSeconds(1.5f);
                Assert.That(escape.Progress, Is.LessThan(0.1f), "the bar drains when E is let go");
                Assert.That(BearTrapEscape.Holds(motor), Is.True);

                // The bar drains between presses, so it takes a press or two more than 1 / PerPress.
                var presses = 0;
                while (escape.Progress < 1f && presses < 20) { input.PressScriptedInteract(); presses++; yield return null; }
                Assert.That(presses, Is.InRange(8, 10), "about eight quick presses fill the bar");
                Assert.That(BearTrapEscape.Holds(motor), Is.True, "the full bar flashes before Rook pulls free");
                yield return new WaitForSeconds(0.7f);
                Assert.That(BearTrapEscape.Holds(motor), Is.False, "a full bar frees Rook");
                Assert.That(trapSprite.sprite.name, Does.StartWith("bear_trap_03"), "the spent trap is left behind");
                Assert.That(actions.CurrentAction, Is.Not.EqualTo(BearTrapEscape.StruggleAction));

                input.SetScriptedInput(Vector2.right);
                yield return new WaitForSeconds(0.4f);
                input.ClearScriptedInput();
                Assert.That(Vector2.Distance(body.position, caughtAt), Is.GreaterThan(0.3f), "free to walk again");
            }
            finally
            {
                GuardBrain.SensesDisabled = sensesWereDisabled;
            }
        }
    }
}
