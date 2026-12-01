// CAPERS V0.6. Cartesian PG transport shared by desktop and stereo shaders.
samplerCUBE _Stars, _PointStars;
            sampler2D _Transfer, _Filaments;
            float _Hybrid, _Footprint, _ObserverOverride, _PointGain, _FilamentMix;
            float4 _ObserverBeta;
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
                float lod=clamp(log2(max(1,_Footprint*1024*(1+.07*r))),0,6);
                float strands=tex2Dlod(_Filaments,float4(phase/6.2831853,r*.073,0,lod)).r;
                float strand=.57+.46*strands+.12*sin(phi*37+r*22-_Disc.w*omega*37+4*turbulence);
                float oldStrand=.77+.17*sin(phi*37+r*22-_Disc.w*omega*37+4*turbulence);
                float taper=1-smoothstep(_Disc.y*.83,_Disc.y,r);
                return min(spectral,32)*(.33*taper*(.24+.92*turbulence)*lerp(oldStrand,strand,_FilamentMix));
            }

            float3 SkyRadiance(float3 direction,float initialEnergy)
            {
                float3 sky=texCUBElod(_Stars,float4(direction,_SkyMip)).rgb;
                float pointsLod=clamp(log2(max(1,_Footprint*512)),0,7);
                float3 points=texCUBElod(_PointStars,float4(direction,pointsLod)).rgb;
                float g=_Physics.w>.5?clamp(sqrt(1-1.0/64)/max(.02,initialEnergy),.15,2.7):1;
                return (sky*.75+points*_PointGain)*g*g*g;
            }

            bool TransferSky(Ray ray, out float3 direction)
            {
                direction=0;
                float r=length(ray.x);
                if(_Hybrid<.5||_Physics.x<.5||r<.28||r>48)return false;
                float3 n=ray.x/r;
                float mu=dot(ray.m,n);
                if(mu>-.25||mu<-.9998)return false;
                float3 tangent=normalize(ray.m-n*mu);
                float2 uv=float2((.5+79*log(r/.28)/log(48/.28))/80,
                                 (.5+71*acos(-mu)/acos(.25))/72);
                float4 transfer=tex2Dlod(_Transfer,float4(uv,0,0));
                float endY=n.y*transfer.b+tangent.y*transfer.a;
                if(r<_Disc.y&&(abs(n.y)<.027||abs(endY)<.027||n.y*endY<=0))return false;
                direction=-normalize(n*transfer.r+tangent*transfer.g);
                return true;
            }

            float4 TracePg(float3 worldRayOrigin,float3 sight) 
            {
                Ray ray;ray.x=worldRayOrigin;ray.m=-sight;ray.k=0;
                float r0=length(ray.x);
                if(r0<=.045)return _Solver.w>.5?float4(2,0,r0,0):float4(0,0,0,1);
                float3 localBeta = _ObserverOverride>.5 ? _ObserverBeta.xyz : 0;
                if(_ObserverOverride<.5 && _CameraPosition.w>.0001 && r0>1.0001)
                    localBeta = ray.x/r0*rsqrt(r0)*saturate(_CameraPosition.w);
                float b2=dot(localBeta,localBeta);
                if(b2>.00000001)
                {
                    float gamma=rsqrt(max(.0001,1-b2));
                    float projected=dot(ray.m,localBeta);
                    ray.k=log(max(.00001,gamma*(1+projected)));
                    ray.m=normalize(ray.m+localBeta*((gamma-1)*projected/b2+gamma));
                }
                float initialEnergy=exp(ray.k)*(1-dot(ray.m,normalize(ray.x))*rsqrt(r0));
                float3 quickSky;
                if(TransferSky(ray,quickSky))
                {
                    if(_Solver.w>.5)return float4(1,0,r0,0);
                    return float4(SkyRadiance(quickSky,initialEnergy),1);
                }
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
                    radiance+=transmission*SkyRadiance(-ray.m,initialEnergy);
                }
                return float4(max(radiance,0),1);
            }
