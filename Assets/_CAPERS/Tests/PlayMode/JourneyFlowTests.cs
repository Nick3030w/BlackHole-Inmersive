using System.Collections;
using Capers.Core;
using Capers.Education;
using Capers.Interaction;
using Capers.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Capers.Tests
{
    public sealed class JourneyFlowTests
    {
        private const string Prefix = "Capers.Journey.v03.";
        private int originalChapter;
        private int originalExperiments;
        private string originalResult;

        [SetUp]
        public void SaveCheckpoint()
        {
            originalChapter = PlayerPrefs.GetInt(Prefix + "chapter", -1);
            originalExperiments = PlayerPrefs.GetInt(Prefix + "education", -1);
            originalResult = PlayerPrefs.HasKey(Prefix + "final") ? SessionProgress.FinalResult : null;
        }

        [TearDown]
        public void RestoreCheckpoint()
        {
            SessionProgress.Reset();
            if (originalChapter >= 0) PlayerPrefs.SetInt(Prefix + "chapter", originalChapter);
            if (originalExperiments >= 0) PlayerPrefs.SetInt(Prefix + "education", originalExperiments);
            if (originalResult != null) PlayerPrefs.SetString(Prefix + "final", originalResult);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator RouteGatesLightExperimentsAndRestartsMission()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap");
            Director().NewSession();
            yield return WaitFor("01_HorizonStation");
            AssertRig();
            Assert.That(SessionProgress.Chapter, Is.EqualTo(1));
            var player = Object.FindObjectOfType<JourneyPlayer>();
            yield return null;
            Vector3 spawn = player.transform.position;
            Director().SetPause(true);
            player.Step(Vector2.up, Vector2.zero, .1f);
            Assert.That(player.transform.position, Is.EqualTo(spawn));
            Director().SetPause(false);
            for (int i = 0; i < 60; i++) player.Step(Vector2.left, Vector2.zero, .02f);
            Assert.That(player.Grounded, Is.True);
            Assert.That(player.transform.position.x, Is.GreaterThan(0.2f));
            player.Teleport(spawn, Quaternion.identity);
            yield return Walk(player, new Vector3(1.9f, 0, 15));
            yield return Walk(player, new Vector3(48.4f, 0, 15));
            yield return Walk(player, new Vector3(53.25f, 0, 15));
            Assert.That(System.Array.Exists(Object.FindObjectsOfType<ShipAutomaticDoor>(), door => door.FullyOpen), Is.True);
            player.Aim(new Vector3(54.85f, 1.37f, 15));
            Assert.That(player.GetComponent<InteractionSystem>().Interact(), Is.True);
            yield return WaitFor("02_InterstellarJourney");
            AssertRig();
            var lab = Object.FindObjectOfType<JourneyLab>();
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            Assert.That(Object.FindObjectOfType<Capers.UI.LabDiagram>().GetComponent<CanvasRenderer>(), Is.Not.Null);
            lab.Primary();
            Assert.That(lab.Confirmed, Is.False);
            for (int i = 0; i < 5; i++)
            {
                Assert.That(lab.Station, Is.EqualTo(i));
                Assert.That(lab.Traveling, Is.False);
                lab.Adjust(1);
                lab.Primary();
                Assert.That(lab.Confirmed, Is.True);
                if (i < 4)
                {
                    lab.Primary();
                    yield return new WaitUntil(() => !lab.Traveling);
                }
            }

            Assert.That(SessionProgress.Completed, Is.EqualTo(31));
            lab.Finish();
            yield return WaitFor("03_EventHorizon");
            AssertRig();
            var encounter = Object.FindObjectOfType<EventHorizonEncounter>();
            Assert.That(encounter.Scientific, Is.False);
            encounter.Select(2);
            encounter.Secondary();
            encounter.Primary();
            Assert.That(encounter.Result, Does.Contain("Paso cercano"));
            encounter.Adjust(-1);
            encounter.Primary();
            Assert.That(encounter.Result, Does.StartWith("Captura"));
            encounter.ResetAction();
            Assert.That(encounter.Track, Is.EqualTo("LISTO"));
            encounter.Finish();
            Assert.That(encounter.Summary, Is.True);
            Assert.That(SessionProgress.Completed, Is.EqualTo(31));
            Assert.That(SessionProgress.FinalResult, Does.StartWith("Captura"));
            Director().NewSession();
            yield return WaitFor("01_HorizonStation");
            Assert.That(SessionProgress.Completed, Is.Zero);
            Assert.That(SessionProgress.FinalResult, Is.Empty);
        }

        private static ExperienceDirector Director() => Object.FindObjectOfType<ExperienceDirector>();

        private static IEnumerator WaitFor(string scene)
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
            yield return null;
        }

        private static IEnumerator Walk(JourneyPlayer player, Vector3 destination)
        {
            float until = Time.realtimeSinceStartup + 16f;
            while (Time.realtimeSinceStartup < until)
            {
                Vector3 difference = destination - player.transform.position;
                difference.y = 0;
                if (difference.magnitude < .36f) yield break;
                player.Step(new Vector2(difference.normalized.x, difference.normalized.z), Vector2.zero, Time.unscaledDeltaTime);
                yield return null;
            }
            Assert.Fail($"Route blocked at {player.transform.position}, heading to {destination}");
        }

        private static void AssertRig()
        {
            Assert.That(Camera.allCamerasCount, Is.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<AudioListener>().Length, Is.EqualTo(1));
        }
    }
}
