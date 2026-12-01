using System.Collections;
using Capers.Interaction;
using Capers.Presentation;
using Capers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace Capers.Tests
{
    public sealed class StereoLabTests
    {
        [UnityTest]
        public IEnumerator SkyUsesEachAsymmetricProjectionAndLabActionsWorkInDesktopFallback()
        {
            yield return SceneManager.LoadSceneAsync("05_XRRelativisticLab");
            yield return null;
            if(PcvrSession.DisplayRunning())Assert.Ignore("La prueba altera sólo una cámara sintética sin visor.");
            var lab=Object.FindObjectOfType<XrOpticalLab>();
            var camera=lab.HeadCamera;
            Assert.That(Object.FindObjectsOfType<AudioListener>().Length,Is.EqualTo(1));
            var rayPointers=System.Array.FindAll(Object.FindObjectsOfType<XRRayInteractor>(true),
                ray=>ray.name=="Ray Interactor"&&ray.enableUIInteraction);
            Assert.That(rayPointers.Length,Is.EqualTo(2));
            var next=GameObject.Find("Siguiente estación").GetComponent<Button>();
            next.onClick.Invoke();
            Assert.That(lab.StationIndex,Is.EqualTo(1));
            Quaternion original=camera.transform.localRotation;
            lab.BeginOrbital();
            yield return null;
            Assert.That(camera.transform.localRotation,Is.EqualTo(original));

            var copy=new GameObject("Synthetic eye",typeof(Camera)).GetComponent<Camera>();
            copy.CopyFrom(camera);copy.enabled=false;
            copy.transform.SetPositionAndRotation(camera.transform.position,camera.transform.rotation);
            copy.cullingMask=0;
            var target=new RenderTexture(41,31,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
            var pixels=new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
            var prior=RenderTexture.active;
            var left=Matrix4x4.Frustum(-.15f,.10f,-.10f,.10f,.1f,80);
            var right=Matrix4x4.Frustum(-.10f,.15f,-.10f,.10f,.1f,80);
            copy.targetTexture=target;
            lab.SkyMaterial.SetFloat("_DiagnosticRay",1);
            try
            {
                Vector3 leftRay=CheckEye(copy,left,target,pixels);
                Vector3 rightRay=CheckEye(copy,right,target,pixels);
                Assert.That(Vector3.Angle(leftRay,rightRay),Is.GreaterThan(10));
            }
            finally
            {
                lab.SkyMaterial.SetFloat("_DiagnosticRay",0);
                RenderTexture.active=prior;
                Object.Destroy(copy.gameObject);Object.Destroy(target);Object.Destroy(pixels);
            }
        }

        private static Vector3 CheckEye(Camera eye,Matrix4x4 projection,RenderTexture target,Texture2D pixel)
        {
            eye.projectionMatrix=projection;
            eye.Render();
            RenderTexture.active=target;
            pixel.ReadPixels(new Rect(20,15,1,1),0,0,false);
            Color rgba=pixel.GetPixel(0,0);
            Vector3 actual=new Vector3(rgba.r,rgba.g,rgba.b).normalized;
            Vector3 expected=OpticalEye.Direction(projection,eye.cameraToWorldMatrix,Vector2.zero);
            Assert.That((actual-expected).magnitude,Is.LessThan(.004f));
            return actual;
        }
    }
}
