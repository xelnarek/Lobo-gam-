using System;
using System.Collections.Generic;

namespace Lobo.UnityRuntime
{
    public static class LoboControlPolicy
    {
        public static float Step(float value,float min,float max,float increment,int direction)
        {
            if(float.IsNaN(value)||float.IsInfinity(value))value=min;
            if(increment<=0 || direction==0)return Math.Max(min,Math.Min(max,value));
            float stepped=(float)Math.Round((value-min)/increment+Math.Sign(direction))*increment+min;
            return Math.Max(min,Math.Min(max,stepped));
        }
        public static float InterfaceScale(int width,int height,int preset)
        {
            float baseline=LoboClientRules.UiScale(width,height),factor=preset==1?.88f:preset==2?1.12f:preset==3?1.22f:1;
            float usable=Math.Min(Math.Max(1,width)/320f,Math.Max(1,height)/320f);
            return Math.Max(.75f,Math.Min(1.55f,Math.Min(baseline*factor,usable)));
        }
        public static float PanelFraction(float width,float height,bool menu,int preset)
        {
            if(preset==3||!LoboClientRules.OfficeSplit(width,height))return 1f;
            return preset==1?.46f:preset==2?.75f:menu?.52f:.61f;
        }
        // History is not the same as active game or device settings. Never DeleteAll.
        public static string[] HistoryKeys(bool completedNightCase)
        {
            var keys=new List<string>{"lobo.cases","lobo.best",LoboCampaignStore.PrefsKey};
            if(completedNightCase)keys.Add("lobo.night.v1");
            return keys.ToArray();
        }
    }
}
