Shader "CAPERS/Transporte nulo PG"
{
    Properties { _Stars ("Cielo ESO", Cube) = "black" {} }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            samplerCUBE _Stars;
            float4 _CameraPosition;
            float4 _Projection;
            float4x4 _Orientation;
            float4 _Solver;      // max steps, radial step fraction, RK4, diagnostic
            float4 _Physics;     // curved, disc, secondary, spectral
            float4 _Disc;        // inner, outer, peak temperature, time
            float _SkyMip;

            struct Ray { float3 x; float3 m; float k; };

            Ray Advance(Ray a, Ray b, float h)
            {
                Ray r; r.x=a.x+h*b.x; r.m=a.m+h*b.m; r.k=a.k+h*b.k;
                return r;
            }

            Ray Flow(Ray p)
            {
                float r=max(.0315,length(p.x));
                float v=rsqrt(r);
                float3 n=p.x/r;
                float3 m=normalize(p.m);
                float3 a=(v/r)*(m-1.5*n*dot(n,m));
                float longitudinal=dot(m,a);
                Ray d;d.x=v*n-m;d.m=longitudinal*m-a;d.k=-longitudinal;
                return d;
            }

            Ray Integrate(Ray p,float h)
            {
                Ray a=Flow(p), b=Flow(Advance(p,a,h*.5));
                if (_Solver.z > .5)
                {
                    Ray c=Flow(Advance(p,b,h*.5)), d=Flow(Advance(p,c,h));
                    p=Advance(Advance(Advance(Advance(p,a,h/6),b,h/3),c,h/3),d,h/6);
                }
                else p=Advance(p,b,h);
                p.m=normalize(p.m);
                return p;
            }

            float Hash(float2 seed)
            {
                float3 a=frac(float3(seed.x,seed.y,seed.x)*.1031);
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }

            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            float3 DiscEmission(Ray p)
            {
                float r=length(p.x);
                float3 n=p.x/r;
                float3 tangent=normalize(float3(-n.z,0,n.x));
                float3 velocity=n*rsqrt(r)+tangent*sqrt(.5/r);
                float nu=exp(p.k)*(1-dot(velocity,p.m))*rsqrt(max(.025,1-dot(velocity,velocity)));
                float shift=_Physics.w>.5?clamp(rcp(max(nu,.001)),.025,4):1;
                float ratio=_Disc.x/r;
                float temp=_Disc.z*2.05*pow(ratio,.75)*pow(saturate(1-sqrt(ratio)),.25);
                // Sample specific intensity in three display bands. For a black body,
                // g^3 B_nu(nu/g,T) = B_nu(nu,gT); this is not bolometric radiance.
                float3 x=float3(22481,26994,31278);
                float3 spectral=(exp(x/6500)-1)/(exp(min(x/max(450,temp*shift),40))-1);
                float phi=atan2(p.x.z,p.x.x);
                float omega=sqrt(.5/(r*r*r));
                float phase=phi-_Disc.w*omega;
                float2 periodic=float2(cos(phase),sin(phase));
                float turbulence=Noise(periodic*24+r*float2(4.6,-3.2));
                turbulence=.64*turbulence+.36*Noise(periodic*52+r*float2(11,-19));
                float strand=.77+.17*sin(phi*37+r*22-_Disc.w*omega*37+4*turbulence);
                float taper=1-smoothstep(_Disc.y*.83,_Disc.y,r);
                return min(spectral,32)*(.33*taper*(.24+.92*turbulence)*strand);
            }

            float4 Fragment(v2f_img i) : SV_Target
            {
                float2 ndc=(i.uv*2-1)*_Projection.xy;
                float3 sight=normalize(mul((float3x3)_Orientation,float3(ndc,1)));
                Ray ray;ray.x=_CameraPosition.xyz;ray.m=-sight;ray.k=0;
                float r0=length(ray.x);
                if(r0<=.045)return _Solver.w>.5?float4(2,0,r0,0):float4(0,0,0,1);
                if (_CameraPosition.w>.0001 && r0>1.0001)
                {
                    float3 axis=ray.x/r0;
                    float beta=rsqrt(r0)*saturate(_CameraPosition.w), gamma=rsqrt(1-beta*beta);
                    float mu=dot(ray.m,axis);
                    ray.k=log(gamma*(1+beta*mu));
                    ray.m=normalize(ray.m+axis*(gamma*(mu+beta)-mu));
                }
                float initialEnergy=exp(ray.k)*(1-dot(ray.m,normalize(ray.x))*rsqrt(r0));
                float firstDisc=0, closest=r0, maxError=0, arc=0, lookback=0;
                float boundary=3;
                float3 radiance=0;
                float transmission=1;
                [loop] for(int j=0;j<760;j++)
                {
                    if(j>=_Solver.x || lookback>=140)break;
                    float r=length(ray.x);
                    if(r<=.045){boundary=2;break;}
                    float3 n=ray.x/r;
                    float v=rsqrt(r), mu=dot(ray.m,n);
                    if(r>=64 && v-mu>0){boundary=1;break;}
                    if(lookback>8 && abs(r-1)<.00028 && abs(v-mu)<.00015 && mu>.99 && _Physics.x>.5)
                    {boundary=4;break;}
                    float h=min(2.4,max(.0007,r*_Solver.y));
                    Ray next=ray;
                    if(_Physics.x>.5)next=Integrate(ray,h);
                    else next.x-=h*ray.m;
                    float rn=length(next.x);
                    arc+=length(cross(n,next.x/max(.001,rn)));
                    if(ray.x.y*next.x.y<0)
                    {
                        float f=ray.x.y/(ray.x.y-next.x.y);
                        Ray at;at.x=lerp(ray.x,next.x,f);at.m=normalize(lerp(ray.m,next.m,f));at.k=lerp(ray.k,next.k,f);
                        float atR=length(at.x);
                        if(atR>=_Disc.x && atR<=_Disc.y)
                        {
                            if(firstDisc==0)firstDisc=atR;
                            if(_Solver.w<.5 && _Physics.y>.5 && (arc<3.141593 || _Physics.z>.5) && transmission>.02)
                            {
                                float opacity=.88;
                                radiance+=transmission*opacity*DiscEmission(at);
                                transmission*=1-opacity;
                            }
                        }
                    }
                    ray=next;
                    closest=min(closest,rn);
                    lookback+=h;
                    if(_Solver.w>.5 && rn>.045)
                    {
                        float f=exp(ray.k);
                        float energy=f*(1-dot(ray.m,ray.x/rn)*rsqrt(rn));
                        maxError=max(maxError,abs(energy-initialEnergy)/max(f,1));
                    }
                }
                if(_Solver.w>.5)return float4(boundary,firstDisc,closest,maxError);
                if(boundary==1)
                {
                    float3 sky=texCUBElod(_Stars,float4(-ray.m,_SkyMip)).rgb;
                    float g=_Physics.w>.5?clamp(sqrt(1-1.0/64)/max(.02,initialEnergy),.15,2.7):1;
                    radiance+=transmission*sky*.82*g*g*g;
                }
                return float4(max(radiance,0),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
