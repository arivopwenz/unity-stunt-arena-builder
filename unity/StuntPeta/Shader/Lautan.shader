// Lautan untuk tiap peta: lava, es, sirup, kota neon, kabut galaksi. Satu shader, beda angka.
Shader "StuntPeta/Lautan"
{
    Properties
    {
        _Derau ("Derau (R halus, G punggung, B retakan)", 2D) = "gray" {}
        _WarnaA ("Warna gelap", Color) = (0.1,0.02,0.02,1)
        _WarnaB ("Warna terang", Color) = (0.3,0.08,0.04,1)
        [HDR] _Nyala ("Warna urat menyala", Color) = (4,1.2,0.2,1)
        [HDR] _Garis ("Warna garis petak", Color) = (0,0,0,1)
        _Petak ("Jarak garis petak (m)", Float) = 24
        _Skala ("Ukuran pola (m)", Float) = 120
        _Laju ("Laju arus", Float) = 1
        _Retak ("0 = gelombang, 1 = retakan", Range(0,1)) = 0
        _Tajam ("Tajam urat", Range(0.5,12)) = 4
        _Pantul ("Pantulan langit", Range(0,1)) = 0.3
        _Kilau ("Kilau matahari", Range(0,3)) = 0.6
        _Sky ("Langit", 2D) = "black" {}
        _SunDir ("Arah ke matahari", Vector) = (-0.5,0.7,-0.5,0)
        _SunColor ("Warna kilau", Color) = (1,0.9,0.8,1)
        _Gelombang ("Tinggi gelombang (m)", Range(0,2)) = 0.3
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
            sampler2D _Derau, _Sky; float4 _WarnaA, _WarnaB, _Nyala, _Garis, _SunDir, _SunColor;
            float _Petak, _Skala, _Laju, _Retak, _Tajam, _Pantul, _Kilau, _Gelombang;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (float4 p : POSITION)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, p).xyz; float t = _Time.y * _Laju;
                float fade = saturate(1.0 - distance(w.xz, _WorldSpaceCameraPos.xz) / 900.0);
                w.y += _Gelombang * fade * (sin(w.x * 0.09 + t * 0.6) + sin(w.z * 0.07 - t * 0.5));
                o.w = w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Laju; float2 p = i.w.xz / _Skala;
                float2 g = tex2D(_Derau, p * 0.35 + t * float2(0.004, 0.003)).rg - 0.5;
                float3 a = tex2D(_Derau, p + g * 0.22 + t * float2(0.008, 0.005)).rgb, b = tex2D(_Derau, p * 2.7 - g * 0.15 - t * float2(0.011, -0.007)).rgb;
                float jauh = saturate(distance(i.w, _WorldSpaceCameraPos) / 2600.0);
                float urat = lerp(a.g * 0.65 + b.g * 0.45, 1.0 - min(a.b, lerp(b.b * 0.6 + 0.4, 1.0, jauh)), _Retak);
                urat = pow(saturate(urat), _Tajam);
                float3 col = lerp(_WarnaA.rgb, _WarnaB.rgb, saturate(a.r * 0.7 + b.r * 0.45 - 0.1));
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(float3((a.r - 0.5 + g.x) * 0.25, 1.0, (b.r - 0.5 + g.y) * 0.25) );
                float3 r = reflect(-v, n); r.y = abs(r.y);
                float2 uv = float2(0.5 - atan2(r.z, r.x) * 0.1591549, asin(clamp(r.y, -1.0, 1.0)) * 0.3183099 + 0.5);
                float f = 0.05 + 0.95 * pow(1.0 - saturate(dot(n, v)), 4.0);
                col = lerp(col, tex2Dlod(_Sky, float4(uv, 0, 3)).rgb, f * _Pantul);
                col += _Nyala.rgb * urat * (0.75 + 0.25 * sin(t * 0.8 + a.r * 9.0));
                if (_Garis.r + _Garis.g + _Garis.b > 0.001)
                {
                    float2 q = abs(frac(i.w.xz / _Petak) - 0.5), fw = fwidth(i.w.xz / _Petak) + 0.0001;
                    float2 k = smoothstep(0.5 - fw * 1.6 - 0.012, 0.5 - fw * 0.3, q); float ln = saturate(k.x + k.y) * saturate(1.3 - max(fw.x, fw.y) * 2.5);
                    col += _Garis.rgb * ln * (0.55 + 0.45 * sin((i.w.x + i.w.z) * 0.012 - t * 1.6));
                }
                col += _SunColor.rgb * pow(saturate(dot(n, normalize(v + normalize(_SunDir.xyz)))), 180.0) * _Kilau;
                float4 c = float4(col, 1); UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDHLSL
        }
    }
}
