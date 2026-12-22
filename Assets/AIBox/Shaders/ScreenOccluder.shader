// Writes only depth, no color. A copy of an object drawn with it "cuts" whatever the same camera draws behind it.
// Used by PixelEffect: the sharp camera draws only the screens, so it needs to know that the chair is in front of them.
Shader "AIBox/ScreenOccluder"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            ZWrite On
            ZTest LEqual
            ColorMask 0

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 vert (float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            fixed4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
