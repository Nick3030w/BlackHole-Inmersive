using System.Collections;
using Capers.Core;
using Capers.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Capers.Tests
{
    public sealed class FirstContactTests
    {
        [UnityTest]
        public IEnumerator ObservationSupportsBothTerminalsAndAllStations()
        {
            yield return SceneManager.LoadSceneAsync("BlackHole_VerticalSlice");
            yield return null;
            var experience = Object.FindObjectOfType<FirstContactBench>();
            Assert.That(experience.InRoom, Is.True);
            Assert.That(Camera.allCamerasCount, Is.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<AudioListener>().Length, Is.EqualTo(1));

            yield return ApproachTerminal(experience, -1f);
            Assert.That(experience.Scientific, Is.False);
            experience.SelectStation(1);
            Assert.That(experience.Station, Is.EqualTo(1));
            experience.SelectStation(2);
            Assert.That(experience.Station, Is.EqualTo(2));
            experience.ToggleVisual();
            Assert.That(experience.Prototype, Is.True);
            experience.ToggleVisual();

            experience.ReturnToRoom();
            yield return new WaitForSecondsRealtime(0.36f);
            Assert.That(experience.InRoom, Is.True);
            yield return ApproachTerminal(experience, 1f);
            Assert.That(experience.Scientific, Is.True);

            var experiment = Object.FindObjectOfType<ScientificExperiment>();
            experience.EmitPulse();
            Assert.That(experiment.NextRay, Is.EqualTo(1));
            Assert.That(experiment.VisibleSamples, Is.GreaterThan(0));
            experience.EmitPulse();
            experience.EmitPulse();
            Assert.That(experiment.Status, Does.Contain("CAPTURADO"));
            experience.ResetExperiment();
            Assert.That(experiment.NextRay, Is.Zero);
            Assert.That(experiment.VisibleSamples, Is.Zero);
            experience.ToggleMode();
            Assert.That(experiment.gameObject.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private static IEnumerator ApproachTerminal(FirstContactBench experience, float side)
        {
            float start = Time.realtimeSinceStartup;
            while (!experience.CanInteract && Time.realtimeSinceStartup - start < 3f)
            {
                experience.Move(new Vector2(side * 0.46f, 1f).normalized, Vector2.zero);
                yield return null;
            }

            Assert.That(experience.CanInteract, Is.True);
            experience.Interact();
            yield return new WaitForSecondsRealtime(0.36f);
            Assert.That(experience.InRoom, Is.False);
        }
    }
}
