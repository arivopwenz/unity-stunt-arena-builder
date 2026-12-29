// Untuk Built-in pipeline saja: jaring berlubang dan daun yang terlihat dari dua sisi.
Shader "StuntArena/Cutout Two Sided (Built-in)"
{
    Properties
    {
        _Color ("Warna", Color) = (1,1,1,1)
        _MainTex ("Tekstur", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.5
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Glossiness, _Metallic;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            n.z *= IN.facing > 0 ? 1.0 : -1.0;
            o.Albedo = c.rgb; o.Alpha = c.a; o.Normal = n;
            o.Metallic = _Metallic; o.Smoothness = _Glossiness;
        }
        ENDCG
    }
}
