using System;

namespace Lobo.UnityRuntime
{
    // Layout shared by UI Toolkit and ordinary C# smoke tests; these dimensions
    // are logical panel units and do not change the rendering-resolution budget.
    public static class LoboAdventureUiRules
    {
        public static bool WideCover(float width,float height)=>width>=610&&width>height*1.22f;
        public static float CoverHeight(float height,bool wide)=>wide?Clamp(height*.82f,190,650):Clamp(height*.44f,150,355);
        public static float HeaderButtonWidth(float width)=>width<325?Clamp((width-61)/4,45,58):width<540?64:88;
        public static string HeaderTitle(float width)=>width<315?"":width<390?"LOBO":width<700?"LOBO / 3D":"LOBO / DWIE GODZINY PO BUŁKACH";
        public static float HeaderTitleSize(float width)=>width<325?10:width<540?12:15;
        public static float DialogueWidth(float width,float height)=>Math.Min(Math.Max(160,width-24),width>height*1.25f?Math.Min(640,width*.62f):590);
        public static float DialogueHeightPercent(float height)=>height<360?92:height<540?80:63;
        public static float JournalScrollHeight(float natural,float height)=>Clamp(natural,64,Math.Max(64,height*.48f));
        public static float MissionWidth(float width,float height)=>width>height*1.16f?Math.Min(310,(width-12)*.41f):Math.Max(1,width-12);
        private static float Clamp(float value,float min,float max)=>Math.Max(min,Math.Min(max,value));
    }
}
