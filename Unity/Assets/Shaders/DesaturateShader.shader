Shader "Custom/DesaturateCutoutShader"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Desaturation("Desaturation Level", Range(0.0, 1.0)) = 0
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha
        AlphaTest Greater [_Cutoff]
        ZWrite On
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float _Desaturation;
            float _Cutoff;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                float gray = dot(col.rgb, float3(0.299, 0.587, 0.114));
                col.rgb = lerp(float3(gray, gray, gray), col.rgb, 1 - _Desaturation);
                
                // Apply the clipping test
                clip(col.a - _Cutoff);
                
                return col;
            }
            ENDCG
        }
    }
}