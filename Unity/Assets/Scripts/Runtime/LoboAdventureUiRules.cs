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
        // Candidates are already range-checked, visible, unique and in a stable order.
        public static int ChooseTarget(float[] scores,int count,int previous,bool pinned,bool cycle)
        {
            if(count<=0)return -1;
            bool valid=previous>=0&&previous<count;
            if(valid&&cycle)return (previous+1)%count;
            if(valid&&pinned)return previous;
            int best=0;
            for(int i=1;i<count;i++)if(scores[i]<scores[best])best=i;
            return valid&&scores[previous]<=scores[best]+.12f?previous:best;
        }
        public static string FieldAction(string id,LoboAdventureProgress p,bool onPad)
        {
            switch(id){
                case "estate-ikar-scent":
                    if(LoboAdventureRules.CanOfferIkarEnvelope(p))return "DAJ KOPERTĘ";
                    return p.trackingIkar?"WĄCHAJ":"SPRAWDŹ";
                case "estate-bus-stop":return p.line000Ticket?"POWTÓRZ":LoboAdventureRules.HasLine000Signal(p)?"DOSTRÓJ":"ROZKŁAD";
                case "estate-manhole":return p.zdzislawStarted&&!p.zdzislawDone&&(p.zdzislawAnomalies&2)==0?"ZMIERZ":"ZBADAJ";
                case "entry-door":return p.estateInitialized&&!p.estateSolved?"SPRAWDŹ":"OTWÓRZ";
                case "fuse":case "cassette":return "PODNIEŚ";
                case "maintenance-log":return "CZYTAJ";
                case "breaker":return p.powerRestored?"KONTROLA":p.fuseCollected?"WŁÓŻ 25 A":"SPRAWDŹ";
                case "radio":return LoboAdventureRules.CanTuneRadio(p)?"DOSTRÓJ":"SPRAWDŹ";
                case "archive-door":return p.radioTuned?"OTWÓRZ":"SPRAWDŹ";
                case "archive-file":return "CZYTAJ";
                case "estate-gym-one":case "estate-gym-two":case LoboAdventureRules.GymTin:return "OBEJRZYJ";
                case "estate-gym-bar":return "ODCZYTAJ";
                case "estate-par-pad":
                    if(p.parishOpen)return "SPRAWDŹ";
                    return p.dogToPad||(p.dogStay&&onPad)?"ODWOŁAJ":"NA WAGĘ";
                case "estate-par-grate":
                    return p.dogFetch||p.dogCarrying||(p.parishEvidence&LoboAdventureRules.BrassKey)!=0?"SPRAWDŹ":"PRZYNIEŚ";
                case "estate-par-lock":
                    if(p.parishOpen|| (p.parishEvidence&7)!=7)return "SPRAWDŹ";
                    return p.dogStay&&onPad?"OTWÓRZ":"ODBLOKUJ";
                case "estate-garage":
                    return p.garageUnlocked||(p.neighborhoodClues&LoboAdventureRules.NeighborhoodAll)!=LoboAdventureRules.NeighborhoodAll?"SPRAWDŹ":"WPISZ KOD";
                case "estate-relic15":return p.metMarek15?"WEŹ":"OBEJRZYJ";
                case "estate-stone15":return p.cellarRelic?"ODCZYTAJ":"ZBADAJ";
                case "estate-tin13-1":case "estate-tin13-2":case "estate-tin13-3":return "PODSŁUCH";
                case "estate-krypta-invite":return "WEZWANIE";
                case "estate-krypta-door":return p.kryptaOpen?"SPRAWDŹ":"DOMOFON";
                case "estate-krypta-archive":return "CZYTAJ";
                case "estate-krypta-relay1":case "estate-krypta-relay2":case "estate-krypta-relay3":return "POŁĄCZ";
                case "estate-krypta-council":return p.kryptaEnding!=0?"POWTÓRZ":"POSIEDZENIE";
                case "estate-jarek-a":case "estate-jarek-b":return "ZMIERZ";
                case "estate-jarek-c":return "Z KLUSKĄ";
                case "estate-jarek-recorder":return p.jarekStage==1?"DEKODUJ":"SPRAWDŹ";
                case "estate-tenant15":return "ZADZWOŃ";
                case "estate-tide-1":case "estate-tide-2":case "estate-tide-3":
                    return !p.tideInscription||LoboAdventureRules.TideValveClosed(p,id[id.Length-1]-'0')?"SPRAWDŹ":"PRZEKRĘĆ";
                case "estate-ranch-0":return "POIDŁO";
                case "estate-ranch-1":return "ŚLADY";
                case "estate-ranch-2":return "PAŚNIK";
                case "estate-ranch-3":return (p.ranchClues&8)!=0?"TUNEL":p.dogErrand==LoboAdventureRules.RanchTunnel?"ODBIERZ":"WĘSZ";
                case "estate-ranch-ink-0":case "estate-ranch-ink-1":case "estate-ranch-ink-2":
                    return p.ranchPrint==3?"POWTÓRZ":p.ranchVerdict==0?"SPRAWDŹ":"STEMPLUJ";
                case "estate-deposit-collector":return "ROZMAWIAJ";
                case "estate-deposit-machine":return p.depositQuestDone?"POWTÓRZ":"SPRAWDŹ";
                case "estate-deposit-label":return p.trackingDeposit?"PODNIEŚ":"WĘSZ";
                case "estate-cine-show":return p.cinemaShown?"POWTÓRZ":p.cinemaBits==7?"SEANS":"SPRAWDŹ";
                default:return null;
            }
        }
        public static string RadioRequirement(LoboAdventureProgress p)
        {
            if(p.radioTuned)return "Sygnał 98,4 MHz jest zapisany. Przejdź do drzwi archiwum.";
            if(!p.powerRestored)return p.fuseCollected?"Masz bezpiecznik 25 A. Włóż go do skrzynki zasilania.":
                "Radio nie ma zasilania. Bezpiecznik 25 A jest w pomieszczeniu ochrony.";
            if(!p.maintenanceLogCollected)return "Brakuje częstotliwości. Odszukaj dziennik konserwatora.";
            if(!p.cassetteCollected)return "Znasz już częstotliwość. Znajdź kasetę z trzema impulsami.";
            return "";
        }

        private static float Clamp(float value,float min,float max)=>Math.Max(min,Math.Min(max,value));
    }
}
