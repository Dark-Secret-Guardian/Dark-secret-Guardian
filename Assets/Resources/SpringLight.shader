Shader "Aesheria/SpringLight" {
    Properties {
        [PerRendererData] _MainTex ("Painting", 2D) = "white" {}
        _Drought ("Drought", Range(0,1)) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Drought;
            struct v2f { float4 pos: SV_POSITION; float2 uv: TEXCOORD0; };
            v2f vert(appdata_base v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                fixed4 c=tex2D(_MainTex,i.uv);
                float green=saturate(5*(c.g-c.r)+.45);
                float l=dot(c.rgb,float3(.28,.59,.13));
                float3 parched=l*lerp(float3(1.05,.87,.73),float3(1.3,.82,.39),green);
                float2 q=i.uv-.5;
                c.rgb=lerp(c.rgb,parched,_Drought)*(1-dot(q,q)*.41);
                return c;
            }
            ENDCG
        }
    }
}
