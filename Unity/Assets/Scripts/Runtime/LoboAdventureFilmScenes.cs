using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Short, skippable live 3D scenes. The flashback set contains copies of actors,
    // never the playable character or evidence. No extra video download.
    public sealed partial class LoboUnityShell
    {
        private Transform _garageFilmMichal,_garageFilmPiotr,_garageFilmRadio;
        private Transform _conversationFilmActor,_conversationFilmAsia,_conversationFilmDog;
        private AdventureModelMotion _conversationActorMotion,_conversationAsiaMotion,_conversationDogMotion;
        private float _conversationFilmHeight;
        private AdventureModelMotion _garageMichalMotion,_garagePiotrMotion;
        private Renderer _garageRadioLamp;

        private Transform _benchMotor,_sok,_carbonSlip;

        private bool _filmPresentationActive;
        private AmbientMode _filmOldAmbientMode;
        private Color _filmOldAmbient,_filmOldAmbientSky,_filmOldAmbientEquator,_filmOldAmbientGround;
        private bool _filmOldFog;
        private FogMode _filmOldFogMode;
        private Color _filmOldFogColor;
        private float _filmOldFogDensity;
        private int _filmOldAA,_filmOldCascades;
        private ShadowQuality _filmOldShadowQuality;
        private ShadowResolution _filmOldShadowResolution;
        private float _filmOldShadowDistance;
        private AnisotropicFiltering _filmOldAnisotropic;
        private bool _filmOldCameraAA;
        private Color _filmOldKeyColor;
        private Quaternion _filmOldKeyRotation;
        private float _filmOldKeyIntensity,_filmOldKeyStrength,_filmOldKeyBias,_filmOldKeyNormalBias;
        private LightShadows _filmOldKeyShadows;
        private Vector3 _filmCameraFromPosition,_filmCameraLastPosition;
        private Quaternion _filmCameraFromRotation,_filmCameraLastRotation;
        private float _filmCameraFromLens,_filmCameraLastLens,_filmCameraBlendStart;
        private int _filmCameraBeat=-2;
        private float _filmSafeShift,_filmSafeZoom;
        private readonly RaycastHit[] _filmCameraHits=new RaycastHit[12];
        private VisualElement _filmLetterboxTop,_filmLetterboxBottom,_filmColorGrade;
        private static readonly string[] GarageFilmLines={
            "Wymieniam silniczek. Pradziad tym odkurzał, jak jeszcze było co dziedziczyć.",
            "Michał, mam sok. Kaktus. Dwieście mililitrów.",
            "Piotrek, to wódka. Sok jest w rubryce «owoce mojej pracy».",
            "To zostawiam na imieniny odkurzacza. Lecę po bułki.",
            "Czekaj. Wciągnął kurz, a wypluł ci wezwanie.",
            "Urząd Rzeczy Zaginionych. Piotr. Zaginie dziś o dziewiętnastej dziesięć.",
            "Pierwszy raz urząd zdążył przed terminem.",
            "Schowaj kopię w skrzynce. Kupię chleb i pójdę odwołać zaginięcie."
        };
        private static readonly string[] GarageSpeakers={"MICHAŁ","PIOTR","MICHAŁ","PIOTR","MICHAŁ","RADIO / KOMUNIKAT","MICHAŁ","PIOTR"};
        private static readonly string[][] WitnessReels={
            new[]{"Klient przede mną prosił o chleb na zakwasie i minutę ciszy.",
                  "Ktoś umarł?","Nie. Kasa samoobsługowa przestała mówić. Wszyscy płakali."},
            new[]{"Nagrywam całą dobę. Wczoraj ukradli nam pięć minut.",
                  "Ma pan złodzieja na taśmie?","Mam. Przestawiam zegar. Spółdzielnia płaci mi od nadgodzin."},
            new[]{"Wierciłem pod półkę. Sąsiad z dołu zaczął pukać.",
                  "Przeszkadzał mu hałas?","Nie żyje od marca. Teraz pukam pierwszy. Tak mnie wychowali."}
        };
        private static readonly string[] WitnessAssets={"Sprzedawczyni","Dozorca","Sasiad"};
        private static readonly float[] WitnessHeights={1.69f,1.72f,1.77f};
        private static readonly string[] WitnessIds={"estate-shop","estate-watch","estate-neighbor"};
        private static readonly string[] WitnessNames={"PANI BUŁECZKA","WIESIEK","SĄSIAD Z GÓRY"};
        private static readonly string[] WitnessTitles={"KASA / MINUTA CISZY","MONITORING / ZŁODZIEJ CZASU","PIĘTRO WYŻEJ / SAVOIR-VIVRE"};
        private int _witnessReel;
        private bool TryWitnessShort(string id)
        {
            int index=System.Array.IndexOf(WitnessIds,id);
            if(index<0||_shot!=Interlude.None||_office==null||!_estateActors.TryGetValue(id,out var actor)||actor.root==null)return false;
            int bit=index==0?LoboAdventureRules.FilmShop:index==1?LoboAdventureRules.FilmWatch:LoboAdventureRules.FilmNeighbor;
            if(!LoboAdventureRules.CanMarkCharacterFilm(_adventureProgress,bit)||!BuildEstateConversationStage(WitnessAssets[index],id,WitnessNames[index],WitnessHeights[index],index))return false;
            if(!LoboAdventureRules.TryMarkCharacterFilm(_adventureProgress,bit)){ClearHomeStage();return false;}
            _witnessReel=index;StartInterlude(Interlude.Witness,_conversationFilmActor);
            return true;
        }

        // A self-contained exchange: the question, the anecdote, and the actual lead.
        private static readonly string[] BombelFilmLines={
            "Bombel, Piotr miał tylko kupić bułki. Minęły dwie godziny. Widziałeś go?",
            "Widziałem. Piotr mi mówi: Bombel, potrzymaj mi miejsce w kolejce, tylko na chwilę.",
            "I trzymałeś? Dwie godziny?",
            "Dwie godziny. Teraz mam pierwszeństwo do sanatorium i cudzy pogrzeb w czwartek.",
            "Dobra, a gdzie poszedł po tym wszystkim?",
            "Skręcił do Michała, do garażu za rogiem. Ja zostałem z numerkiem. Chyba dopiszę go do testamentu."
        };
        private static readonly string[] BombelFilmSpeakers={"JOANNA","BOMBEL","JOANNA","BOMBEL","JOANNA","BOMBEL"};
        private static readonly string[] CinemaFilmLines={
            "Premiera: Ostatni na Księżyce. Tramwaj opóźniony z przyczyn kosmicznych.",
            "Proszę trzymać się poręczy. Następny przystanek: ciemna strona Księżyca.",
            "Kontrola biletów. Księżyc jest już poza granicami Wrocławia."
        };
        private static readonly float[][] WitnessFilmTimes={new[]{0f,4.5f,5.85f,10.2f},new[]{0f,4.15f,6.55f,10.85f},new[]{0f,4f,5.9f,10.15f}};
        private static readonly float[] BombelFilmTimes={0f,5.5f,11.15f,13.45f,19f,22.05f,29.05f};
        private static readonly string[] CinemaEndingLines={
            "Piotr chciał odzyskać dwie godziny. Kasjerka spytała, czy ma drobniej.",
            "Kluska zjadła wezwanie. Pierwsze odwołanie ustne, które urząd przyjął bez koperty."
        };
        private static readonly float[] CinemaFilmTimes={0f,4.95f,10.45f,15.2f,21.5f};
        private static readonly float[] GarageFilmTimes={0f,5.9f,10.5f,15.9f,20.5f,25.1f,31.7f,35.9f,41.9f};

        private string FilmTitle(Interlude kind)
        {
            switch(kind){
                case Interlude.Witness:return WitnessTitles[_witnessReel];
                case Interlude.GarageFlashback:return "GARAŻ MICHAŁA / 18:57";
                case Interlude.BombelBriefing:return "BULWAR IKARA / ŚWIADEK 05";
                case Interlude.Deposit:return "BUTELKOMAT  /  SKARB PAŃSTWA";
                case Interlude.NightBus:return "000  /  KURS WIDMO";
                case Interlude.RanchPayroll:return "MINISTERSTWO SIANA  /  LISTA PŁAC";
                case Interlude.Shelter13:return "KRYPTA 13  /  TAJNE POSIEDZENIE";
                case Interlude.KryptaScene:return _kryptaFilmKind==0?"KRYPTA 13 / WEZWANIE":"KRYPTA 13 / CENTRALA";
                case Interlude.Ranch:return "RANCZO RAFAŁA / PIECZĘĆ NARODU";
                case Interlude.Cinema:return "KINO POD BLOKIEM / PREMIERA";
                case Interlude.Whistler:return "KLUSKA / SEN FILOZOFICZNY";
                case Interlude.Reunion:return "URZĄD RZECZY ZAGINIONYCH / NUMER 217";
                case Interlude.HomeMemory:return "19:15 / WCZEŚNIEJ W DOMU";
                case Interlude.HomeFinale:return "23:17 / POWRÓT DO DOMU";
                default:return "LOBO / PRZERYWNIK";
            }
        }

        private float FilmLength()
        {
            switch(_shot){
                case Interlude.GarageFlashback:return GarageFilmTimes[GarageFilmTimes.Length-1];
                case Interlude.Witness:return WitnessFilmTimes[_witnessReel][3];
                case Interlude.BombelBriefing:return BombelFilmTimes[BombelFilmTimes.Length-1];
                case Interlude.Deposit:return DepositTimes[DepositTimes.Length-1];
                case Interlude.NightBus:return Line000Times[Line000Times.Length-1];
                case Interlude.RanchPayroll:return PayrollTimes[PayrollTimes.Length-1];
                case Interlude.Shelter13:return ShelterTimes[ShelterTimes.Length-1];
                case Interlude.KryptaScene:return KryptaSceneTimes[KryptaSceneTimes.Length-1];
                case Interlude.Ranch:return RanchFilmTimes[RanchFilmTimes.Length-1];
                case Interlude.Cinema:return CinemaFilmTimes[CinemaFilmTimes.Length-1];
                case Interlude.Whistler:return WhistlerFilmTimes[WhistlerFilmTimes.Length-1];
                case Interlude.Reunion:return ReunionFilmTimes[ReunionFilmTimes.Length-1];
                case Interlude.HomeMemory:
                case Interlude.HomeFinale:return Mathf.Max(1f,_homeBeatTimes[_homeBeatCount]);
                default:return 1f;
            }
        }


        // Cutscenes use a controlled quality/colour preset, but restore the exact
        // live Adventure settings afterwards. This is intentionally Built-in RP only.
        private void BeginCinematicPresentation(Interlude kind)
        {
            if(_filmPresentationActive)return;
            _filmPresentationActive=true;
            _filmOldAmbientMode=RenderSettings.ambientMode;
            _filmOldAmbient=RenderSettings.ambientLight;
            _filmOldAmbientSky=RenderSettings.ambientSkyColor;
            _filmOldAmbientEquator=RenderSettings.ambientEquatorColor;
            _filmOldAmbientGround=RenderSettings.ambientGroundColor;
            _filmOldFog=RenderSettings.fog;
            _filmOldFogMode=RenderSettings.fogMode;
            _filmOldFogColor=RenderSettings.fogColor;
            _filmOldFogDensity=RenderSettings.fogDensity;
            _filmOldAA=QualitySettings.antiAliasing;
            _filmOldShadowQuality=QualitySettings.shadows;
            _filmOldShadowResolution=QualitySettings.shadowResolution;
            _filmOldShadowDistance=QualitySettings.shadowDistance;
            _filmOldCascades=QualitySettings.shadowCascades;
            _filmOldAnisotropic=QualitySettings.anisotropicFiltering;
            if(_office!=null)_filmOldCameraAA=_office.allowMSAA;
            if(_keyLight!=null){
                _filmOldKeyColor=_keyLight.color;
                _filmOldKeyRotation=_keyLight.transform.rotation;
                _filmOldKeyIntensity=_keyLight.intensity;
                _filmOldKeyStrength=_keyLight.shadowStrength;
                _filmOldKeyBias=_keyLight.shadowBias;
                _filmOldKeyNormalBias=_keyLight.shadowNormalBias;
                _filmOldKeyShadows=_keyLight.shadows;
            }

            int rank=ResolutionRank(_estateResolution);
            bool compact=IsCompactDevice;
            if(rank>0){
                QualitySettings.antiAliasing=compact?2:rank>=2?4:Mathf.Max(2,_filmOldAA);
                QualitySettings.shadows=rank>=2&&!compact?ShadowQuality.All:_filmOldShadowQuality;
                QualitySettings.shadowResolution=rank>=3&&!compact?ShadowResolution.VeryHigh:rank>=2?ShadowResolution.High:_filmOldShadowResolution;
                QualitySettings.shadowDistance=Mathf.Max(_filmOldShadowDistance,compact?20f:rank>=2?38f:26f);
                QualitySettings.shadowCascades=rank>=2&&!compact?2:_filmOldCascades;
                QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
                if(_office!=null)_office.allowMSAA=true;
            }

            bool interior=kind==Interlude.GarageFlashback||kind==Interlude.HomeMemory||
                kind==Interlude.HomeFinale||kind==Interlude.Reunion||kind==Interlude.KryptaScene||kind==Interlude.Shelter13;
            bool dream=kind==Interlude.Whistler;
            bool isolatedSet=kind==Interlude.Witness||kind==Interlude.BombelBriefing||kind==Interlude.GarageFlashback||kind==Interlude.HomeMemory||kind==Interlude.HomeFinale||kind==Interlude.KryptaScene||kind==Interlude.Shelter13;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            if(interior){
                RenderSettings.ambientSkyColor=isolatedSet?new Color(.31f,.35f,.42f):new Color(.40f,.46f,.55f);
                RenderSettings.ambientEquatorColor=isolatedSet?new Color(.33f,.30f,.27f):new Color(.43f,.39f,.35f);
                RenderSettings.ambientGroundColor=new Color(.17f,.145f,.12f);
                RenderSettings.ambientLight=new Color(.35f,.33f,.30f);
            }else if(dream){
                RenderSettings.ambientSkyColor=new Color(.42f,.39f,.64f);
                RenderSettings.ambientEquatorColor=new Color(.34f,.39f,.48f);
                RenderSettings.ambientGroundColor=new Color(.15f,.12f,.22f);
                RenderSettings.ambientLight=new Color(.32f,.32f,.46f);
            }else{
                RenderSettings.ambientSkyColor=new Color(.39f,.50f,.70f);
                RenderSettings.ambientEquatorColor=new Color(.36f,.405f,.47f);
                RenderSettings.ambientGroundColor=new Color(.16f,.18f,.23f);
                RenderSettings.ambientLight=new Color(.34f,.37f,.44f);
            }
            if(RenderSettings.fog){
                RenderSettings.fogMode=FogMode.Exponential;
                RenderSettings.fogDensity=Mathf.Min(_filmOldFogDensity,.0092f);
                RenderSettings.fogColor=interior?new Color(.16f,.18f,.22f):new Color(.115f,.16f,.24f);
            }
            if(_keyLight!=null){
                Color key=interior?new Color(1f,.83f,.68f):dream?new Color(.79f,.70f,1f):new Color(.76f,.85f,1f);
                _keyLight.color=Color.Lerp(_filmOldKeyColor,key,.42f);
                // The local stage lamps already provide key and fill; avoid double exposure.
                _keyLight.intensity=isolatedSet?Mathf.Clamp(_filmOldKeyIntensity*.54f,.30f,.62f):Mathf.Clamp(_filmOldKeyIntensity*.84f,.58f,.98f);
                _keyLight.shadowStrength=rank>=2?.74f:_filmOldKeyStrength;
                _keyLight.shadowNormalBias=Mathf.Min(_filmOldKeyNormalBias,.14f);
                if(rank>0)_keyLight.shadows=rank>=2&&!compact?LightShadows.Soft:_filmOldKeyShadows;
            }
        }

        private void EndCinematicPresentation()
        {
            if(!_filmPresentationActive)return;
            _filmPresentationActive=false;
            RenderSettings.ambientMode=_filmOldAmbientMode;
            RenderSettings.ambientLight=_filmOldAmbient;
            RenderSettings.ambientSkyColor=_filmOldAmbientSky;
            RenderSettings.ambientEquatorColor=_filmOldAmbientEquator;
            RenderSettings.ambientGroundColor=_filmOldAmbientGround;
            RenderSettings.fog=_filmOldFog;
            RenderSettings.fogMode=_filmOldFogMode;
            RenderSettings.fogColor=_filmOldFogColor;
            RenderSettings.fogDensity=_filmOldFogDensity;
            QualitySettings.antiAliasing=_filmOldAA;
            QualitySettings.shadows=_filmOldShadowQuality;
            QualitySettings.shadowResolution=_filmOldShadowResolution;
            QualitySettings.shadowDistance=_filmOldShadowDistance;
            QualitySettings.shadowCascades=_filmOldCascades;
            QualitySettings.anisotropicFiltering=_filmOldAnisotropic;
            if(_office!=null)_office.allowMSAA=_filmOldCameraAA;
            if(_keyLight!=null){
                _keyLight.color=_filmOldKeyColor;
                _keyLight.transform.rotation=_filmOldKeyRotation;
                _keyLight.intensity=_filmOldKeyIntensity;
                _keyLight.shadowStrength=_filmOldKeyStrength;
                _keyLight.shadowBias=_filmOldKeyBias;
                _keyLight.shadowNormalBias=_filmOldKeyNormalBias;
                _keyLight.shadows=_filmOldKeyShadows;
            }
        }

        private Color CinematicGrade(Interlude kind)
        {
            if(kind==Interlude.Whistler)return new Color(.22f,.13f,.34f,.055f);
            if(kind==Interlude.GarageFlashback||kind==Interlude.HomeMemory||kind==Interlude.HomeFinale)
                return new Color(.34f,.20f,.105f,.040f);
            if(kind==Interlude.Cinema)return new Color(.12f,.20f,.38f,.050f);
            if(kind==Interlude.Reunion)return new Color(.20f,.22f,.24f,.035f);
            return new Color(.10f,.17f,.28f,.040f);
        }

        private void AddCinematicChrome(Interlude kind)
        {
            if(_wash==null)return;
            _wash.style.position=Position.Relative;
            _wash.style.overflow=Overflow.Hidden;
            _filmColorGrade=new VisualElement{pickingMode=PickingMode.Ignore};
            _filmColorGrade.style.position=Position.Absolute;
            _filmColorGrade.style.left=_filmColorGrade.style.right=0;
            _filmColorGrade.style.top=_filmColorGrade.style.bottom=0;
            _filmColorGrade.style.backgroundColor=CinematicGrade(kind);
            _wash.Add(_filmColorGrade);

            float bar=IsCompactDevice?5.8f:5.2f;
            _filmLetterboxTop=new VisualElement{pickingMode=PickingMode.Ignore};
            _filmLetterboxTop.style.position=Position.Absolute;
            _filmLetterboxTop.style.left=_filmLetterboxTop.style.right=0;
            _filmLetterboxTop.style.top=0;
            _filmLetterboxTop.style.height=Length.Percent(bar);
            _filmLetterboxTop.style.backgroundColor=new Color(.006f,.010f,.018f,.94f);
            _filmLetterboxTop.style.borderBottomWidth=1;
            _filmLetterboxTop.style.borderBottomColor=new Color(.66f,.43f,.22f,.58f);
            _wash.Add(_filmLetterboxTop);

            _filmLetterboxBottom=new VisualElement{pickingMode=PickingMode.Ignore};
            _filmLetterboxBottom.style.position=Position.Absolute;
            _filmLetterboxBottom.style.left=_filmLetterboxBottom.style.right=0;
            _filmLetterboxBottom.style.bottom=0;
            _filmLetterboxBottom.style.height=Length.Percent(bar);
            _filmLetterboxBottom.style.backgroundColor=new Color(.006f,.010f,.018f,.94f);
            _filmLetterboxBottom.style.borderTopWidth=1;
            _filmLetterboxBottom.style.borderTopColor=new Color(.66f,.43f,.22f,.58f);
            _wash.Add(_filmLetterboxBottom);
        }

        // Every story beat is a deliberate camera cut. Blend from the last rendered
        // camera pose so dialogue never snaps between two independently composed shots.
        private void BlendInterludeCamera()
        {
            if(_office==null)return;
            int beat=Mathf.Max(0,_spoken);
            // Inserts can start in the middle of a line.
            if(_shot==Interlude.GarageFlashback)
                beat=beat*2+((beat==0&&_filmTime>3.1f||beat==1&&_filmTime>7.45f||beat==7&&_filmTime>38.7f)?1:0);
            Vector3 targetPosition=_office.transform.position;
            Quaternion targetRotation=_office.transform.rotation;
            float targetLens=_office.fieldOfView;
            // Recompose around the unobscured picture, including wrapped subtitles.
            if(_shot!=Interlude.HomeMemory&&_wash!=null&&NH>0){
                Rect frame=_wash.worldBound;
                if(frame.height>1&&frame.height<=NH){
                    float shift=Mathf.Clamp(.5f-frame.center.y/NH,-.18f,.18f);
                    // UI Toolkit can reflow the captions one frame after a cut.
                    // Ramp compensation instead of snapping when a second line appears.
                    float k=_filmCameraBeat<0||_motionReduced?1f:1-Mathf.Exp(-11*Mathf.Min(.08f,Time.unscaledDeltaTime));
                    _filmSafeShift=Mathf.Lerp(_filmSafeShift,shift,k);
                    _filmSafeZoom=Mathf.Lerp(_filmCameraBeat<0?1:Mathf.Max(1,_filmSafeZoom),Mathf.Clamp(.78f*NH/frame.height,1,1.35f),k);
                    float half=Mathf.Min(Mathf.Tan(44.5f*Mathf.Deg2Rad),Mathf.Tan(targetLens*.5f*Mathf.Deg2Rad)*_filmSafeZoom);
                    targetLens=2*Mathf.Atan(half)*Mathf.Rad2Deg;
                    targetRotation*=Quaternion.Euler(Mathf.Atan(2*_filmSafeShift*half)*Mathf.Rad2Deg,0,0);
                }
            }
            else if(_filmCameraBeat<0){_filmSafeShift=0;_filmSafeZoom=1;}
            float duration=_motionReduced ? .22f : (IsCompactDevice ? .43f : .68f);
            if(beat!=_filmCameraBeat){
                // First shot may be in an entirely separate film set. Cut to the authored
                // pose instead of interpolating the gameplay camera through the estate.
                bool firstShot=_filmCameraBeat<0;
                _filmCameraFromPosition=_filmCameraLastPosition;
                _filmCameraFromRotation=_filmCameraLastRotation;
                _filmCameraFromLens=_filmCameraLastLens;
                _filmCameraBlendStart=Time.unscaledTime-(firstShot?duration:0f);
                if(!firstShot&&_shot!=Interlude.HomeMemory&&
                   (_motionReduced||Vector3.Distance(targetPosition,_filmCameraFromPosition)>2.7f||
                    Quaternion.Angle(targetRotation,_filmCameraFromRotation)>66f))
                    _filmCameraBlendStart-=duration;
                _filmCameraBeat=beat;
            }
            float alpha=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-_filmCameraBlendStart)/duration));
            Vector3 path=targetPosition-_filmCameraFromPosition;
            float distance=path.magnitude;
            if(alpha<1f&&distance>.12f){
                // Test the whole route, not only the current interpolation step. If it
                // crosses solid scenery, cut to the independently framed destination;
                // never park the lens against a wall for the entire dialogue beat.
                int hits=Physics.SphereCastNonAlloc(_filmCameraFromPosition,.12f,path.normalized,_filmCameraHits,
                    distance,~0,QueryTriggerInteraction.Ignore);
                bool obstructed=hits>=_filmCameraHits.Length;
                for(int i=0;i<hits&&!obstructed;i++){
                    var collider=_filmCameraHits[i].collider;
                    if(collider==null)continue;
                    // Crossing either actor also calls for a cut.
                    obstructed=true;
                }
                if(obstructed){
                    alpha=1f;
                    _filmCameraBlendStart=Time.unscaledTime-duration;
                }
            }
            _office.transform.SetPositionAndRotation(Vector3.Lerp(_filmCameraFromPosition,targetPosition,alpha),
                Quaternion.Slerp(_filmCameraFromRotation,targetRotation,alpha));
            _office.fieldOfView=Mathf.Lerp(_filmCameraFromLens,targetLens,alpha);
            _filmCameraLastPosition=_office.transform.position;
            _filmCameraLastRotation=_office.transform.rotation;
            _filmCameraLastLens=_office.fieldOfView;
        }

        private readonly Collider[] _filmLensOverlap=new Collider[20];
        private readonly RaycastHit[] _filmOrbitHits=new RaycastHit[24];
        private static readonly float[] FilmOrbitAngles={0f,-25f,25f,-52f,52f};
        private Vector3 FilmSafeEye(Vector3 look,Vector3 desiredRay,float desiredDistance,Transform subject)
        {
            // Live scenes must choose a useful free viewing angle, rather than
            // pushing the lens into a nearby character or wall on a blocked ray.
            Vector3 best=look+desiredRay*.45f;float bestScore=float.NegativeInfinity;
            foreach(float angle in FilmOrbitAngles){
                Vector3 ray=(Quaternion.Euler(0,angle,0)*desiredRay).normalized;
                float distance=desiredDistance;
                int hits=Physics.SphereCastNonAlloc(look,.13f,ray,_filmOrbitHits,distance,~0,QueryTriggerInteraction.Ignore);
                if(hits>=_filmOrbitHits.Length)continue;
                for(int i=0;i<hits;i++){
                    var hit=_filmOrbitHits[i];var col=hit.collider;if(col==null)continue;
                    if(subject!=null&&col.transform.IsChildOf(subject))continue;
                    if(_adventurePlayer!=null&&col.transform.IsChildOf(_adventurePlayer.transform))continue;
                    distance=Mathf.Min(distance,Mathf.Max(.08f,hit.distance-.12f));
                }
                if(distance<.38f)continue;
                Vector3 eye=look+ray*distance;
                int overlap=Physics.OverlapSphereNonAlloc(eye,.13f,_filmLensOverlap,~0,QueryTriggerInteraction.Ignore);
                if(overlap!=0)continue; // including the actor/player: no lens inside a body
                float score=distance-Mathf.Abs(angle)*.009f;
                if(score>bestScore){bestScore=score;best=eye;}
                if(angle==0&&distance>=desiredDistance-.02f)break;
            }
            // If all candidate views are obstructed, keep the last known free view
            // for this live shot, not a position inside a collider.
            if(float.IsNegativeInfinity(bestScore)&&_filmCameraBeat>=0&&
                Physics.OverlapSphereNonAlloc(_filmCameraLastPosition,.13f,_filmLensOverlap,~0,QueryTriggerInteraction.Ignore)==0)
                return _filmCameraLastPosition;
            return best;
        }

        private float FilmLens(float vertical,float minimumHorizontal)
        {
            float aspect=Mathf.Max(.36f,NW/Mathf.Max(1f,NH));
            float fitted=2f*Mathf.Atan(Mathf.Tan(minimumHorizontal*.5f*Mathf.Deg2Rad)/aspect)*Mathf.Rad2Deg;
            return Mathf.Clamp(Mathf.Max(vertical,fitted),35,89);
        }

        private void TickReunionFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat+1<Reunion.Length&&_filmTime>=ReunionFilmTimes[beat+1])beat++;
            var facing=_adventurePlayer.transform.position-_subject.position;facing.y=0;
            if(facing.sqrMagnitude>.001f)_subject.rotation=Quaternion.Slerp(_subject.rotation,Quaternion.LookRotation(facing),1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            if(beat!=_spoken){
                _spoken=beat;bool asia=beat==0||beat==2||beat==4;
                _speaker.text=asia?"JOANNA":"PIOTR";
                _subtitle.text=AdventureCopy(Reunion[beat]);NightVoice(Reunion[beat],true);
                float duration=(ReunionFilmTimes[beat+1]-ReunionFilmTimes[beat])/Mathf.Max(.75f,_settings.speechRate);
                Transform focus=beat==4&&_adventureKluska!=null?_adventureKluska.transform:_subject;
                if(asia){
                    SetFilmSpeaker(_joannaMotion,duration);_joannaMotion?.Acknowledge();
                    _joannaMotion?.FilmLookAt(focus,.62f,Vector3.up*(focus==_subject?1.64f:.38f));
                }
                else if(_estateActors.TryGetValue("office-piotr",out var piotr)){
                    SetFilmSpeaker(piotr.motion,duration);piotr.motion?.Acknowledge();
                    piotr.motion?.FilmLookAt(_adventurePlayer.transform,.60f,Vector3.up*1.52f);
                }
                _kluskaMotion?.FilmLookAt(asia?_subject:_adventurePlayer.transform,.36f,Vector3.up*.90f);
                if(beat==2||beat==4)_kluskaMotion?.OneShot("wag-tail",1.4f);
                if(beat==3)_audio?.PlayPaperFlip();
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameReunionFilm()
        {
            if(_office==null||_subject==null||_adventurePlayer==null)return;
            int beat=Mathf.Clamp(_spoken,0,Reunion.Length-1);
            Vector3 asia=_adventurePlayer.transform.position,piotr=_subject.position;
            Vector3 axis=piotr-asia;axis.y=0;if(axis.sqrMagnitude<.01f)axis=_subject.forward;
            axis.Normalize();
            Vector3 side=Vector3.Cross(Vector3.up,axis).normalized;
            Vector3 look,ray;float dist,lens,horizontal;
            bool wide=beat==0||beat==5;
            if(wide){
                look=(asia+piotr)*.5f+Vector3.up*1.08f;
                ray=-axis*.72f+side*.52f+Vector3.up*.21f;dist=3.55f;lens=52;horizontal=40;
            }else if(beat==3&&_finaleDossier!=null){
                look=_finaleDossier.position+Vector3.up*.05f;
                ray=-axis*.88f+side*.25f+Vector3.up*.48f;dist=1.35f;lens=42;horizontal=31;
            }else if(beat==4&&_adventureKluska!=null){
                look=Vector3.Lerp(asia,_adventureKluska.transform.position,.60f)+Vector3.up*.67f;
                ray=-axis*.65f+side*.60f+Vector3.up*.18f;dist=2.1f;lens=48;horizontal=36;
            }else{
                bool reverse=beat==2;look=(reverse?asia:piotr)+Vector3.up*(reverse?1.32f:1.43f);
                ray=(reverse?axis:-axis)*.8f+side*(reverse?-.47f:.47f)+Vector3.up*.12f;dist=2.15f;lens=43;horizontal=34;
            }
            float t=_motionReduced?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(ReunionFilmTimes[beat],ReunionFilmTimes[beat+1],_filmTime));
            ray=Quaternion.Euler(0,t*4f,0)*ray.normalized;
            Vector3 eye=FilmSafeEye(look,ray,dist,_subject);
            _office.fieldOfView=FilmLens(lens,horizontal);_office.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye,Vector3.up));
        }

        private void ApplyFilmFade(float duration)
        {
            if(_wash==null)return;
            float fade=_motionReduced?0:Mathf.Max(Mathf.Clamp01(1-_filmTime/.48f),Mathf.Clamp01(1-(duration-_filmTime)/.52f));
            _wash.style.backgroundColor=new Color(.014f,.019f,.028f,fade*.72f);
        }

        private bool TryStartCharacterFilm(string id)
        {
            if(!_adventureActive||_shot!=Interlude.None||_office==null||_adventureProgress==null)return false;
            int bit=id=="estate-michal"?LoboAdventureRules.FilmMotor:id=="estate-bombel"?LoboAdventureRules.FilmBombel:0;
            if(!LoboAdventureRules.CanMarkCharacterFilm(_adventureProgress,bit)||!_estateActors.TryGetValue(id,out var actor)||actor.root==null)return false;
            bool garage=bit==LoboAdventureRules.FilmMotor;
            if(garage?!BuildGarageFilmStage():!BuildBombelFilmStage())return false;
            if(!LoboAdventureRules.TryMarkCharacterFilm(_adventureProgress,bit)){ClearHomeStage();return false;}
            StartInterlude(garage?Interlude.GarageFlashback:Interlude.BombelBriefing,garage?_garageFilmMichal:_conversationFilmActor);
            SaveAdventureProgress();return true;
        }

        private void CompleteCharacterFilm(Interlude ended)
        {
            bool garage=ended==Interlude.GarageFlashback;
            ClearHomeStage();
            _garageRadioLamp=null;
            SaveAdventureProgress();
            // The very same normal dialogue opens after finishing OR skipping.
            // No clue is granted merely by watching the film.
            TryNeighborhoodInteraction(garage?"estate-michal":"estate-bombel");
        }

        // Recreate a quiet corner of the estate on the existing isolated film set.
        // No real NPC, player position, quest trigger, or floating label enters the shot.
        private bool BuildBombelFilmStage()=>BuildEstateConversationStage("Bombel","estate-bombel","Bombel",1.79f,-1);
        private bool BuildEstateConversationStage(string asset,string id,string name,float height,int variant)
        {
            _conversationFilmHeight=height;
            var witness=LoadAdventureCharacter(asset);var asia=LoadAdventureCharacter("Joanna");var dog=LoadAdventureCharacter("Kluska");
            if(witness==null||asia==null||dog==null||_adventureRoot==null)return false;
            ClearHomeStage();
            _homeStage=new GameObject("LOBO / plan rozmowy – "+name);
            _homeStage.transform.SetParent(_adventureRoot.transform,false);
            _homeStage.transform.localPosition=new Vector3(0,0,180);
            var concrete=new Color(.32f,.34f,.36f);var plaster=new Color(.46f,.43f,.38f);
            var brick=new Color(.37f,.22f,.17f);var wood=new Color(.39f,.25f,.16f);
            var steel=new Color(.12f,.18f,.20f);var glass=new Color(.10f,.20f,.30f);
            var amber=new Color(.91f,.66f,.32f);var cream=new Color(.79f,.76f,.65f);
            HomePart("Dziedziniec / posadzka",new Vector3(0,-.08f,-.5f),new Vector3(11,.16f,10),concrete);
            HomePart("Ściana / tynk",new Vector3(0,2.7f,2.75f),new Vector3(11,5.4f,.20f),plaster);
            HomePart("Ściana / cokół",new Vector3(0,.35f,2.61f),new Vector3(11,.70f,.12f),brick);
            for(int j=0;j<4;j++)HomePart("Elewacja / dylatacja",new Vector3(0,.75f+j*1.14f,2.63f),new Vector3(11,.025f,.035f),steel);
            for(int j=0;j<3;j++){
                float x=-3.45f+j*3.45f;
                HomePart("Okno / rama",new Vector3(x,3.54f,2.59f),new Vector3(1.38f,1.35f,.13f),cream);
                var pane=HomePart("Okno / szyba",new Vector3(x,3.54f,2.50f),new Vector3(1.24f,1.21f,.035f),j==1?amber:glass);
                if(j==1)pane.GetComponent<Renderer>().sharedMaterial=FilmPractical(amber);
                HomePart("Okno / szpros",new Vector3(x,3.54f,2.47f),new Vector3(.055f,1.21f,.06f),steel);
                HomePart("Parapet / beton",new Vector3(x,2.90f,2.47f),new Vector3(1.50f,.085f,.30f),concrete);
            }
            HomePart("Klatka / skrzydło stalowe",new Vector3(-3.15f,1.08f,2.59f),new Vector3(1.25f,2.16f,.12f),steel);
            HomePart("Klatka / szyba",new Vector3(-3.15f,1.45f,2.50f),new Vector3(.90f,.67f,.045f),glass);
            HomePart("Klatka / uchwyt",new Vector3(-2.70f,.95f,2.43f),new Vector3(.06f,.26f,.08f),cream);
            HomePart("Klatka / lampka",new Vector3(-3.15f,2.44f,2.48f),new Vector3(.31f,.13f,.19f),amber);
            // Reuse the estate meshes, not a second low-detail copy of each prop.
            var benchPrefab=LoadAdventureCharacter("ParkBench");
            if(benchPrefab!=null){
                var bench=SpawnAdventureModel(benchPrefab,_homeStage.transform,"Film / ławka",.85f);
                bench.transform.localPosition=new Vector3(.70f,0,1.9f);bench.transform.localRotation=Quaternion.Euler(0,180,0);
            }else{
                HomePart("Ławka / blat",new Vector3(.70f,.49f,1.84f),new Vector3(2.2f,.10f,.46f),wood);
                for(int j=0;j<3;j++)HomePart("Ławka / drewniana listwa",new Vector3(.70f,.77f+j*.14f,2.04f),new Vector3(2.2f,.11f,.07f),wood);
                for(int side=-1;side<=1;side+=2){
                    HomePart("Ławka / noga stalowa",new Vector3(.70f+side*.86f,.24f,1.84f),new Vector3(.085f,.48f,.36f),steel);
                    HomePart("Ławka / oparcie stalowe",new Vector3(.70f+side*.86f,.76f,2.04f),new Vector3(.07f,.70f,.075f),steel);
                }
            }
            var lampPrefab=LoadAdventureCharacter("Lamp");
            if(lampPrefab!=null){
                var lamp=SpawnAdventureModel(lampPrefab,_homeStage.transform,"Film / latarnia",3.20f);
                lamp.transform.localPosition=new Vector3(3.1f,0,1.70f);lamp.transform.localRotation=Quaternion.Euler(0,180,0);
            }else{
                HomePart("Latarnia / słup stalowy",new Vector3(3.1f,1.6f,1.70f),new Vector3(.08f,1.6f,.08f),steel,PrimitiveType.Cylinder);
                HomePart("Latarnia / klosz",new Vector3(3.1f,3.19f,1.70f),new Vector3(.27f,.10f,.27f),amber,PrimitiveType.Cylinder);
            }
            if(variant==0){
                HomePart("Piekarnia / szyld",new Vector3(1.35f,2.38f,2.45f),new Vector3(2.4f,.42f,.11f),new Color(.47f,.20f,.12f));
                HomePart("Piekarnia / witryna",new Vector3(1.35f,1.35f,2.48f),new Vector3(2.40f,.87f,.11f),glass);
                HomePart("Piekarnia / półka",new Vector3(1.35f,.86f,2.36f),new Vector3(2.45f,.08f,.27f),wood);
                for(int j=0;j<5;j++)HomePart("Piekarnia / pieczywo",new Vector3(.50f+j*.42f,.99f,2.27f),new Vector3(.31f,.16f,.16f),new Color(.73f,.47f,.22f),PrimitiveType.Sphere);
                HomeCaption("PIEKARNIA",new Vector3(1.35f,2.39f,2.37f),.018f,cream);
            }else if(variant==1){
                HomePart("Monitoring / tablica",new Vector3(1.55f,1.85f,2.47f),new Vector3(1.50f,.85f,.08f),steel);
                for(int j=0;j<4;j++)HomePart("Monitoring / ekran",new Vector3(1.21f+(j%2)*.68f,1.67f+(j/2)*.36f,2.40f),new Vector3(.59f,.27f,.04f),j==2?amber:glass);
                HomeCaption("MONITORING",new Vector3(1.55f,2.38f,2.37f),.018f,cream);
            }else if(variant==2){
                HomePart("Klatka / skrzydło stalowe",new Vector3(1.50f,1.20f,2.43f),new Vector3(1.20f,2.4f,.09f),steel);
                HomePart("Klatka / wizjer",new Vector3(1.50f,1.53f,2.37f),new Vector3(.10f,.10f,.035f),amber,PrimitiveType.Sphere);
                HomePart("Klatka / domofon",new Vector3(2.29f,1.40f,2.43f),new Vector3(.27f,.45f,.055f),concrete);
                for(int j=0;j<5;j++)HomePart("Klatka / przycisk",new Vector3(2.29f,1.23f+j*.073f,2.38f),new Vector3(.13f,.043f,.025f),steel);
                HomeCaption("KLATKA 4",new Vector3(1.50f,2.58f,2.37f),.018f,cream);
            }
            HomeLamp("Ławka / miękkie ciepłe światło",new Vector3(1.60f,2.4f,-1.7f),new Color(1f,.86f,.72f),1.02f,5.6f);
            HomeLamp("Ławka / chłodne wypełnienie",new Vector3(-2.10f,2.15f,-1.4f),new Color(.66f,.79f,1f),.68f,5.1f);
            HomeLamp("Ławka / latarnia",new Vector3(3.10f,3.0f,1.70f),new Color(1f,.73f,.47f),.54f,5.2f);
            _conversationFilmActor=SpawnAdventureModel(witness,_homeStage.transform,"Film / "+name,height).transform;
            _conversationFilmAsia=SpawnAdventureModel(asia,_homeStage.transform,"Film / Joanna",1.68f).transform;
            _conversationFilmDog=SpawnAdventureModel(dog,_homeStage.transform,"Film / Kluska",.53f).transform;
            _conversationFilmActor.localPosition=new Vector3(.90f,0,.32f);_conversationFilmActor.localRotation=Quaternion.Euler(0,-132,0);
            _conversationFilmAsia.localPosition=new Vector3(-.90f,0,.25f);_conversationFilmAsia.localRotation=Quaternion.Euler(0,132,0);
            _conversationFilmDog.localPosition=new Vector3(-.60f,0,-.68f);_conversationFilmDog.localRotation=Quaternion.Euler(0,26,0);
            _conversationActorMotion=AdventureModelMotion.Attach(_conversationFilmActor.gameObject,"AdventureCC0/"+asset,height);
            _conversationAsiaMotion=AdventureModelMotion.Attach(_conversationFilmAsia.gameObject,"AdventureCC0/Joanna",1.68f);
            _conversationDogMotion=AdventureModelMotion.Attach(_conversationFilmDog.gameObject,"AdventureCC0/Kluska",.53f);
            ApplyResidentWardrobe(_conversationFilmActor.gameObject,id);
            _conversationActorMotion?.Locomotion("idle");_conversationAsiaMotion?.Locomotion("idle");_conversationDogMotion?.Locomotion("idle");
            return true;
        }

        private void TickBombelFilm()=>TickEstateConversation(BombelFilmLines,BombelFilmSpeakers,BombelFilmTimes);
        private static readonly string[][] WitnessFilmSpeakers={
            new[]{"PANI BUŁECZKA","JOANNA","PANI BUŁECZKA"},new[]{"WIESIEK","JOANNA","WIESIEK"},new[]{"SĄSIAD Z GÓRY","JOANNA","SĄSIAD Z GÓRY"}};
        private void TickWitnessFilm()=>TickEstateConversation(WitnessReels[_witnessReel],WitnessFilmSpeakers[_witnessReel],WitnessFilmTimes[_witnessReel]);
        private void TickEstateConversation(string[] lines,string[] speakers,float[] times)
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat+1<lines.Length&&_filmTime>=times[beat+1])beat++;
            if(beat!=_spoken){
                _spoken=beat;bool asia=speakers[beat]=="JOANNA";
                _speaker.text=speakers[beat];_subtitle.text=AdventureCopy(lines[beat]);
                NightVoice(lines[beat],true);
                float duration=(times[beat+1]-times[beat])/Mathf.Max(.75f,_settings.speechRate);
                SetFilmSpeaker(asia?_conversationAsiaMotion:_conversationActorMotion,duration);
                if(asia)_conversationAsiaMotion?.Acknowledge();else _conversationActorMotion?.Acknowledge();
                // Face-level gaze, not the root at ground height; no broad arm swings across bodies.
                _conversationActorMotion?.FilmLookAt(_conversationFilmAsia,.35f);
                _conversationAsiaMotion?.FilmLookAt(_conversationFilmActor,.35f);
                _conversationDogMotion?.FilmLookAt((asia?_conversationFilmAsia.position:_conversationFilmActor.position)+Vector3.up*.90f,.32f);
                if(beat==3||beat==5)_conversationDogMotion?.OneShot("wag-tail",1.2f);
            }
            _conversationActorMotion?.Locomotion("idle");_conversationAsiaMotion?.Locomotion("idle");_conversationDogMotion?.Locomotion("idle");
            ApplyFilmFade(FilmLength());
        }

        private void FrameBombelFilm()=>FrameEstateConversation(BombelFilmSpeakers,BombelFilmTimes);
        private void FrameWitnessFilm()=>FrameEstateConversation(WitnessFilmSpeakers[_witnessReel],WitnessFilmTimes[_witnessReel]);
        private void FrameEstateConversation(string[] speakers,float[] times)
        {
            if(_office==null||_homeStage==null)return;
            int beat=Mathf.Clamp(_spoken,0,speakers.Length-1);
            // Wide establishing and final shot; matching medium speaker and reaction
            // shots share the same side of the conversational axis. Never orbit live NPCs.
            bool wide=beat==0||beat==speakers.Length-1;
            bool asia=speakers[beat]=="JOANNA";
            // Keep both eyes visible: shoot from the inner side of the conversational axis.
            // Lower the optical centre to leave natural headroom instead of an empty wall.
            Vector3 speaker=asia?_conversationFilmAsia.localPosition:_conversationFilmActor.localPosition;
            Vector3 eye=wide?new Vector3(0,1.47f,-3.85f):speaker+new Vector3(asia?.92f:-.92f,1.56f,-1.82f);
            Vector3 look=wide?new Vector3(0,.84f,.20f):speaker+Vector3.up*(asia?1.05f:_conversationFilmHeight*.63f);
            float drift=_motionReduced?0:FilmEase(times[beat],times[beat+1]);
            eye+=new Vector3(0,0,drift*.07f);
            Vector3 worldEye=_homeStage.transform.TransformPoint(eye),worldLook=_homeStage.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(wide?48:42,wide?40:32);
            _office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }

        private static Transform GarageProp(string name,Transform parent,Vector3 position)
        {
            var source=AdventureModelMotion.FilmPart("GarageSet",name);
            if(source==null)return null;
            var prop=Instantiate(source,parent,false);prop.localPosition=position;return prop;
        }

        private bool BuildGarageFilmStage()
        {
            var michal=LoadAdventureCharacter("Michal");var piotr=LoadAdventureCharacter("Piotr");
            if(michal==null||piotr==null||_adventureRoot==null)return false;
            ClearHomeStage();
            _homeStage=new GameObject("LOBO / garaż – plan filmowy");
            _homeStage.transform.SetParent(_adventureRoot.transform,false);
            _homeStage.transform.localPosition=new Vector3(0,0,180);
            var concrete=new Color(.31f,.34f,.34f);var steel=new Color(.13f,.19f,.22f);
            var rust=new Color(.49f,.23f,.12f);var timber=new Color(.33f,.21f,.13f);
            var cream=new Color(.80f,.76f,.63f);var dark=new Color(.055f,.069f,.08f);
            var glow=new Color(.95f,.61f,.25f);
            HomePart("Warsztat / posadzka",new Vector3(0,-.08f,-.5f),new Vector3(6.5f,.16f,7),concrete);
            HomePart("Warsztat / tylna ściana",new Vector3(0,2.15f,2.4f),new Vector3(6.5f,4.3f,.18f),new Color(.44f,.42f,.36f));
            HomePart("Warsztat / ściana boczna",new Vector3(-3.17f,2.15f,0),new Vector3(.16f,4.3f,4.8f),concrete);
            HomePart("Warsztat / sufit",new Vector3(0,4.25f,0),new Vector3(6.5f,.15f,6f),steel);
            HomePart("Warsztat / brama",new Vector3(2.2f,1.18f,2.30f),new Vector3(1.7f,2.36f,.09f),steel);
            for(int i=0;i<8;i++)HomePart("Brama / lamela",new Vector3(2.2f,.17f+i*.29f,2.24f),new Vector3(1.7f,.035f,.055f),dark);
            HomePart("Stół warsztatowy / blat",new Vector3(-.25f,1.02f,1.77f),new Vector3(3.1f,.12f,.85f),timber);
            for(int i=0;i<3;i++)HomePart("Stół / noga stalowa",new Vector3(-1.65f+i*1.40f,.51f,1.74f),new Vector3(.12f,1.02f,.65f),steel);
            HomePart("Ściana narzędzi",new Vector3(-.65f,1.94f,2.27f),new Vector3(2.65f,.92f,.075f),steel);
            for(int i=0;i<6;i++){
                float x=-1.60f+i*.36f;
                HomePart("Tablica / narzędzie",new Vector3(x,1.94f,2.21f),new Vector3(.065f,.49f-(i%3)*.07f,.05f),i%2==0?cream:rust,PrimitiveType.Cube,new Vector3(0,0,i%2==0?-15:15));
                HomePart("Tablica / uchwyt",new Vector3(x,2.16f,2.19f),new Vector3(.11f,.065f,.06f),dark);
            }
            HomePart("Skrzynka narzędziowa",new Vector3(-1.22f,1.18f,1.65f),new Vector3(.52f,.25f,.37f),rust);
            HomePart("Skrzynka / uchwyt",new Vector3(-1.22f,1.33f,1.65f),new Vector3(.29f,.07f,.055f),steel);
            var set=_homeStage.transform;
            GarageProp("Storage",set,Vector3.zero);
            FilmStageAsset("Art/Office/cabinet","Garaż / szafka warsztatowa z gotowej siatki",new Vector3(2.64f,0,.60f),1.24f,90f);
            GarageProp("Vacuum",set,new Vector3(-.44f,1.08f,1.54f));
            _benchMotor=GarageProp("Motor",set,new Vector3(-.44f,1.55f,1.54f));
            _sok=GarageProp("Kaktus",set,Vector3.zero);
            if(_benchMotor==null||_sok==null){ClearHomeStage();return false;}
            var badge=new GameObject("Kaktus / banderola");badge.transform.SetParent(_sok,false);
            badge.transform.localPosition=new Vector3(0,.075f,-.041f);
            var print=badge.AddComponent<TextMesh>();print.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindAdventureWorldText(print);
            print.text="KAKTUS\n200 ml";print.characterSize=.0028f;print.fontSize=44;print.anchor=TextAnchor.MiddleCenter;
            print.alignment=TextAlignment.Center;print.color=dark;
            _sok.gameObject.SetActive(false);
            // Unit-scale pivot keeps the print, stamp and gripping hand in metres.
            _carbonSlip=new GameObject("Wezwanie").transform;
            _carbonSlip.SetParent(set,false);
            HomePart("Kalka",Vector3.zero,new Vector3(.245f,.147f,.001f),cream,PrimitiveType.Cube,null,_carbonSlip);
            HomePart("Nagłówek",new Vector3(0,.028f,-.0009f),new Vector3(.21f,.0016f,.0004f),rust,PrimitiveType.Cube,null,_carbonSlip);
            void PrintSlip(string text,float x,float y,float size,Color ink,float tilt=0){
                var row=new GameObject("Druk").AddComponent<TextMesh>();
                row.transform.SetParent(_carbonSlip,false);
                row.transform.localPosition=new Vector3(x,y,-.0015f);
                row.transform.localRotation=Quaternion.Euler(0,0,tilt);
                row.font=print.font;BindAdventureWorldText(row);
                row.fontSize=44;row.characterSize=size;row.anchor=TextAnchor.MiddleCenter;
                row.alignment=TextAlignment.Center;row.color=ink;row.text=text;
            }
            PrintSlip("URZĄD RZECZY ZAGINIONYCH",0,.048f,.0026f,dark);
            PrintSlip("WEZWANIE   /   217\nPIOTR    19:10",-.032f,-.006f,.0032f,dark);
            PrintSlip("WPŁYNĘŁO",.064f,-.038f,.003f,rust,-12);
            _carbonSlip.gameObject.SetActive(false);
            HomeCaption("CZĘŚCI DOBRE",new Vector3(-2.51f,1.41f,1.28f),.018f,cream);
            HomeCaption("CZĘŚCI BYŁE",new Vector3(2.4f,1.41f,1.28f),.018f,cream);
            _garageFilmRadio=new GameObject("Radio z przyszłości").transform;_garageFilmRadio.SetParent(_homeStage.transform,false);
            _garageFilmRadio.localPosition=new Vector3(.41f,1.26f,1.94f);
            HomePart("Radio / drewniana obudowa",Vector3.zero,new Vector3(.63f,.36f,.25f),timber,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Radio / skala",new Vector3(-.10f,.072f,-.134f),new Vector3(.32f,.11f,.018f),dark,PrimitiveType.Cube,null,_garageFilmRadio);
            _garageRadioLamp=HomePart("Radio / święcąca skala",new Vector3(-.10f,.072f,-.148f),new Vector3(.28f,.034f,.009f),glow,PrimitiveType.Cube,null,_garageFilmRadio).GetComponent<Renderer>();
            for(int i=0;i<5;i++)HomePart("Radio / głośnik",new Vector3(.14f+i*.026f,-.025f,-.137f),new Vector3(.012f,.18f,.014f),steel,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Radio / pokrętło",new Vector3(-.20f,-.10f,-.145f),new Vector3(.080f,.025f,.080f),cream,PrimitiveType.Cylinder,new Vector3(90,0,0),_garageFilmRadio);
            for(int i=0;i<15;i++)
                HomePart("Podziałka",new Vector3(-.226f+i*.018f,.072f,-.154f),new Vector3(.002f,i%5==0?.028f:.012f,.002f),dark,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Wskazówka",new Vector3(-.074f,.072f,-.156f),new Vector3(.005f,.048f,.002f),rust,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Radio / antena",new Vector3(.25f,.30f,0),new Vector3(.022f,.35f,.022f),cream,PrimitiveType.Cylinder,new Vector3(0,0,-12),_garageFilmRadio);
            HomePart("Półka / puszki",new Vector3(1.70f,1.54f,2.12f),new Vector3(1.25f,.075f,.40f),timber);
            for(int i=0;i<3;i++)HomePart("Puszka oleju",new Vector3(1.35f+i*.35f,1.70f,2.10f),new Vector3(.20f,.22f,.20f),i%2==0?rust:steel,PrimitiveType.Cylinder);
            HomePart("Świetlówka warsztatowa",new Vector3(-.35f,2.62f,.60f),new Vector3(1.5f,.10f,.15f),cream);
            HomeLamp("Garaż / ciepła świetlówka",new Vector3(-.35f,2.42f,.60f),new Color(1f,.90f,.77f),1.42f,6f);
            HomeLamp("Garaż / chłodne wypełnienie",new Vector3(2.1f,2.1f,-1.2f),new Color(.67f,.80f,1f),.75f,5.6f);
            HomeLamp("Garaż / doświetlenie radia",new Vector3(-.15f,1.9f,.85f),new Color(1f,.78f,.55f),.42f,2.8f);
            _garageFilmMichal=SpawnAdventureModel(michal,_homeStage.transform,"Garaż / Michał",1.81f).transform;
            _garageFilmPiotr=SpawnAdventureModel(piotr,_homeStage.transform,"Garaż / Piotr",1.85f).transform;
            _garageFilmMichal.localPosition=new Vector3(-.72f,0,1.05f);_garageFilmMichal.localRotation=Quaternion.Euler(0,110,0);
            _garageFilmPiotr.localPosition=new Vector3(1.13f,0,-1.48f);_garageFilmPiotr.localRotation=Quaternion.Euler(0,-110,0);
            _garageMichalMotion=AdventureModelMotion.Attach(_garageFilmMichal.gameObject,"AdventureCC0/Michal",1.81f,garageStyle:true);
            _garagePiotrMotion=AdventureModelMotion.Attach(_garageFilmPiotr.gameObject,"AdventureCC0/Piotr",1.85f);
            ApplyResidentWardrobe(_garageFilmMichal.gameObject,"estate-michal");
            _garageMichalMotion.FilmGrip(_benchMotor,Vector3.up*.12f,true);
            // The cup is already on the bench when the reveal begins; avoid gripping an invisible prop.
            _garageMichalMotion.Locomotion("idle");
            return true;
        }

        private float FilmEase(float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,_filmTime));
        private static Vector3 FilmLiftAndPlace(Vector3 from,Vector3 to,float progress,float clearance)
        {
            float lift=Mathf.Max(clearance,Mathf.Max(from.y,to.y));
            if(progress<.28f)return Vector3.Lerp(from,new Vector3(from.x,lift,from.z),Mathf.SmoothStep(0,1,progress/.28f));
            if(progress<.76f)return Vector3.Lerp(new Vector3(from.x,lift,from.z),new Vector3(to.x,lift,to.z),Mathf.SmoothStep(0,1,(progress-.28f)/.48f));
            return Vector3.Lerp(new Vector3(to.x,lift,to.z),to,Mathf.SmoothStep(0,1,(progress-.76f)/.24f));
        }

        private void TickGarageFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat+1<GarageFilmLines.Length&&_filmTime>=GarageFilmTimes[beat+1])beat++;
            if(beat!=_spoken){
                _spoken=beat;_speaker.text=GarageSpeakers[beat];
                _subtitle.text=AdventureCopy(GarageFilmLines[beat]);NightVoice(GarageFilmLines[beat],true);
                _garageMichalMotion?.FilmLookAt(beat==5?_garageFilmRadio:beat>=4?_carbonSlip:_benchMotor,.62f);
                _garagePiotrMotion?.FilmLookAt(_garageFilmMichal,.54f,Vector3.up*1.62f);
                var motion=beat==5?null:GarageSpeakers[beat]=="PIOTR"?_garagePiotrMotion:_garageMichalMotion;
                SetFilmSpeaker(motion,(GarageFilmTimes[beat+1]-GarageFilmTimes[beat])/Mathf.Max(.75f,_settings.speechRate));
                if(beat==1){
                    _sok.gameObject.SetActive(true);
                    _garagePiotrMotion?.FilmGrip(_sok,new Vector3(.105f,.105f,-.035f),false);
                    _garagePiotrMotion?.FilmLookAt(_sok,.54f);
                }
                if(beat==2)_garagePiotrMotion?.FilmRelease();
                if(beat==4){
                    _garagePiotrMotion.FilmRelease();
                    _garageMichalMotion.FilmGrip(_carbonSlip,new Vector3(-.11f,0,0),true);
                    _audio?.PlayPaperFlip();
                }
                if(beat==6)_garageMichalMotion.FilmRelease();
                if(beat==5)_audio?.PlayPin();
                if(_garageRadioLamp!=null)
                    _garageRadioLamp.sharedMaterial=EstateMaterial(beat==5?new Color(.97f,.72f,.33f):new Color(.47f,.36f,.19f));
            }
            float approach=FilmEase(2.9f,6),leave=FilmEase(38.9f,41.9f);
            var prior=_garageFilmPiotr.localPosition;
            _garageFilmPiotr.localPosition=Vector3.Lerp(new Vector3(1.13f,0,-1.48f),new Vector3(.80f,0,.71f),approach-leave);
            _garagePiotrMotion.MoveAt(Vector3.Distance(prior,_garageFilmPiotr.localPosition)/Mathf.Max(.001f,Time.unscaledDeltaTime),false);
            _garageFilmPiotr.localRotation=Quaternion.Euler(0,-9-106*FilmEase(4.5f,6)-66*FilmEase(38.5f,39.6f),0);
            _garageFilmMichal.localRotation=Quaternion.Euler(0,24+81*FilmEase(3.9f,5.8f)-62*FilmEase(19,21)+62*FilmEase(25,27),0);
            float fit=FilmEase(.8f,3.8f);
            _benchMotor.localPosition=new Vector3(-.44f,1.59f-.20f*fit,1.54f);
            if(_filmTime>=3.9f&&beat==0)_garageMichalMotion.FilmRelease();
            _benchMotor.localRotation=Quaternion.Euler(0,fit*140+FilmEase(20,21)*500,0);
            _sok.gameObject.SetActive(beat>=1);
            _sok.localPosition=new Vector3(.79f,1.08f,1.46f);
            float place=FilmEase(5.9f,7.44f);
            if(beat==1)_sok.localPosition=FilmLiftAndPlace(new Vector3(.54f,1.01f,.89f),_sok.localPosition,place,1.27f);
            _sok.localRotation=Quaternion.Euler(0,18f,(1-place)*-12f);
            if(beat>=4){
                _carbonSlip.gameObject.SetActive(true);
                float fly=FilmEase(20.6f,22);
                _carbonSlip.localPosition=Vector3.Lerp(new Vector3(-.44f,1.255f,1.41f),new Vector3(.015f,1.39f,1.22f),fly)+Vector3.up*(Mathf.Sin(fly*Mathf.PI)*.17f);
                float settle=FilmEase(31.7f,32.5f);
                _carbonSlip.localPosition=Vector3.Lerp(_carbonSlip.localPosition,new Vector3(.076f,1.086f,1.55f),settle);
                _carbonSlip.localRotation=Quaternion.Euler(Mathf.Lerp(17,90,settle),5,20-29*fly);
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameGarageFilm()
        {
            if(_office==null||_homeStage==null)return;
            int beat=Mathf.Clamp(_spoken,0,GarageFilmLines.Length-1);
            float t=_motionReduced?0:FilmEase(GarageFilmTimes[beat],GarageFilmTimes[beat+1]);
            Vector3 eye,look;float lens;
            bool wide=beat==0&&_filmTime>3.1f||beat==7&&_filmTime>38.7f;
            bool speakerShot=false;
            if(wide){eye=new Vector3(0,1.64f,-3.22f);look=new Vector3(0,1.32f,.92f);lens=46;}
            else if(beat==0){eye=new Vector3(.26f,2.02f,.30f);look=new Vector3(-.44f,1.41f,1.52f);lens=40;}
            else if(beat==1&&_filmTime>7.45f){eye=new Vector3(.20f,1.63f,-.42f);look=Vector3.Lerp(_sok.localPosition+Vector3.up*.16f,_garageFilmPiotr.localPosition+Vector3.up*1.33f,.28f);lens=43;}
            else if(beat==1||beat==3||beat==7){speakerShot=true;eye=_garageFilmPiotr.localPosition+new Vector3(-1.20f,1.54f,-1.55f);look=_garageFilmPiotr.localPosition+Vector3.up*1.18f;lens=42;}
            else if(beat==4){eye=new Vector3(.06f,1.74f,.17f);look=new Vector3(-.20f,1.37f,1.36f);lens=43;}
            else if(beat==5){eye=new Vector3(.02f,1.56f,.58f);look=Vector3.Lerp(_carbonSlip.localPosition,_garageFilmRadio.localPosition,FilmEase(27,28));lens=35;}
            else{speakerShot=true;eye=_garageFilmMichal.localPosition+new Vector3(1.35f,1.56f,-1.58f);look=_garageFilmMichal.localPosition+Vector3.up*1.18f;lens=42;}
            eye+=new Vector3(t*.056f,0,t*.081f);
            var worldEye=_homeStage.transform.TransformPoint(eye);var worldLook=_homeStage.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(lens,wide?40:speakerShot?32:26);
            _office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }

        private void TickCinemaFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            AnimateProjection(_filmTime);
            int beat=_filmTime<CinemaFilmTimes[1]?0:_filmTime<CinemaFilmTimes[2]?1:_filmTime<CinemaFilmTimes[3]?2:3;
            if(beat!=_spoken){
                _spoken=beat;_speaker.text=beat==0?"FELEK / PROJEKCJA":beat==3?"DOPISEK NA TAŚMIE / 7C":"ZAPOWIEDŹ TRAMWAJOWA";
                string line=beat==3?CinemaEndingLines[_cinemaCut==2?1:0]:CinemaFilmLines[beat];
                _subtitle.text=AdventureCopy(line);NightVoice(line,true);
                if(beat==0)_audio?.PlayLine000Noise(true);
                else if(beat==1)_audio?.PlayPin();
                else if(beat==2)_audio?.PlayPaperFlip();
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameCinemaFilm()
        {
            if(_office==null||_projectionSet==null)return;
            float t=_filmTime;
            bool booth=t<CinemaFilmTimes[1];
            float push=_motionReduced?0:Mathf.SmoothStep(0,1,Mathf.Clamp01(t/4.95f));
            Vector3 eye,look;
            float width;
            // Keep the screen inside portrait safe bounds. In landscape, leave
            // vertical room for the subtitles instead of letterboxing twice.
            if(booth){
                eye=new Vector3(1.43f-.58f*push,1.94f+.38f*push,-7.76f-1.08f*push);
                look=Vector3.Lerp(new Vector3(0,1.54f,-6),new Vector3(0,2.38f,-3.65f),push);
                width=1.95f+3.77f*push;
            }else{
                float zoom=_motionReduced?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,10.45f,t));
                bool insert=t>=CinemaFilmTimes[2];
                eye=new Vector3(0,3.2f,-(insert?4.95f:5.25f));
                look=new Vector3(insert?0:Mathf.Lerp(-.58f,.32f,zoom),3.2f,0);
                width=insert?5.01f:Mathf.Lerp(7.85f,5.54f,zoom);
            }
            float distance=Vector3.Distance(eye,look);
            float horizontal=2*Mathf.Atan(width/(2*distance))*Mathf.Rad2Deg;
            float aspect=Mathf.Max(.36f,NW/Mathf.Max(1f,NH));
            if(aspect<1&&width/(2*distance*aspect)>.94f){
                float back=width/(1.88f*aspect)-distance;
                eye+=(eye-look).normalized*back;
                if(!booth)eye.y+=back*.37f;
                horizontal=2*Mathf.Atan(width/(2*Vector3.Distance(eye,look)))*Mathf.Rad2Deg;
            }
            _office.fieldOfView=FilmLens(booth?46:49,horizontal);
            _office.transform.SetPositionAndRotation(_projectionSet.TransformPoint(eye),
                Quaternion.LookRotation(_projectionSet.TransformDirection(look-eye),Vector3.up));
        }

        private void FinishCinemaFilm()
        {
            if(_projectionSet!=null)_projectionSet.gameObject.SetActive(false);
            LoboAdventureRules.CompleteCinema(_adventureProgress,_cinemaCut);
            UpdateAdventureHud();SaveAdventureProgress();
            SetAdventureStatus(_adventureProgress.cinemaCuts==3?"Obie wersje w dzienniku. Pola zgłosiła film do Cannes. List wrócił z Kątów Wrocławskich.":
                "Zapisano „"+LoboAdventureRules.CinemaCutTitle(_cinemaCut)+"”. Uruchom projektor ponownie, żeby zobaczyć drugą końcówkę.");
        }
    }
}
