// Patung raksasa: warna asli karakter dicampur bahan peta (batu berlava, es bersalju, gula, logam emas).
Shader "StuntPeta/Patung"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur asli", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna asli", Color) = (1,1,1,1)
        _Bahan ("Warna bahan", Color) = (0.5,0.5,0.5,1)
        _Cerah ("Cerahkan warna gelap (gamma)", Range(0.3,1)) = 1
        _Campur ("Campuran bahan", Range(0,1)) = 0.5
        _Detail ("Detail bahan (triplanar)", 2D) = "gray" {}
        _DetailKuat ("Kekuatan detail", Range(0,1)) = 0.6
        _DetailSkala ("Ukuran detail (m)", Float) = 9
        [NoScaleOffset] _Emisi ("Urat menyala (triplanar)", 2D) = "black" {}
        [HDR] _EmisiWarna ("Warna urat", Color) = (0,0,0,1)
        _Atas ("Lapisan di atas (salju, krim)", Range(0,1)) = 0
        _AtasWarna ("Warna lapisan atas", Color) = (1,1,1,1)
        [HDR] _Tepi ("Cahaya tepi", Color) = (0.2,0.3,0.4,1)
        _TepiPangkat ("Tajam cahaya tepi", Range(0.5,8)) = 3
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.4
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_Detail); SAMPLER(sampler_Detail); TEXTURE2D(_Emisi);
            float4 _BaseMap_ST, _BaseColor, _Bahan, _EmisiWarna, _AtasWarna, _Tepi;
            float _Cerah, _Campur, _DetailKuat, _DetailSkala, _Atas, _TepiPangkat, _Metallic, _Smoothness;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float3 o : TEXCOORD3; float3 no : TEXCOORD4; float fog : TEXCOORD5; };
            V vert (A i)
            {
                V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n);
                float s = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                o.o = i.p.xyz * s / _DetailSkala; o.no = i.n; o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            #define TRI(t) (SAMPLE_TEXTURE2D(t, sampler_Detail, i.o.zy).rgb * b.x + SAMPLE_TEXTURE2D(t, sampler_Detail, i.o.xz).rgb * b.y + SAMPLE_TEXTURE2D(t, sampler_Detail, i.o.xy).rgb * b.z)
            half4 frag (V i) : SV_Target
            {
                float3 N = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.w), b = pow(abs(normalize(i.no)), 4.0); b /= b.x + b.y + b.z;
                float3 asli = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb; asli = pow(max(asli, 0.0001), _Cerah); float d = TRI(_Detail).r;
                float l = dot(asli, float3(0.3, 0.59, 0.11));
                float3 c = lerp(asli, _Bahan.rgb * lerp(0.45, 1.35, saturate(l * 1.6)), _Campur) * lerp(1.0, d * 1.7 + 0.15, _DetailKuat);
                float atas = smoothstep(0.42, 0.72, N.y + (d - 0.5) * 0.5) * _Atas; c = lerp(c, _AtasWarna.rgb, atas);
                Light s = GetMainLight(TransformWorldToShadowCoord(i.w)); float nl = dot(N, s.direction), bayang = lerp(0.35, 1.0, s.shadowAttenuation);
                float3 cahaya = s.color * saturate(nl * 0.75 + 0.25) * bayang + SampleSH(N);
                float3 H = normalize(s.direction + v); float pg = exp2(1.0 + _Smoothness * 9.0), met = _Metallic * (1.0 - atas);
                float3 f0 = lerp(float3(0.04, 0.04, 0.04), c, met); float fr = pow(1.0 - saturate(dot(N, v)), 5.0);
                float3 o = c * (1.0 - met * 0.85) * cahaya + f0 * s.color * pow(saturate(dot(N, H)), pg) * (pg + 8.0) / 25.0 * saturate(nl) * bayang;
                o += GlossyEnvironmentReflection(reflect(-v, N), 1.0 - _Smoothness, 1.0) * (f0 + (1.0 - f0) * fr) * lerp(_Smoothness, 1.0, met);
                o += _Tepi.rgb * pow(1.0 - saturate(dot(N, v)), _TepiPangkat);
                o += TRI(_Emisi) * _EmisiWarna.rgb * (1.0 - atas) * (0.8 + 0.2 * sin(_Time.y * 1.7 + i.o.y * 3.0));
                return half4(MixFog(o, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
