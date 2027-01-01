// Hologram: garis pindai, tepi menyala, sesekali berkedip. Tetap terlihat warna asli karakternya.
Shader "StuntPeta/Hologram"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur asli", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna asli", Color) = (1,1,1,1)
        [HDR] _Warna ("Warna hologram", Color) = (0.2,1.6,2,1)
        _Asli ("Campuran warna asli", Range(0,1)) = 0.45
        _Isi ("Terang isi", Range(0,2)) = 0.55
        _Garis ("Garis pindai per meter", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Nyala"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_ST, _BaseColor, _Warna; float _Asli, _Isi, _Garis;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; };
            V vert (A i)
            {
                V o; o.w = TransformObjectToWorld(i.p.xyz); float t = _Time.y, k = step(0.985, sin(t * 2.3 + UNITY_MATRIX_M._m03) * sin(t * 1.1)) ;
                o.w.x += k * step(0.5, frac(o.w.y * 0.13 + t * 4.0)) * 1.2; o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.w), N = normalize(i.n), a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float tepi = pow(1.0 - saturate(abs(dot(N, v))), 2.2), jarak = distance(i.w, _WorldSpaceCameraPos), g = 0.5 + 0.5 * sin((i.w.y * _Garis - _Time.y * 1.5) * 6.2831);
                g = lerp(g, 0.6, saturate(jarak / 700.0)); float pita = smoothstep(0.94, 1.0, frac(i.w.y * 0.012 - _Time.y * 0.16));
                float l = dot(a, float3(0.3, 0.59, 0.11)); float3 isi = lerp(_Warna.rgb * (0.25 + l * 1.5), a * 1.9 + _Warna.rgb * 0.12, _Asli);
                float bentuk = 0.55 + 0.45 * saturate(dot(N, normalize(float3(-0.4, 0.7, -0.5)))); float3 c = isi * bentuk * _Isi * (0.55 + 0.45 * g) + _Warna.rgb * (tepi * 1.25 + pita * 0.5);
                float al = saturate(0.45 + 0.25 * g + tepi * 0.5); return half4(c, al * 0.9);
            }
            ENDHLSL
        }
    }
}
