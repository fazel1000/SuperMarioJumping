Shader "ShrekRoom/DriftingVeil"
{
    Properties
    {
        _MainTex ("Turbulence", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,0.1)
        _Drift ("Lifetime", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Drift;
                half4 _Tint;
            CBUFFER_END
            struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 flow:TEXCOORD1; };
            Data vert(float3 vertex:POSITION)
            {
                Data o;
                float age=saturate((_Time.y-_Drift.x)*_Drift.y);
                float seed=_Drift.z;
                float phase=age*3.7+seed;
                float3 center=TransformObjectToWorld(float3(0,0,0));
                center+=float3(.41*sin(phase),.09*sin(1.7*phase)+.19*age,.41*cos(phase*.75));
                float3 view=TransformWorldToView(center);
                float fade=smoothstep(.65,2.3,-view.z)*(1-smoothstep(13,18,-view.z));
                view.xy+=vertex.xy*float2(_Drift.w,.26+.16*age);
                o.pos=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=vertex.xy;
                o.flow=float4(age,seed,phase,fade*smoothstep(0,.24,age)*(1-smoothstep(.65,1,age)));
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float2 p=i.uv;
                float2 adv=p*float2(.41,.19)+i.flow.y+float2(i.flow.x*.28,-i.flow.x*.11);
                half warp=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,adv).r-.5;
                p.y+=warp*.42+.12*sin(4*p.x+i.flow.z);
                float2 q=adv*2.8+float2(-.56,.26)*i.flow.x+warp*.17;
                half detail=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q).r;
                half field=smoothstep(.18,.82,.52+warp*.9+(detail-.5)*.55);
                half edge=saturate(1-dot(p,p))*saturate(1-dot(i.uv,i.uv));
                return half4(_Tint.rgb,_Tint.a*i.flow.w*field*edge);
            }
            ENDHLSL
        }
    }
}
