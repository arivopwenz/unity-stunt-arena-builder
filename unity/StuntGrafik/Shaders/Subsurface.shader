// URP Lit + subsurface: cahaya menembus daun, kain balon, atau kulit.
Shader "StuntGrafik/Subsurface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Kekuatan normal", Float) = 1
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _Metallic ("Metallic", Range(0,1)) = 0
        _SSSColor ("Warna tembus cahaya", Color) = (0.6,0.9,0.25,1)
        _SSS ("Kekuatan tembus", Range(0,3)) = 1
        _Lembut ("Bayangan lembut (wrap)", Range(0,1)) = 0.4
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            float4 _BaseMap_ST, _BaseColor, _SSSColor;
            float _BumpScale, _Smoothness, _Metallic, _SSS, _Lembut;

            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float fog : TEXCOORD4; };

            V vert (A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                float3 dasar = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 nts = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 N0 = normalize(i.n), T = i.t.xyz, B = cross(N0, T) * i.t.w;
                float3 N = normalize(nts.x * T + nts.y * B + nts.z * N0);
                float3 V0 = GetWorldSpaceNormalizeViewDir(i.w);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                float ao = 1.0, aoL = 1.0;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos));
                ao = f.indirectAmbientOcclusion; aoL = f.directAmbientOcclusion;
                #endif
                float bayang = sun.shadowAttenuation;
                float ndl = dot(N, sun.direction);
                float wrap = saturate((ndl + _Lembut) / ((1.0 + _Lembut) * (1.0 + _Lembut)));
                float3 difus = lerp(wrap * _SSSColor.rgb, saturate(ndl).xxx, saturate(ndl + 0.5));     // tepi bayangan berwarna
                difus *= bayang;
                float tembus = pow(saturate(dot(V0, -normalize(sun.direction + N * 0.35))), 4.0) + 0.25 * saturate(-ndl);
                float3 lewat = _SSSColor.rgb * tembus * _SSS * (0.35 + 0.65 * bayang);

                float3 H = normalize(sun.direction + V0);
                float pangkat = exp2(1.0 + _Smoothness * 10.0);
                float kilau = pow(saturate(dot(N, H)), pangkat) * (pangkat + 8.0) / 32.0 * 0.04 * saturate(ndl) * bayang;

                float3 warna = dasar * (1.0 - _Metallic) * ((difus + lewat) * sun.color * aoL + SampleSH(N) * ao);
                warna += kilau * sun.color;
                float fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V0)), 5.0);
                warna += GlossyEnvironmentReflection(reflect(-V0, N), 1.0 - _Smoothness, ao) * fres * _Smoothness;
                warna = MixFog(warna, i.fog);
                return half4(warna, 1.0);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
