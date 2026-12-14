Shader "Taller/RoomDepth" {
 SubShader {
  Tags { "Queue"="Geometry-20" }
  Pass {
   ZWrite On ColorMask 0 Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct Input { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Output { float4 pos:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
   Output vert(Input v) {
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = UnityObjectToClipPos(v.vertex);
    return o;
   }
   fixed4 frag(Output i):SV_Target {return 0;}
   ENDCG
  }
 }
}