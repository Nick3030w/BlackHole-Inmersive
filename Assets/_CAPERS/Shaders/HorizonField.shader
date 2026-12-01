Shader "CAPERS/Campo del horizonte"
{
    Properties
    {
        _MainTex ("Fotograma", 2D) = "black" {}
        _Stars ("Cielo", Cube) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off ZTest Always ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            samplerCUBE _Stars;
            float4 _MainTex_TexelSize;
            float4 _Projection;
            float4x4 _ViewToWorld;
            float4 _Outward;
            float4 _Model;

            half4 Frag(v2f_img input) : SV_Target
            {
                float2 screen = input.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) screen.y = 1 - screen.y;
                #endif
                float2 optics = (screen * 2 - 1) * _Projection.xy;
                float3 ray = normalize(mul((float3x3)_ViewToWorld, float3(optics, 1)));
                float radius = max(_Model.x, .28);
                float depth = saturate((1.25 - radius) / .97);
                float radialDot = dot(ray, _Outward.xyz);
                float towardExterior = smoothstep(-.5 + depth * .66, .82 + depth * .13, radialDot);
                float3 bent = ray + _Outward.xyz * (.28 + depth * .44) * (1 - radialDot * radialDot);
                bent *= rsqrt(max(.001, dot(bent, bent)));
                float3 stars = texCUBE(_Stars, bent).rgb;
                float azimuth = atan2(bent.z + .0001, bent.x + .0001);
                float height = bent.y - .12 * sin(azimuth * 2 + radialDot);
                float shift = .035 * sin(azimuth * 3 + _Model.z * .18);
                float ribbon = exp(-abs(height + shift) * lerp(30, 56, depth));
                float fibers = .68 + .22 * sin(azimuth * 29 + height * 68 - _Model.z * .2)
                                   + .10 * sin(azimuth * 81 + height * 136);
                float exposure = saturate(.51 + .33 * dot(bent, float3(.82,.12,-.57)));
                float3 plasma = float3(.80,.40,.19) * ribbon * fibers * exposure
                              + float3(.19,.12,.09) * exp(-abs(height) * 10);
                // Angular folds of a stylized disk image. Their coordinates are world-relative
                // so the observer can freely turn away without a screen-locked tunnel.
                float angleFromInward = acos(clamp(-radialDot, -.9999, .9999));
                float edge = .38 + .14 * saturate((5.4 - radius) / 4.4) - depth * .15;
                float ripple = .065 * sin(azimuth * 2 + .55) + .034 * bent.y;
                float band = abs(angleFromInward - edge - ripple);
                float hotFold = exp(-band * (25 + 29 * depth));
                float diffuseFold = exp(-band * 9);
                float split = exp(-abs(angleFromInward - edge - ripple - .09) * 47);
                float streaks = .70 + .20 * sin(azimuth * 19 + band * 121)
                                    + .10 * sin(azimuth * 63 - band * 223);
                float directionalLight = saturate(.54 + .38 * dot(bent, float3(.69,.20,-.65)));
                float tangentHeight = ray.y - radialDot * _Outward.y;
                float around = tangentHeight / max(.15, sqrt(max(0, 1 - radialDot * radialDot)));
                float arc = .14 + .86 * smoothstep(-.72, .34, around + .22 * bent.x);
                float visibility = lerp(.94, .48, depth) * (1 - towardExterior * .83) * arc;
                float3 folds = visibility * directionalLight * streaks
                             * (float3(.91,.63,.39) * hotFold + float3(.41,.17,.062) * diffuseFold
                                + float3(.47,.28,.19) * split);
                float3 field = stars * (towardExterior * .63 + lerp(.32,.16,depth))
                             + plasma * towardExterior + folds;
                return half4(lerp(tex2D(_MainTex, input.uv).rgb, field, _Model.y), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
