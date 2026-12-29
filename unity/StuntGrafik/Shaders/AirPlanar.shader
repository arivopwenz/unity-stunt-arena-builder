// Air laut stylized. Jalan di Built-in dan URP (unlit + pantulan langit + kilau matahari).
Shader "StuntGrafik/Air Planar"
{
    Properties
    {
        _Deep ("Warna laut dalam", Color) = (0.03,0.40,0.60,1)
        _Shallow ("Warna laut dangkal", Color) = (0.20,0.82,0.78,1)
        _Foam ("Warna buih", Color) = (0.95,1,1,1)
        [Normal] _Waves ("Normal ombak", 2D) = "bump" {}
        _Mask ("Peta kedalaman (R) dan buih (G)", 2D) = "black" {}
        _Sky ("Langit untuk pantulan", 2D) = "white" {}
        _Origin ("Asal terrain x, z, ukuran", Vector) = (0,0,4608,0)
        _SunDir ("Arah ke matahari", Vector) = (-0.5,0.7,-0.5,0)
        _SunColor ("Warna kilau", Color) = (1,0.95,0.85,1)
        _Speed ("Kecepatan ombak", Float) = 1
        _Strength ("Kekuatan ombak", Range(0,2)) = 0.7
        _Height ("Tinggi ombak (m)", Range(0,2)) = 0.25
        _Planar ("Pantulan planar", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _Waves, _Mask, _Sky;
            float4 _Deep, _Shallow, _Foam, _Origin, _SunDir, _SunColor;
            float _Speed, _Strength, _Height, _Planar;
            sampler2D _PantulAir; float _PantulAirAktif;
            float acak(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(acak(i), acak(i + float2(1,0)), f.x), lerp(acak(i + float2(0,1)), acak(i + float2(1,1)), f.x), f.y); }

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; UNITY_FOG_COORDS(1) float4 sp : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y * _Speed;
                float fade = saturate(1.0 - distance(w.xz, _WorldSpaceCameraPos.xz) / 900.0);
                w.y += _Height * fade * (sin(w.x * 0.11 + t * 0.9) + sin(w.z * 0.083 - t * 0.7) + 0.5 * sin((w.x + w.z) * 0.19 + t * 1.3));
                o.wpos = w;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                o.sp = ComputeScreenPos(o.pos);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 p = i.wpos.xz;
                float2 n1 = UnpackNormal(tex2D(_Waves, p / 90.0 + float2(0.010, 0.006) * t)).xy;
                float2 n2 = UnpackNormal(tex2D(_Waves, p / 23.0 - float2(0.022, 0.015) * t)).xy;
                float dist = distance(i.wpos, _WorldSpaceCameraPos);
                float2 s = (n1 + n2) * _Strength / (1.0 + dist * 0.0025);
                float3 n = normalize(float3(s.x, 1.0, s.y));
                float3 v = normalize(_WorldSpaceCameraPos - i.wpos);

                float2 uv = (p - _Origin.xy) / _Origin.z;
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                float2 m = tex2Dlod(_Mask, float4(uv, 0, 0)).rg * inside.x * inside.y;
                float3 sun = normalize(_SunDir.xyz);
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, m.r) * (0.72 + 0.4 * saturate(dot(n, sun)));

                float3 r = reflect(-v, n);
                r.y = abs(r.y);
                float2 suv = float2(0.5 - atan2(r.z, r.x) * 0.1591549, asin(clamp(r.y, -1.0, 1.0)) * 0.3183099 + 0.5);
                float3 sky = min(tex2Dlod(_Sky, float4(suv, 0, 3)).rgb, 4.0);
                float2 puv = i.sp.xy / i.sp.w; puv.x = 1.0 - puv.x;
                float3 planar = min(tex2D(_PantulAir, puv + n.xz * 0.05).rgb, 6.0);
                sky = lerp(sky, planar, _PantulAirAktif * _Planar);
                sky *= 0.88 + 0.24 * noise(p * 0.02 + t * 0.03);
                float fres = 0.03 + 0.72 * pow(1.0 - saturate(dot(n, v)), 5.0);
                col = lerp(col, sky, fres);

                float ripple = saturate(0.5 + 0.9 * (n1.x + n2.y));
                float edge = m.g + 0.12 * sin(m.g * 24.0 - t * 1.6);
                col = lerp(col, _Foam.rgb, smoothstep(0.35, 0.85, edge * (0.6 + 0.6 * ripple)) * 0.9);

                col += _SunColor.rgb * pow(saturate(dot(n, normalize(v + sun))), 420.0) * 1.6;
                float4 outc = float4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outc);
                return outc;
            }
            ENDHLSL
        }
    }
}
