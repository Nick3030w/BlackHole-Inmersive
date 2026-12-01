using System;
using System.Collections.Generic;

namespace Capers.Simulation
{
    public sealed class OrbitalPlungeTrajectory
    {
        public const double IllustrativeEnergy=1;
        public const double IllustrativeMomentum=1.965;
        public const double InitialRadius=12;

        public readonly struct Sample
        {
            public readonly double Radius, Tau, Phi, PgTime, Ut, Bt;
            public readonly OpticalVector Position, CoordinateVelocity, RainBeta, Axis;
            public Sample(double radius,double tau,double phi,double pgTime,double ut,double bt,
                OpticalVector position,OpticalVector velocity,OpticalVector beta,OpticalVector axis)
            { Radius=radius;Tau=tau;Phi=phi;PgTime=pgTime;Ut=ut;Bt=bt;Position=position;CoordinateVelocity=velocity;RainBeta=beta;Axis=axis; }
            public OpticalVector RainAxis => Axis + Position.Unit*(Bt/Math.Sqrt(Radius));
            public double Norm => Ut*Ut*(OpticalVector.Dot(RainBeta,RainBeta)-1);
            public double AxisNorm => OpticalVector.Dot(RainAxis,RainAxis)-Bt*Bt;
            public double AxisOrthogonality => Ut*(OpticalVector.Dot(RainBeta,RainAxis)-Bt);
            public double MeasuredEnergy => (1-1/Radius)*Ut-
                OpticalVector.Dot(Position.Unit,CoordinateVelocity)/Math.Sqrt(Radius);
            public double MeasuredMomentum => OpticalVector.Cross(Position,CoordinateVelocity).Norm;

            // Spatial components in the observer rest tetrad reached by the rain-frame boost.
            public OpticalVector RestAxis
            {
                get
                {
                    double beta2=OpticalVector.Dot(RainBeta,RainBeta);
                    double scale=beta2>1e-12?(Ut-1)*OpticalVector.Dot(RainBeta,RainAxis)/beta2:0;
                    return (RainAxis+RainBeta*(scale-Ut*Bt)).Unit;
                }
            }
        }

        private readonly struct Flow
        {
            public readonly double Tau,Phi,T,Bt;
            public readonly OpticalVector Axis;
            public Flow(double tau,double phi,double time,double bt,OpticalVector axis)
            { Tau=tau;Phi=phi;T=time;Bt=bt;Axis=axis; }
            public Flow Add(Flow b,double h)=>new Flow(Tau+b.Tau*h,Phi+b.Phi*h,T+b.T*h,Bt+b.Bt*h,Axis+b.Axis*h);
        }

        private readonly List<Sample> history=new List<Sample>(3100);
        private readonly double energy, momentum;
        public IReadOnlyList<Sample> Samples=>history;
        public double Duration=>history[history.Count-1].Tau;

        public OrbitalPlungeTrajectory(double e=IllustrativeEnergy,double angular=IllustrativeMomentum,double start=InitialRadius)
        {
            if(!(e>0)||!(start>1)||double.IsInfinity(start)||double.IsInfinity(e)||double.IsInfinity(angular))
                throw new ArgumentOutOfRangeException(nameof(start));
            energy=e;momentum=angular;
            // This is an inward capture integrator. Reject parameters with a turning point.
            for(int i=0;i<=1200;i++)
            {
                double r=InfallTrajectory.MinimumRadius+(start-InfallTrajectory.MinimumRadius)*i/1200;
                if(!(RadialSquared(r)>1e-8))throw new ArgumentException("La trayectoria tiene un punto de retorno o un dominio inválido.");
            }

            var state=new Flow(0,0,0,0,new OpticalVector(0,0,0));
            Sample initial=Make(start,state);
            OpticalVector direction=initial.Position.Unit;
            double beta2=OpticalVector.Dot(initial.RainBeta,initial.RainBeta);
            double scalar=OpticalVector.Dot(initial.RainBeta,direction);
            double bt=initial.Ut*scalar;
            var rainAxis=direction+initial.RainBeta*(beta2>1e-12?(initial.Ut-1)*scalar/beta2:0);
            state=new Flow(0,0,0,bt,rainAxis-direction*(bt/Math.Sqrt(start)));
            double radius=start;
            history.Add(Make(radius,state));
            while(radius>InfallTrajectory.MinimumRadius+1e-10)
            {
                double h=-Math.Min(.004, radius-InfallTrajectory.MinimumRadius);
                Flow a=Derivative(radius,state),b=Derivative(radius+h*.5,state.Add(a,h*.5)),
                    c=Derivative(radius+h*.5,state.Add(b,h*.5)),d=Derivative(radius+h,state.Add(c,h));
                state=state.Add(a,h/6).Add(b,h/3).Add(c,h/3).Add(d,h/6);
                radius+=h;
                history.Add(Make(radius,state));
            }
        }

        private double RadialSquared(double r)=>energy*energy-(1-1/r)*(1+momentum*momentum/(r*r));

        private Sample Make(double r,Flow s)
        {
            double u=-Math.Sqrt(RadialSquared(r));
            double v=1/Math.Sqrt(r);
            double ut=(energy*energy+v*v*(1+momentum*momentum/(r*r)))/(energy-v*u);
            var radial=new OpticalVector(Math.Sin(s.Phi),0,-Math.Cos(s.Phi));
            var tangent=new OpticalVector(Math.Cos(s.Phi),0,Math.Sin(s.Phi));
            OpticalVector spatial=radial*u+tangent*(momentum/r);
            return new Sample(r,s.Tau,s.Phi,s.T,ut,s.Bt,radial*r,spatial,
                (spatial+radial*(v*ut))*(1/ut),s.Axis);
        }

        private Flow Derivative(double r,Flow s)
        {
            Sample p=Make(r,s);
            OpticalVector n=p.Position.Unit;
            double v=1/Math.Sqrt(r);
            OpticalVector q=n*v;
            OpticalVector gradient=n*(-1/(r*r));
            OpticalVector a=(s.Axis-n*(1.5*OpticalVector.Dot(n,s.Axis)))*(v/r);
            double c0=.5*(s.Bt*OpticalVector.Dot(p.CoordinateVelocity,gradient)
                +p.Ut*OpticalVector.Dot(s.Axis,gradient))+OpticalVector.Dot(p.CoordinateVelocity,a);
            OpticalVector ci=gradient*(-.5*p.Ut*s.Bt);
            double qci=OpticalVector.Dot(q,ci);
            // -g^ab Γ_bcd U^c B^d, contracted in Cartesian ingoing PG coordinates.
            double dbt=c0-qci;
            OpticalVector db=q*(qci-c0)-ci;
            double inverseRadial=-1/Math.Sqrt(RadialSquared(r));
            return new Flow(inverseRadial,inverseRadial*momentum/(r*r),inverseRadial*p.Ut,
                inverseRadial*dbt,db*inverseRadial);
        }

        public Sample At(double properTime)
        {
            if(properTime<=0)return history[0];
            if(properTime>=Duration)return history[history.Count-1];
            int lo=0,hi=history.Count-1;
            while(hi-lo>1){int i=(lo+hi)/2;if(history[i].Tau<properTime)lo=i;else hi=i;}
            Sample a=history[lo],b=history[hi];
            double f=(properTime-a.Tau)/(b.Tau-a.Tau);
            return Make(a.Radius+(b.Radius-a.Radius)*f,new Flow(properTime,
                a.Phi+(b.Phi-a.Phi)*f,a.PgTime+(b.PgTime-a.PgTime)*f,
                a.Bt+(b.Bt-a.Bt)*f,a.Axis+(b.Axis-a.Axis)*f));
        }
    }
}
