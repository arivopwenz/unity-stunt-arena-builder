// Untuk Built-in pipeline saja: jubah dan kain yang terlihat dari dua sisi.
Shader "StuntCharacters/Two Sided (Built-in)"
{
    Properties
    {
        _Color ("Warna", Color) = (1,1,1,1)
        _MainTex ("Tekstur", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metallic (R) Smoothness (A)", 2D) = "white" {}
        _GlossMapScale ("Smoothness", Range(0,1)) = 0.3
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _GlossMapScale, _Metallic;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 mg = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            float3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            n.z *= IN.facing > 0 ? 1.0 : -1.0;
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Normal = n;
            o.Metallic = mg.r * _Metallic;
            o.Smoothness = mg.a * _GlossMapScale;
        }
        ENDCG
    }
}
