// Lapisan tipis di atas lantai: pantulan planar + noise prosedural (bagian basah dan kering).
Shader "StuntGrafik/Lantai Pantul"
{
    Properties
    {
        [Normal] _Mikro ("Normal mikro", 2D) = "bump" {}
        _Kuat ("Kekuatan pantulan", Range(0,1)) = 0.55
        _Blur ("Kabur", Range(0,8)) = 2.0
        _Distorsi ("Distorsi", Range(0,0.05)) = 0.008
    }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Mikro, _PantulLantai;
            float4 _PantulLantai_TexelSize;
            float _PantulLantaiY, _PantulLantaiAktif, _Kuat, _Blur, _Distorsi;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float4 sp : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                o.w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1.0));
                o.sp = ComputeScreenPos(o.pos);
                return o;
            }
            float acak(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(acak(i), acak(i + float2(1,0)), f.x), lerp(acak(i + float2(0,1)), acak(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 4; i++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            float4 frag (v2f i) : SV_Target
            {
                float cocok = _PantulLantaiAktif * step(abs(i.w.y - _PantulLantaiY), 0.6);
                float2 uv = i.sp.xy / i.sp.w;
                uv.x = 1.0 - uv.x;                                   // kamera pantulan merekam gambar cermin
                float3 v = _WorldSpaceCameraPos - i.w;
                float jauh = length(v); v /= jauh;
                float basah = smoothstep(0.36, 0.66, fbm(i.w.xz * 0.16));
                float2 n = UnpackNormal(tex2D(_Mikro, i.w.xz * 0.5)).xy;
                uv += n * _Distorsi;
                float2 r = _PantulLantai_TexelSize.xy * _Blur * lerp(2.2, 0.7, basah);
                float3 c = tex2D(_PantulLantai, uv).rgb * 2.0;
                c += tex2D(_PantulLantai, uv + r * float2(1, 1)).rgb + tex2D(_PantulLantai, uv + r * float2(-1, 1)).rgb;
                c += tex2D(_PantulLantai, uv + r * float2(1, -1)).rgb + tex2D(_PantulLantai, uv + r * float2(-1, -1)).rgb;
                c = min(c / 6.0, 8.0);
                float f = 0.05 + 0.95 * pow(1.0 - saturate(v.y), 4.0);
                float k = saturate(f * lerp(0.45, 1.25, basah)) * _Kuat * cocok * saturate(1.0 - jauh / 160.0);
                return float4(c * k, k * 0.8);
            }
            ENDHLSL
        }
    }
}
