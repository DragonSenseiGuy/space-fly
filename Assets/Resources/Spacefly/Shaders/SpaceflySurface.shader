Shader "Spacefly/Surface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.5, 0.5, 0.5, 1)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionStrength ("Emission Strength", Float) = 0
        _RimColor ("Rim Color", Color) = (0.4, 0.8, 1, 1)
        _RimPower ("Rim Power", Float) = 2.5
        _LightDir ("Light Direction", Vector) = (0.35, 0.55, 0.75, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _BaseColor;
            fixed4 _EmissionColor;
            float _EmissionStrength;
            fixed4 _RimColor;
            float _RimPower;
            float4 _LightDir;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = _WorldSpaceCameraPos - worldPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_LightDir.xyz);
                float diffuse = saturate(dot(n, l) * 0.65 + 0.35);
                float rim = pow(1.0 - saturate(dot(n, normalize(i.viewDir))), _RimPower);
                float3 col = _BaseColor.rgb * diffuse;
                col += _RimColor.rgb * rim * _RimColor.a;
                col += _EmissionColor.rgb * _EmissionStrength;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
