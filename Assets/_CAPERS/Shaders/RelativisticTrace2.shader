Shader "CAPERS/Engine 2 PG Desktop"
{
    Properties
    {
        _Stars ("Cielo difuso", Cube) = "black" {}
        _PointStars ("Fuentes puntuales", Cube) = "black" {}
        _Transfer ("Tabla saliente", 2D) = "black" {}
        _Filaments ("Filamentos", 2D) = "gray" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "RelativisticEngine2.cginc"
            float4 Fragment(v2f_img input):SV_Target
            {
                float2 ndc=(input.uv*2-1)*_Projection.xy;
                float3 sight=normalize(mul((float3x3)_Orientation,float3(ndc,1)));
                return TracePg(_CameraPosition.xyz,sight);
            }
            ENDCG
        }
    }
    Fallback Off
}
