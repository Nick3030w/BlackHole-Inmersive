Shader "CAPERS/Presentación HDR relativista"
{
 Properties { _MainTex ("Radiancia", 2D) = "black" {} }
 SubShader
 {
    Cull Off ZTest Always ZWrite Off
    Pass
    {
        CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment Blur
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        float3 Extract(float2 uv)
        {
            float3 c=tex2D(_MainTex,uv).rgb;
            return c*saturate((max(c.r,max(c.g,c.b))-.75)*.5);
        }
        float4 Blur(v2f_img i):SV_Target
        {
            float2 h=_MainTex_TexelSize.xy*3;
            float3 s=Extract(i.uv)*.38;
            s+=(Extract(i.uv+float2(h.x,h.y))+Extract(i.uv+float2(-h.x,h.y))
                +Extract(i.uv+float2(h.x,-h.y))+Extract(i.uv-float2(h.x,h.y)))*.155;
            return float4(s,1);
        }
        ENDCG
    }
    Pass
    {
        CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment Display
        #include "UnityCG.cginc"
        sampler2D _MainTex, _CapersGlow;
        float4 _MainTex_TexelSize;
        float _Exposure;
        float _PostEnabled;
        float4 Display(v2f_img i):SV_Target
        {
            float3 main=tex2D(_MainTex,i.uv).rgb;
            if(_PostEnabled<.5)return float4(max(0,main*_Exposure),1);
            float2 h=_MainTex_TexelSize.xy*.58;
            float3 horizontal=(tex2D(_MainTex,i.uv+float2(h.x,0)).rgb+tex2D(_MainTex,i.uv-float2(h.x,0)).rgb)*.5;
            float3 vertical=(tex2D(_MainTex,i.uv+float2(0,h.y)).rgb+tex2D(_MainTex,i.uv-float2(0,h.y)).rgb)*.5;
            float difference=max(length(main-horizontal),length(main-vertical));
            main=lerp(main,(horizontal+vertical)*.5,.18*saturate((difference-.09)*2));
            float3 c=max(0,(main+tex2D(_CapersGlow,i.uv).rgb*.13)*_Exposure);
            return float4(saturate(c*(2.51*c+.03)/(c*(2.43*c+.59)+.14)),1);
        }
        ENDCG
    }
 }
 Fallback Off
}
