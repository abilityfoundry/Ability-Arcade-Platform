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
            float4 _MeshSize;     // x = Mesh 在 X 轴上的世界尺寸，y = Mesh 在 Z 轴上的世界尺寸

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
                // 世界空间顶点坐标
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                // 物体原点在世界空间的坐标
                float3 objOrigin = unity_ObjectToWorld._m03_m13_m23;

                // 1. 原始 UV
                o.uv = v.uv;

                // 2. 计算世界偏移（物体移动了多少）
                float2 deltaWorld;
                deltaWorld.x = (worldPos.x - objOrigin.x) / _MeshSize.x;
                deltaWorld.y = (worldPos.z - objOrigin.z) / _MeshSize.y;

                // 3. UV 补偿：让纹理“钉死”在世界上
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
