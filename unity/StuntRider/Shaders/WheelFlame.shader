// Api roda. Jalan di Built-in dan URP.
Shader "StuntCharacters/Wheel Flame"
{
    Properties
    {
        _Mask ("Bentuk api (R = panas, A = lidah api)", 2D) = "white" {}
        _Outer ("Warna luar", Color) = (1,0.3,0.05,1)
        _Inner ("Warna dalam", Color) = (1,0.9,0.5,1)
        _Speed ("Kecepatan", Float) = 1
        _Glow ("Terang", Range(0,4)) = 1.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Mask;
            float4 _Outer, _Inner;
            float _Speed, _Glow;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, v.vertex));
                o.uv = v.uv;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                uv.x += 0.03 * i.uv.y * sin(i.uv.x * 25.0 + t * 11.0);
                float v = saturate(i.uv.y);
                float4 a = tex2D(_Mask, float2(uv.x + t * 0.9, clamp(v * (0.93 + 0.12 * sin(t * 13.0 + i.uv.x * 9.0)), 0.01, 0.99)));
                float4 b = tex2D(_Mask, float2(uv.x * 1.0 - t * 0.55 + 0.37, clamp(v * (0.95 + 0.10 * sin(t * 17.0 + i.uv.x * 6.0)), 0.01, 0.99)));
                float alpha = saturate(max(a.a * b.a * 1.6, 0.55 * a.a));
                float3 col = lerp(_Outer.rgb, _Inner.rgb, saturate(0.5 * (a.r + b.r) + 0.1)) * _Glow;
                return float4(col, alpha);
            }
            ENDHLSL
        }
    }
}
