// Light added over the arena, for the beast's seal and trail. A seal's texture holds its drawing in
// alpha and, in red, when each part is inked, so that it can be drawn on stroke by stroke.
Shader "Beyblade/Beast Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Coverage (A) and inking time (R)", 2D) = "white" {}
        [PerRendererData] _Progress ("Share inked", Float) = 2
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Pixel
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float _Progress;

            static const float HotEdge = 0.12; // share of the drawing still white behind the pen

            Pixel vert(Vertex v)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Pixel i) : SV_Target
            {
                fixed4 sample = tex2D(_MainTex, i.uv);
                float behind = _Progress - sample.r;
                float hot = 1 - saturate(behind / HotEdge);
                float alpha = sample.a * i.color.a * step(0, behind);
                return fixed4(lerp(i.color.rgb, 1, hot) * alpha, alpha);
            }
            ENDCG
        }
    }
}
