// Cahaya volumetrik: sinar matahari menembus bayangan, dengan kabut noise prosedural.
Shader "StuntGrafik/Cahaya Volumetrik"
{
    Properties
    {
        _Kepadatan ("Kepadatan kabut", Range(0,0.02)) = 0.0016
        _Sinar ("Kekuatan sinar", Range(0,4)) = 1.1
        _Jarak ("Jarak maksimum (m)", Float) = 200
        _Langkah ("Jumlah langkah", Range(8,64)) = 32
        _Arah ("Fokus ke matahari", Range(0,0.95)) = 0.72
        _Skala ("Skala noise", Float) = 0.035
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            Name "Volumetrik"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Kepadatan, _Sinar, _Jarak, _Langkah, _Arah, _Skala;

            float Acak(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float Noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Acak(i), Acak(i + float3(1,0,0)), f.x), lerp(Acak(i + float3(0,1,0)), Acak(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Acak(i + float3(0,0,1)), Acak(i + float3(1,0,1)), f.x), lerp(Acak(i + float3(0,1,1)), Acak(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            float4 frag (Varyings IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float raw = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, raw);
                #endif
                float3 ujung = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 mata = GetCameraPositionWS();
                float3 arah = ujung - mata;
                float jarak = length(arah);
                arah /= max(jarak, 0.0001);
                jarak = min(jarak, _Jarak);

                Light sun = GetMainLight();
                float g = _Arah, mu = dot(arah, sun.direction);
                float fase = (1.0 - g * g) / pow(max(1.0 + g * g - 2.0 * g * mu, 0.0001), 1.5) * 0.25;

                int n = (int)_Langkah;
                float acak = frac(52.9829189 * frac(dot(IN.positionCS.xy, float2(0.06711056, 0.00583715))));
                float tembus = 1.0, cahaya = 0.0, t0 = 0.0;
                [loop] for (int i = 0; i < n; i++)
                {
                    float a = (i + 1.0) / n, t1 = jarak * a * a;       // langkah rapat di dekat kamera
                    float dt = t1 - t0;
                    float3 p = mata + arah * (t0 + dt * acak);
                    float d = _Kepadatan * (0.35 + 1.3 * Noise3(p * _Skala + float3(_Time.y * 0.12, 0, _Time.y * 0.07)));
                    float bayang = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    float serap = exp(-d * dt);
                    cahaya += tembus * (1.0 - serap) * bayang;
                    tembus *= serap;
                    t0 = t1;
                }
                float3 warna = sun.color * cahaya * fase * _Sinar;
                return float4(warna, (1.0 - tembus) * 0.35);
            }
            ENDHLSL
        }
    }
}
