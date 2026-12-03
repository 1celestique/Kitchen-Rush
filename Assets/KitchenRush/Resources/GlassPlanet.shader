// كوكب زجاجي خفيف: النص شفاف، الأطراف تلمع (أزرق تحت ووردي فوق)، ولمعة من النور.
// شادر بسيط (بدون انعكاسات ثقيلة) عشان يمشي على الجوال.
Shader "BlueOrbit/GlassPlanet"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.65, 0.8, 1, 0.06)
        _RimA ("Rim Bottom", Color) = (0.55, 0.75, 1, 1)
        _RimB ("Rim Top", Color) = (1, 0.62, 0.82, 1)
        _RimPower ("Rim Power", Float) = 2.6
        _Spec ("Spec", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _RimA;
            half4 _RimB;
            half _RimPower;
            half _Spec;
        CBUFFER_END
        struct Attr { float4 pos : POSITION; float3 nrm : NORMAL; };
        struct Vary { float4 pos : SV_POSITION; float3 nrm : TEXCOORD0; float3 wpos : TEXCOORD1; float oy : TEXCOORD2; };
        Vary vert(Attr i)
        {
            Vary o;
            VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
            o.pos = p.positionCS;
            o.wpos = p.positionWS;
            o.nrm = TransformObjectToWorldNormal(i.nrm);
            o.oy = i.nrm.y;
            return o;
        }
        half4 shade(Vary i, half side)
        {
            float3 n = normalize(i.nrm) * side;
            float3 v = normalize(GetWorldSpaceViewDir(i.wpos));
            half f = pow(1.0 - saturate(abs(dot(n, v))), _RimPower);
            half3 rim = lerp(_RimA.rgb, _RimB.rgb, saturate(i.oy * 0.5 + 0.5));
            Light l = GetMainLight();
            float3 h = normalize(l.direction + v);
            half s = pow(saturate(dot(n, h)), 90.0) * _Spec;
            half3 col = _Tint.rgb + rim * f * 1.6 + s;
            half a = saturate(_Tint.a + f * 0.8 + s);
            return half4(col, a);
        }
        ENDHLSL

        // الوجه الداخلي (ورا) أول: يعطي إحساس إن الكرة مجسمة
        Pass
        {
            Name "GlassBack"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragB
            half4 fragB(Vary i) : SV_Target { half4 c = shade(i, -1); c.a *= 0.35; return c; }
            ENDHLSL
        }
        // الوجه القدامي
        Pass
        {
            Name "GlassFront"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragF
            half4 fragF(Vary i) : SV_Target { return shade(i, 1); }
            ENDHLSL
        }
    }
    FallBack Off
}
