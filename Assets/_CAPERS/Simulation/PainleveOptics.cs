using System;

namespace Capers.Simulation
{
    public readonly struct OpticalVector
    {
        public readonly double X, Y, Z;
        public OpticalVector(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double Norm => Math.Sqrt(Dot(this, this));
        public OpticalVector Unit => this * (1 / Norm);
        public static OpticalVector operator +(OpticalVector a, OpticalVector b) => new OpticalVector(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static OpticalVector operator -(OpticalVector a, OpticalVector b) => a + b * -1;
        public static OpticalVector operator *(OpticalVector a, double k) => new OpticalVector(a.X*k,a.Y*k,a.Z*k);
        public static double Dot(OpticalVector a, OpticalVector b) => a.X*b.X + a.Y*b.Y + a.Z*b.Z;
        public static OpticalVector Cross(OpticalVector a, OpticalVector b) =>
            new OpticalVector(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
    }

    public enum OpticalBoundary { Invalid, sky, InnerCutoff, IterationLimit, PastHorizon }

    public static class PainleveOptics
    {
        public const double OuterRadius = 64;
        public const double InnerRadius = .045;
        public const double CriticalImpact = 2.598076211353316;
        public const double LightSpeed = 299792458;
        public const double SolarRadiusMetres = 2953.25008;

        public readonly struct State
        {
            public readonly OpticalVector Position, Direction;
            public readonly double LogFrequency;
            public State(OpticalVector x, OpticalVector m, double k) { Position=x; Direction=m; LogFrequency=k; }
            public State Add(State other, double step) => new State(Position + other.Position * step,
                Direction + other.Direction * step, LogFrequency + other.LogFrequency * step);
        }

        public readonly struct Result
        {
            public readonly OpticalBoundary Boundary;
            public readonly State Final;
            public readonly double EnergyError, AngularError, FirstDiskRadius, ClosestRadius, Energy;
            public readonly int Steps;
            public Result(OpticalBoundary boundary, State final, double energyError, double angularError,
                double disk, double closest, double energy, int steps)
            {
                Boundary=boundary; Final=final; EnergyError=energyError; AngularError=angularError;
                FirstDiskRadius=disk; ClosestRadius=closest; Energy=energy; Steps=steps;
            }
        }

        // Units rS and rS/c. Ingoing PG rain tetrad, with x on Euclidean time slices.
        public static State CameraRay(OpticalVector point, OpticalVector sight, bool stationary)
        {
            OpticalVector m = sight.Unit * -1;
            double radius = point.Norm;
            if (!stationary || radius <= 1) return new State(point,m,0);
            OpticalVector axis = point.Unit;
            double beta = 1 / Math.Sqrt(radius);
            double gamma = 1 / Math.Sqrt(1 - beta * beta);
            double parallel = OpticalVector.Dot(m,axis);
            double frequency = gamma * (1 + beta * parallel);
            OpticalVector p = m + axis * (gamma * (parallel + beta) - parallel);
            return new State(point,p.Unit,Math.Log(frequency));
        }

        public static double Energy(State s) => Math.Exp(s.LogFrequency) *
            (1 - OpticalVector.Dot(s.Direction, s.Position.Unit) / Math.Sqrt(s.Position.Norm));

        public static OpticalVector AngularMomentum(State s) =>
            OpticalVector.Cross(s.Position,s.Direction) * Math.Exp(s.LogFrequency);

        private static State Derivative(State s)
        {
            double r = Math.Max(InnerRadius * .7, s.Position.Norm);
            OpticalVector n = s.Position * (1/r);
            OpticalVector m = s.Direction.Unit;
            double v = 1 / Math.Sqrt(r);
            double mu = OpticalVector.Dot(n,m);
            OpticalVector a = (m - n * (1.5 * mu)) * (v/r);
            double alpha = OpticalVector.Dot(m,a);
            return new State(n * v - m, m * alpha - a, -alpha);
        }

        private static State Integrate(State s,double step)
        {
            State a=Derivative(s), b=Derivative(s.Add(a,step*.5)), c=Derivative(s.Add(b,step*.5)),
                d=Derivative(s.Add(c,step));
            State next=s.Add(a,step/6).Add(b,step/3).Add(c,step/3).Add(d,step/6);
            return new State(next.Position,next.Direction.Unit,next.LogFrequency);
        }

        public static Result Trace(State start, double diskIn = 3, double diskOut = 16,
            System.Collections.Generic.List<OpticalVector> points = null)
        {
            State ray=start;
            double startE=Energy(ray);
            OpticalVector startL=AngularMomentum(ray);
            double maxE=0,maxL=0,disk=0,closest=ray.Position.Norm,lookback=0;
            OpticalBoundary boundary=OpticalBoundary.IterationLimit;
            int steps;
            points?.Add(ray.Position);
            for(steps=0;steps<18000;steps++)
            {
                double r=ray.Position.Norm;
                OpticalVector n=ray.Position.Unit;
                double mu=OpticalVector.Dot(n,ray.Direction);
                double v=1/Math.Sqrt(r);
                if(r>=OuterRadius && v-mu>0){boundary=OpticalBoundary.sky;break;}
                if(r<=InnerRadius){boundary=OpticalBoundary.InnerCutoff;break;}
                // Trace the regular incoming branch through the horizon. Only terminate the
                // asymptotic outgoing branch after identifying it by its radial characteristic.
                if(lookback>8 && Math.Abs(r-1)<.00028 && Math.Abs(v-mu)<.00015 && mu>.99)
                {boundary=OpticalBoundary.PastHorizon;break;}
                if(lookback>=140)break;

                double dt=Math.Min(.32,Math.Max(.0007,r*.034));
                State next;
                while(true)
                {
                    State whole=Integrate(ray,dt);
                    next=Integrate(Integrate(ray,dt*.5),dt*.5);
                    double error=(next.Position-whole.Position).Norm +
                        (next.Direction-whole.Direction).Norm+Math.Abs(next.LogFrequency-whole.LogFrequency);
                    if(error<1e-8 || dt<.0001)break;
                    dt*=.5;
                }
                if(disk==0 && ray.Position.Y*next.Position.Y<0)
                {
                    double t=ray.Position.Y/(ray.Position.Y-next.Position.Y);
                    double at=(ray.Position+(next.Position-ray.Position)*t).Norm;
                    if(at>=diskIn&&at<=diskOut)disk=at;
                }
                ray=next;lookback+=dt;
                points?.Add(ray.Position);
                closest=Math.Min(closest,ray.Position.Norm);
                // Near a past horizon |p| grows while E remains finite. Use a condition-aware
                // defect there: an absolute E error relative to the local momentum scale.
                maxE=Math.Max(maxE,Math.Abs(Energy(ray)-startE)/Math.Max(1,Math.Exp(ray.LogFrequency)));
                maxL=Math.Max(maxL,(AngularMomentum(ray)-startL).Norm/Math.Max(1,startL.Norm));
            }
            return new Result(boundary,ray,maxE,maxL,disk,closest,startE,steps);
        }
    }
}
