Shader "Aesheria/TravelerPalette" {
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Accent ("Accent", Color) = (1,1,1,1)
        _Tint ("Tint", Float) = 1
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Accent;
            float _Tint;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata_full v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                float4 c=tex2D(_MainTex,i.uv);
                // 保留肤色，分别处理头发的金色高光和衣料。
                float yellow=smoothstep(.26,.39,c.g-c.b);
                float hair=smoothstep(.54,.69,i.uv.y)*smoothstep(.22,.5,c.g);
                float cloth=(1-smoothstep(.42,.50,i.uv.y))*smoothstep(.7,.88,c.g)*.65;
                float tone=max(yellow*hair,cloth);
                float3 dyed=_Accent.rgb*(.35*c.r+.70*c.g);
                c.rgb=lerp(c.rgb*float3(1,.95,.87),dyed,tone*_Tint);
                return c*i.color;
            }
            ENDCG
        }
    }
}
