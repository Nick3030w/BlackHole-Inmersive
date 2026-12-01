Shader "CAPERS/Engine 2 PG Stereo"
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
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "RelativisticEngine2.cginc"
            float4 _HeadAnchor;
            float _MetresToRs, _Exposure, _ToneMapping, _DiagnosticRay;
            struct Input { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 position:SV_POSITION; float4 clip:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vertex(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_OUTPUT(Output,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position=UnityObjectToClipPos(i.vertex);
                o.clip=o.position;
                return o;
            }
            float4 Fragment(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 ndc=i.clip.xy/i.clip.w;
                float4x4 p=UNITY_MATRIX_P;
                float3 local=float3((ndc.x+p[0][2])/p[0][0],(ndc.y+p[1][2])/p[1][1],-1);
                float3 direction=normalize(mul((float3x3)UNITY_MATRIX_I_V,local));
                if(_DiagnosticRay>.5)return float4(direction,1);
                float3 origin=_CameraPosition.xyz+(_WorldSpaceCameraPos-_HeadAnchor.xyz)*_MetresToRs;
                float4 c=TracePg(origin,direction);
                if(_Solver.w>.5)return c;
                c.rgb*=_Exposure;
                if(_ToneMapping>.5)c.rgb=saturate(c.rgb*(2.51*c.rgb+.03)/(c.rgb*(2.43*c.rgb+.59)+.14));
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
