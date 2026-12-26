using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Optional park encounters, deliberately independent of the investigation's five clues.
    public sealed partial class LoboUnityShell
    {
        private Transform _accordionRoot,_accordionLeft,_accordionRight,_accordionBellows;
        private AudioSource _accordionSource;
        private AudioClip _accordionClip;
        private float _accordionUntil,_accordionNextAt,_parkFightAt;
        private int _parkFightBeat;
        private bool _parkFightActive;
        private Vector3 _parkFightAHome,_parkFightBHome;
        private static readonly Vector3 BuskerHome=new Vector3(12.1f,0,-89.1f);
        private static readonly Vector3 FightAHome=new Vector3(-11.9f,0,-88.2f);
        private static readonly Vector3 FightBHome=new Vector3(-10.55f,0,-88.2f);

        private GameObject AccordionPart(Transform parent,string title,Vector3 position,Vector3 size,Color tone,PrimitiveType shape=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=title;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;
            var c=go.GetComponent<Collider>();if(c!=null)c.enabled=false;
            go.GetComponent<Renderer>().sharedMaterial=EstateMaterial(tone);return go;
        }
        private void BuildParkComedy()
        {
            // Individual musicians with a fictional, voluntary five-zloty busking tip.
            EstateActorAt("Bombel","estate-park-leon","Leon / akordeonista",BuskerHome,1.77f);
            EstateActorAt("Sasiad","estate-park-marek","Marek / drugi głos",BuskerHome+new Vector3(1.25f,0,.4f),1.74f);
            EstateActorAt("Michal","estate-park-janusz","Janusz / właściciel siatki",FightAHome,1.77f);
            EstateActorAt("Dozorca","estate-park-waldek","Waldek / ekspert od bułek",FightBHome,1.74f);
            if(_estateActors.TryGetValue("estate-park-leon",out var musician)){
                _accordionRoot=new GameObject("Akordeon / instrument Leona").transform;
                _accordionRoot.SetParent(musician.root.transform,false);_accordionRoot.localPosition=new Vector3(0,1.02f,.30f);
                var black=new Color(.085f,.075f,.079f);var red=new Color(.46f,.08f,.095f);var white=new Color(.86f,.83f,.72f);var silver=new Color(.48f,.50f,.47f);
                _accordionLeft=new GameObject("Akordeon / basy").transform;_accordionLeft.SetParent(_accordionRoot,false);
                _accordionRight=new GameObject("Akordeon / klawiatura").transform;_accordionRight.SetParent(_accordionRoot,false);
                _accordionLeft.localPosition=new Vector3(-.25f,0,0);_accordionRight.localPosition=new Vector3(.25f,0,0);
                AccordionPart(_accordionLeft,"Obudowa basów",Vector3.zero,new Vector3(.14f,.37f,.14f),red);
                AccordionPart(_accordionRight,"Obudowa klawiatury",Vector3.zero,new Vector3(.16f,.37f,.14f),red);
                AccordionPart(_accordionRight,"Płyta klawiatury",new Vector3(.005f,0,.081f),new Vector3(.14f,.34f,.023f),white);
                for(int i=0;i<10;i++){
                    float y=-.148f+i*.030f;AccordionPart(_accordionRight,"Klawisz",new Vector3(.019f,y,.100f),new Vector3(.115f,.025f,.022f),white);
                    if(i%3!=1)AccordionPart(_accordionRight,"Czarny klawisz",new Vector3(-.022f,y+.014f,.12f),new Vector3(.05f,.015f,.025f),black);
                }
                for(int i=0;i<4;i++)for(int j=0;j<3;j++)AccordionPart(_accordionLeft,"Przycisk basu",new Vector3(-.044f+j*.044f,-.12f+i*.075f,.09f),new Vector3(.026f,.026f,.02f),white,PrimitiveType.Sphere);
                _accordionBellows=new GameObject("Akordeon / miech").transform;_accordionBellows.SetParent(_accordionRoot,false);
                AccordionPart(_accordionBellows,"Miech / tkanina",Vector3.zero,new Vector3(.35f,.31f,.125f),black);
                for(int i=0;i<10;i++)AccordionPart(_accordionBellows,"Miech / fałda",new Vector3(-.166f+i*.037f,0,0),new Vector3(.012f,.334f,.148f),i%2==0?silver:red);
                AccordionPart(_accordionRoot,"Pasek lewy",new Vector3(-.17f,.26f,-.035f),new Vector3(.05f,.24f,.027f),black);
                AccordionPart(_accordionRoot,"Pasek prawy",new Vector3(.17f,.26f,-.035f),new Vector3(.05f,.24f,.027f),black);
                _accordionSource=musician.root.AddComponent<AudioSource>();_accordionSource.playOnAwake=false;
                _accordionSource.spatialBlend=1;_accordionSource.minDistance=2;_accordionSource.maxDistance=14;
                _accordionSource.rolloffMode=AudioRolloffMode.Linear;_accordionSource.dopplerLevel=0;
                musician.root.transform.localRotation=Quaternion.Euler(0,-100,0);
            }
            _parkFightAHome=FightAHome;_parkFightBHome=FightBHome;
            _parkFightBeat=0;_parkFightAt=0;_parkFightActive=false;_accordionNextAt=Time.unscaledTime+12f;
        }

        private AudioClip OriginalAccordionTune()
        {
            if(_accordionClip!=null)return _accordionClip;
            // Original short busker motif: intentionally not an arrangement of a known song.
            const int rate=22050;const float beat=.44f;
            int[] tones={64,67,69,66,71,69,63,66,64,62,69,67,71,65,66,64};
            int[] roots={52,55,50,53};
            int count=Mathf.RoundToInt(rate*beat*tones.Length);var samples=new float[count];
            for(int i=0;i<count;i++){
                float t=i/(float)rate;int note=Mathf.Min(tones.Length-1,(int)(t/beat));float age=t-note*beat;
                float env=Mathf.Clamp01(age/.045f)*Mathf.Clamp01((beat-age)/.07f)*(.75f+.19f*Mathf.Sin(t*5.8f));
                float hz=440f*Mathf.Pow(2,(tones[note]-69)/12f);float phase=2*Mathf.PI*hz*age;
                float reed=Mathf.Sin(phase)+.31f*Mathf.Sin(phase*2f)+.19f*Mathf.Sin(phase*3f)+.12f*Mathf.Sin(phase*4f);
                reed+=.35f*Mathf.Sin(phase*1.004f);
                float bass=440f*Mathf.Pow(2,(roots[note/4]-69)/12f);float bassPhase=2*Mathf.PI*bass*t;
                float chord=Mathf.Sin(bassPhase)+.25f*Mathf.Sin(bassPhase*1.4983f);
                samples[i]=Mathf.Clamp((reed*.14f+chord*.055f)*env,-.8f,.8f);
            }
            _accordionClip=AudioClip.Create("Leon / autorski motyw akordeonowy",count,1,rate,false);_accordionClip.SetData(samples,0);return _accordionClip;
        }
        private void PlayParkDuet()
        {
            if(_accordionSource==null)return;
            _accordionUntil=Time.unscaledTime+7.04f;_accordionNextAt=Time.unscaledTime+45f;
            if(_sfxEnabled){var clip=OriginalAccordionTune();_accordionSource.Stop();_accordionSource.PlayOneShot(clip,.55f*_settings.sfxVolume);}
            if(_estateActors.TryGetValue("estate-park-marek",out var singer))singer.motion?.OneShot("wave",1f);
        }
        private void BeginParkScuffle()
        {
            if(!LoboAdventureRules.StartParkScuffle(_adventureProgress))return;
            _parkFightActive=true;_parkFightBeat=0;_parkFightAt=Time.unscaledTime+.15f;SaveAdventureProgress();
        }
        private void FinishParkScuffle()
        {
            _parkFightActive=false;_parkFightBeat=0;
            if(_estateActors.TryGetValue("estate-park-janusz",out var a))a.root.transform.localPosition=_parkFightAHome;
            if(_estateActors.TryGetValue("estate-park-waldek",out var b))b.root.transform.localPosition=_parkFightBHome;
        }
        private bool TryParkComedyInteraction(string id)
        {
            if(id=="estate-park-leon"||id=="estate-park-marek"){
                OpenEstateDialogue("Leon i Marek","Dobry wieczór, piękna pani! Pięć złotych za koncert. Dla psa pierwszy refren gratis.",
                    new[]{"Pięć złotych, zagrajcie coś wesołego!","Ja zatańczę, Kluska oceni wykonanie.","Szukam męża, nie zespołu weselnego."},choice=>{
                        if(choice==2){SetAdventureStatus("Marek: Szkoda. Mamy wolny termin, nawet na rocznicę zaginięcia.");return false;}
                        if(!LoboAdventureRules.RecordParkMusicChoice(_adventureProgress,choice+1)){SetAdventureStatus("Leon: Bis już opłacony. Nie prowadzimy abonamentu!");return true;}
                        SetAdventureStatus(choice==0?"Leon: Piątka przyjęta. Kluska zamówiła bis spojrzeniem.":"Marek: Pani ma rytm. Pies ma najlepszą publiczność. To zaczynamy!");
                        _joannaMotion?.OneShot("wave",1.1f);PlayParkDuet();return true;
                    });return true;
            }
            if(id=="estate-park-janusz"||id=="estate-park-waldek"){
                if(_adventureProgress.parkScuffleState==2){OpenEstateDialogue("Janusz i Waldek","Dobra, po sprawie. Podzieliliśmy bułki. Został tylko spór o mak.",new[]{"To już wasz problem."},_=>{SetAdventureStatus("Waldek: Racja. Nie chcemy dogrywki.");return true;});return true;}
                BeginParkScuffle();
                OpenEstateDialogue("Janusz i Waldek","To moja siatka! Nie, moja! Obaj zapomnieli, że kupili ten sam kolor.",
                    new[]{"Stop! Sprawdźcie paragony.","Podzielcie bułki, zanim Kluska was pogodzi."},choice=>{
                        if(!LoboAdventureRules.ResolveParkScuffle(_adventureProgress))return false;
                        FinishParkScuffle();_audio?.PlayStamp();
                        SetAdventureStatus(choice==0?"Janusz: Rzeczywiście. Mój paragon ma pierogi. Przepraszam, Waldek.":"Waldek: Dobra, pół na pół. Pies patrzy tak, że głupio się dalej kłócić.");return true;
                    });return true;
            }
            return false;
        }
        private void UpdateAccordionVisual(){
            if(_accordionBellows==null)return;
            float now=Time.unscaledTime;float pump=now<_accordionUntil ? .045f*Mathf.Sin(now*8f) : 0f;
            _accordionBellows.localScale=new Vector3(1+pump*4,1,1);
            _accordionLeft.localPosition=new Vector3(-.25f-pump,0,0);_accordionRight.localPosition=new Vector3(.25f+pump,0,0);
        }
        private void UpdateParkComedy()
        {
            if(_adventurePlayer==null||_adventureProgress==null||_adventureProgress.finaleStarted)return;
            float now=Time.unscaledTime;
            UpdateAccordionVisual();
            if(_accordionBellows!=null&&now>=_accordionNextAt&&Vector3.Distance(_adventurePlayer.transform.localPosition,BuskerHome)<8.5f&&_adventureProgress.parkMusicChoice!=0)PlayParkDuet();
            if(_adventureProgress.parkScuffleState==0&&Vector3.Distance(_adventurePlayer.transform.localPosition,FightAHome)<7.5f)BeginParkScuffle();
            if(!_parkFightActive||now<_parkFightAt)return;
            if(!_estateActors.TryGetValue("estate-park-janusz",out var a)||!_estateActors.TryGetValue("estate-park-waldek",out var b)){FinishParkScuffle();return;}
            a.root.transform.localRotation=Quaternion.Euler(0,90,0);b.root.transform.localRotation=Quaternion.Euler(0,-90,0);
            // Comedic scripted exchange: actual arm swing/physical recoil, no hits on the player or injuries.
            switch(_parkFightBeat++){
                case 0:a.motion?.OneShot("punch",.65f);b.motion?.OneShot("wave",.55f);b.root.transform.localPosition=_parkFightBHome+Vector3.right*.13f;ShowAmbientLine(a.root.transform,"Moja siatka! Uważaj na te bułki!",2.0f,true);_parkFightAt=now+1.6f;break;
                case 1:b.motion?.OneShot("punch",.65f);a.motion?.OneShot("wave",.55f);a.root.transform.localPosition=_parkFightAHome-Vector3.right*.13f;ShowAmbientLine(b.root.transform,"A mój paragon? To nie jest twój paragon!",2.1f,true);_parkFightAt=now+1.8f;break;
                default:FinishParkScuffle();ShowAmbientLine(a.root.transform,"Dobra, potrzebny nam sędzia. Pani Asiu?",2.8f,true);break;
            }
        }
        private void ClearParkComedy()
        {
            if(_accordionSource!=null)_accordionSource.Stop();if(_accordionClip!=null)Destroy(_accordionClip);
            _accordionSource=null;_accordionClip=null;_accordionRoot=_accordionLeft=_accordionRight=_accordionBellows=null;
            _parkFightActive=false;_parkFightBeat=0;_accordionUntil=_accordionNextAt=_parkFightAt=0;
        }
    }
}
