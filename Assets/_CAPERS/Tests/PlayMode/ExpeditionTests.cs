using System.Collections;
using Capers.Core;
using Capers.Interaction;
using Capers.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Capers.Tests
{
    public sealed class ExpeditionTests
    {
        [UnityTest]
        public IEnumerator ExpeditionsPermitAbortOutsideAndPreventReturnInside()
        {
            int chapter = PlayerPrefs.GetInt("Capers.Journey.v03.chapter", -1);
            yield return SceneManager.LoadSceneAsync("03_EventHorizon");
            yield return null;
            try
            {
                var expedition = Object.FindObjectOfType<BlackHoleExpeditionDirector>();
                var explorer = Object.FindObjectOfType<SpaceExplorerController>();
                var encounter = Object.FindObjectOfType<EventHorizonEncounter>();
                int narrated = -1;
                expedition.Narrate.AddListener(cue => narrated = cue);
                Assert.That(expedition.Select(2), Is.True);
                Vector3 start = explorer.Position;
                for (int i = 0; i < 40; i++) explorer.Move(new Vector3(.6f,.5f,.35f), false, false, false, .02f);
                Vector3 displacement = explorer.Position - start;
                Assert.That(Mathf.Abs(displacement.y), Is.GreaterThan(.1f));
                Assert.That(Mathf.Abs(displacement.x) + Mathf.Abs(displacement.z), Is.GreaterThan(.2f));

                expedition.ToggleDive();
                Assert.That(narrated, Is.EqualTo(2));
                expedition.Advance(9);
                expedition.ToggleDive();
                expedition.Advance(2);
                Assert.That(expedition.CanTranslate, Is.True);
                Assert.That(expedition.Radius, Is.GreaterThanOrEqualTo(explorer.MinimumRadius));

                expedition.ToggleDive();
                for (int i = 0; i < 1000 && !expedition.HasCrossed; i++) expedition.Advance(.1f);
                Assert.That(expedition.HasCrossed, Is.True);
                Assert.That(narrated, Is.EqualTo(6));
                Vector3 crossed = explorer.Position;
                Quaternion heading = Camera.main.transform.rotation;
                expedition.ToggleDive();
                Assert.That(expedition.Select(2), Is.False);
                explorer.Move(Vector3.forward, true, false, false, 1);
                Assert.That(explorer.Position, Is.EqualTo(crossed));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(heading));
                explorer.Look(new Vector2(60, 10));
                Assert.That(Quaternion.Angle(heading, Camera.main.transform.rotation), Is.GreaterThan(1));

                for (int i = 0; i < 700 && expedition.Phase != ExpeditionPhase.MissionDebrief; i++)
                    expedition.Advance(.1f);

                Assert.That(expedition.Phase, Is.EqualTo(ExpeditionPhase.MissionDebrief));
                Assert.That(expedition.Radius, Is.EqualTo(.28f).Within(.001f));
                Assert.That(encounter.Summary, Is.True);
                Assert.That(Object.FindObjectsOfType<AudioListener>().Length, Is.EqualTo(1));
                expedition.RestartExploration();
                Assert.That(expedition.HasCrossed, Is.False);
                Assert.That(expedition.CanTranslate, Is.True);
            }
            finally
            {
                if (chapter >= 0) SessionProgress.Enter(chapter);
                else PlayerPrefs.DeleteKey("Capers.Journey.v03.chapter");
                PlayerPrefs.Save();
            }
        }
    }
}
