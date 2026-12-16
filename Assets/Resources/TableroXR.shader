Shader "Taller/TableroXR"
{
    Properties { _Board ("Centro y semiejes", Vector) = (0,0,.5,.3) }
    SubShader
    {
        Tags { "Queue"="Geometry+5" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Board;
            struct Vertex { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varying { float4 pos:SV_POSITION; float2 pt:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varying vert(Vertex v)
            {
                Varying o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Varying,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.pt=v.vertex.xz-_Board.xy;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 d=_Board.zw-abs(i.pt);
                float rim=min(d.x,d.y);
                float2 grid=i.pt*10;
                float2 lines=abs(frac(grid+.5)-.5)/max(fwidth(grid),.0001);
                float gridLine=1-smoothstep(.2,1.1,min(lines.x,lines.y));
                float3 steel=lerp(float3(.065,.118,.158),float3(.115,.206,.245),gridLine);
                float2 pin=abs(frac(grid+.5)-.5);
                steel=lerp(steel,float3(.018,.038,.056),1-smoothstep(.05,.08,length(pin)));
                float along=d.x<d.y ? i.pt.y : i.pt.x;
                float stripe=step(.5,frac((along+rim)*14));
                if(rim<.026) steel=lerp(float3(.026,.049,.066),float3(.95,.54,.095),stripe);
                if(rim<.004 || (rim>.026 && rim<.031)) steel=float3(.28,.86,.75);
                return fixed4(steel,1);
            }
            ENDCG
        }
    }
}
