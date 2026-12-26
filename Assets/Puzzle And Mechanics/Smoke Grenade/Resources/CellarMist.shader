Shader "Cellar/AshVeil"
{
    Properties { _MainTex ("Cloud",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            sampler2D _MainTex;
            Output vert(Input i)
            {
                Output o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.uv=i.uv;o.color=i.color;
                o.color.a*=saturate((o.pos.w-.12)*2.4);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half4 fog=tex2D(_MainTex,i.uv);
                return half4(i.color.rgb*(.56+fog.r*.86),i.color.a*fog.a);
            }
            ENDHLSL
        }
    }
}
