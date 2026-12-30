// Only the mirror image in the wet street, for things that stand still and have another shader (the barrels).
// The pass is the one of the fighters, so both look the same and both are off on the low quality level.
Shader "Neon/Street Mirror"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _MaskMap ("Metal, gloss, skin, glow", 2D) = "black" {}
        _GlowPower ("Glow", Range(0, 6)) = 0
        _ShadowColor ("Shadow tint", Color) = (0.36,0.28,0.55,1)
        // the rest is not used, it keeps the material buffer the same as in Neon/Fighter
        [HideInInspector] _Relief ("", Float) = 0
        [HideInInspector] _RampThreshold ("", Float) = 0.5
        [HideInInspector] _RampSmooth ("", Float) = 0.3
        [HideInInspector] _Scatter ("", Color) = (0,0,0,1)
        [HideInInspector] _SpecStrength ("", Float) = 0
        [HideInInspector] _RimLeft ("", Color) = (0,0,0,1)
        [HideInInspector] _RimRight ("", Color) = (0,0,0,1)
        [HideInInspector] _RimMin ("", Float) = 0.5
        [HideInInspector] _RimMax ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        UsePass "Neon/Fighter/STREETMIRROR"
    }
}
