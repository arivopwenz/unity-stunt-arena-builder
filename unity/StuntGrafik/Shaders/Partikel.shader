// Partikel sederhana (debu, konfeti, asap ban).
Shader "StuntGrafik/Partikel"
{
    Properties { _MainTex ("Bentuk", 2D) = "white" {} _Terang ("Terang", Range(0,6)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Terang;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0))); o.color = v.color; o.uv = v.uv; return o; }
            float4 frag (v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv) * i.color; c.rgb *= _Terang; return c; }
            ENDHLSL
        }
    }
}
