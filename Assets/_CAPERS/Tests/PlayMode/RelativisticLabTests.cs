using System;
using System.Collections;
using Capers.Presentation;
using Capers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Capers.Tests
{
    public sealed class RelativisticLabTests
    {
        [UnityTest]
        public IEnumerator FloatShaderMatchesReferenceAtAndInsideHorizon()
        {
            yield return SceneManager.LoadSceneAsync("04_RelativisticRenderLab");
            yield return null;
            var lab=UnityEngine.Object.FindObjectOfType<RelativisticLab>();
            var renderer=lab.Observer;
            if(!renderer.Supported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                Assert.Ignore("GPU D3D11 float render target required.");
            var eye=Camera.main;
            const int w=5,h=3;
            for(int r=0;r<RelativisticLab.ObservationRadii.Length;r++)
            for(int angle=0;angle<4;angle++)
            {
                lab.Locate(r,angle);
                var values=renderer.Diagnose(w,h,3);
                float fov=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    Vector3 sight=eye.transform.TransformDirection(new Vector3(
                        ((x+.5f)*2/w-1)*fov*eye.aspect,((y+.5f)*2/h-1)*fov,1));
                    var cpu=PainleveOptics.Trace(PainleveOptics.CameraRay(RelativisticLab.ToOptical(renderer.LocalPosition),
                        RelativisticLab.ToOptical(sight),renderer.Stationary));
                    Color gpu=values[x+y*w];
                    Assert.That(float.IsNaN(gpu.a)||float.IsInfinity(gpu.a),Is.False);
                    Assert.That(Mathf.RoundToInt(gpu.r),Is.EqualTo((int)cpu.Boundary),$"r={r} angle={angle} sample=({x},{y})");
                    Assert.That(gpu.a,Is.LessThan(.002f));
                    if(gpu.g>0 && cpu.FirstDiskRadius>0)
                        Assert.That(Math.Abs(gpu.g-cpu.FirstDiskRadius),Is.LessThan(.08));
                }
            }
        }
    }
}
