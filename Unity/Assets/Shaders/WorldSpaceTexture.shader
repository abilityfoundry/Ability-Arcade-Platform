Shader "Custom/WorldStickyUV_Full"
{
    Properties
    {
        _MainTex    ("Texture", 2D)    = "white" {}
        _MeshSize   ("Mesh Size (X,Z)", Vector) = (10, 10, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MeshSize;     // x = mesh world size along X; y = mesh world size along Z

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                // World-space vertex position
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                // World-space object origin
                float3 objOrigin = unity_ObjectToWorld._m03_m13_m23;

                // 1. Original UV
                o.uv = v.uv;

                // 2. Calculate world offset (how far the object moved)
                float2 deltaWorld;
                deltaWorld.x = (worldPos.x - objOrigin.x) / _MeshSize.x;
                deltaWorld.y = (worldPos.z - objOrigin.z) / _MeshSize.y;

                // 3. Compensate UVs to anchor the texture in world space
                o.uv += deltaWorld;

                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv);
            }
            ENDCG
        }
    }
}
