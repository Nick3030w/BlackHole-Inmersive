using UnityEngine;

namespace Capers.Simulation
{
    public static class OpticalEye
    {
        public static Vector3 Direction(Matrix4x4 projection, Matrix4x4 inverseView, Vector2 ndc)
        {
            Vector3 eye=new Vector3((ndc.x+projection.m02)/projection.m00,
                (ndc.y+projection.m12)/projection.m11,-1);
            return inverseView.MultiplyVector(eye).normalized;
        }

        public static double SeparationInRs(double separationMetres,double solarMasses)
            => separationMetres/(solarMasses*PainleveOptics.SolarRadiusMetres);
    }
}
