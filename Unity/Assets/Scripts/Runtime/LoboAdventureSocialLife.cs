using System;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Ambient life runs at low frequency and within the player's local area.
    public sealed partial class LoboUnityShell
    {
        private GameObject _socialBubble;
        private TextMesh _socialBubbleText;
        private Transform _socialBubbleSpeaker;
        private float _socialBubbleUntil;
        private float _socialNextAt;
        private float _socialReplyAt;
        private Transform _socialReplySpeaker;
        private string _socialReplyLine;
        private AudioSource _kluskaBarkSource;
        private AudioClip _kluskaBarkClip;
        private float _kluskaBarkNextAt;

        private int _lastSocialExchange=-1,_lastJoannaQuip=-1;
        private static readonly string[] JoannaQuips={
            "Kluska, dziś jesteś szefem zmiany. Ja tylko noszę torbę.",
            "Piotr po zakupy, a ja po niego. Promocja dwa w jednym.",
            "Miał być chleb na kolację. Mam śledztwo na trzy akty.",
            "Niech mi ktoś jeszcze powie, że trzeba było zamówić dostawę.",
            "Kluska, tylko nie ufaj człowiekowi, który mówi, że zna skrót.",
            "Wrocław: jedyne miasto, gdzie wersja piesza też ma korki.",
            "Nie patrz tak na mnie. Też bym już chciała siedzieć na kanapie.",
            "Jak go znajdę, wpiszę mu zakupy do kalendarza na cały dzień.",
            "Kluska, bez podjadania dowodów. To nie są degustacje.",
            "Wszystkie drogi prowadzą do domu. Piotr najwyraźniej wybrał objazd."
        };
        private static readonly string[,] ResidentPairs={
            {"estate-halina","estate-bombel","Bombel, masz minutkę?","Mam. Jak pani zdąży, zanim wygada się na piętnaście."},
            {"estate-neighbor","estate-michal","Widziałem UFO nad garażem.","To suszarka na balkonie. Wiem, bo moja."},
            {"estate-ikar-bombel","estate-ikar-halina","Pani, ja dziś tylko spaceruję.","A butelkę niesie pan dla kondycji czy dla towarzystwa?"},
            {"estate-park-bombel","estate-park-shop","Poproszę bułkę, ale taką, po której nie trzeba wracać.","To proszę kupić dwie. Druga na drogę do pierwszej."},
            {"estate-park-neighbor","estate-park-michal","W fontannie wody nie ma, ale zdjęcie wychodzi.","Wystarczy. W internecie każdy ma wodę."},
            {"estate-park-ada","estate-park-neighbor","Chciałam spokojnie wrócić z pracy.","Pomyliła pani miasto z odpowiednim momentem."},
            {"estate-park-mirek","estate-park-irena","Zrobiłem dziś prawie dziesięć tysięcy kroków.","A ile razy do lodówki? Tego zegarek nie liczy?"},
            {"estate-park-leon","estate-park-marek","Gramy kolejny numer?","Tylko bez solówki na akordeonie. Pies się zagapił."},
            {"estate-watch","estate-halina","Halo, szanowna pani, to nie kolejka, to ławka.","Wszędzie jest kolejka, jeśli usiądzie się na końcu."},
            {"estate-mother","estate-courier","Czy pan nie wozi przypadkiem mojego zięcia?","Paczkę doręczę, człowieka to musiałbym zważyć."},
            {"estate-ikar-shop","estate-ikar-michal","Panie Michale, nie ma drobnych.","To mam wziąć rozmienione śrubki?"},
            {"estate-bombel","estate-neighbor","Zgadnij, ile razy dzisiaj powiedziałem: na chwilę.","Nie wiem. Ale nagrałem wszystkie."}
        };

        private void BuildDistributedEstateProps()
        {
            Color enamel=new Color(.13f,.19f,.20f);
            Color concrete=new Color(.34f,.35f,.32f);
            Color amber=new Color(.58f,.33f,.12f);
            for(int i=0;i<7;i++)
            {
                float z=-43.0f-i*10.2f;
                float side=(i%2==0)?-1f:1f;
                _adventureCreateBlock("Osiedle / niski słupek",new Vector3(side*16.5f,.39f,z),
                    new Vector3(.28f,.78f,.28f),enamel,false);
                _adventureCreateBlock("Osiedle / odblask",new Vector3(side*16.5f,.58f,z-.08f),
                    new Vector3(.29f,.07f,.018f),amber,false);
                _adventureCreateBlock("Osiedle / płyta naprawcza",new Vector3(side*13.8f,.045f,z-2.6f),
                    new Vector3(1.8f,.07f,1.1f),concrete,false);
            }
            _adventureCreateBlock("Park / kosz przy alejce",new Vector3(16.0f,.45f,-83.3f),
                new Vector3(.52f,.9f,.5f),enamel,false);
            _adventureCreateBlock("Park / kosz przy stawie",new Vector3(-16.1f,.45f,-97.0f),
                new Vector3(.52f,.9f,.5f),enamel,false);
            _adventureCreateBlock("Park / donica",new Vector3(15.0f,.34f,-74.7f),
                new Vector3(1.2f,.62f,1.0f),concrete,false);
            _adventureCreateBlock("Park / donica",new Vector3(-14.6f,.34f,-108.0f),
                new Vector3(1.2f,.62f,1.0f),concrete,false);
        }

        private void EnsureSocialBubble()
        {
            if(_socialBubble!=null)return;
            _socialBubble=new GameObject("LOBO / ambient dialogue bubble");
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name="Tabliczka dialogowa / emalia";
            plate.transform.SetParent(_socialBubble.transform,false);
            plate.transform.localScale=new Vector3(2f,.48f,.035f);
            plate.GetComponent<Renderer>().sharedMaterial=EstateMaterial(new Color(.022f,.035f,.043f));
            var col=plate.GetComponent<Collider>();if(col!=null)Destroy(col);
            var label=new GameObject("Tekst dialogu");
            label.transform.SetParent(_socialBubble.transform,false);
            label.transform.localPosition=new Vector3(0,0,.03f);
            _socialBubbleText=label.AddComponent<TextMesh>();
            _socialBubbleText.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial=_socialBubbleText.font.material;
            _socialBubbleText.fontSize=38;
            _socialBubbleText.characterSize=.045f;
            _socialBubbleText.anchor=TextAnchor.MiddleCenter;
            _socialBubbleText.alignment=TextAlignment.Center;
            _socialBubbleText.color=new Color(.96f,.91f,.80f);
        }

        private void ShowAmbientLine(Transform speaker,string line,float seconds=2.8f,bool voice=true)
        {
            if(speaker==null||string.IsNullOrWhiteSpace(line))return;
            EnsureSocialBubble();
            _socialBubble.transform.SetParent(speaker,false);
            float height=(_adventurePlayer!=null&&speaker==_adventurePlayer.transform)?2.15f:2.0f;
            _socialBubble.transform.localPosition=Vector3.up*height;
            _socialBubble.transform.localRotation=Quaternion.identity;
            _socialBubble.SetActive(true);
            // Break at word boundaries; keep the exact unbroken transcript for the recorded voice.
            var display=new System.Text.StringBuilder();int chars=0,rows=1,max=0;
            foreach(var word in line.Split(' ')){
                if(chars>0&&chars+word.Length+1>39){max=Mathf.Max(max,chars);display.Append('\n');chars=0;rows++;}
                if(chars>0){display.Append(' ');chars++;}display.Append(word);chars+=word.Length;
            }
            max=Mathf.Max(max,chars);_socialBubbleText.text=display.ToString();
            float width=Mathf.Clamp(.65f+max*.051f,1.7f,3.0f);
            _socialBubble.transform.GetChild(0).localScale=new Vector3(width,.28f+rows*.18f,.035f);
            _socialBubbleSpeaker=speaker;
            _socialBubbleUntil=Time.unscaledTime+seconds;
            if(voice&&NarrationAllowed())NightVoice(line);
        }

        private void EnsureKluskaBark()
        {
            if(_kluskaBarkSource!=null||_adventureKluska==null)return;
            _kluskaBarkSource=_adventureKluska.GetComponent<AudioSource>();
            if(_kluskaBarkSource==null)_kluskaBarkSource=_adventureKluska.AddComponent<AudioSource>();
            _kluskaBarkSource.playOnAwake=false;
            _kluskaBarkSource.loop=false;
            _kluskaBarkSource.spatialBlend=1f;
            _kluskaBarkSource.rolloffMode=AudioRolloffMode.Linear;
            _kluskaBarkSource.minDistance=.8f;
            _kluskaBarkSource.maxDistance=17f;
            _kluskaBarkSource.dopplerLevel=0f;
            if(_kluskaBarkClip!=null)return;
            const int rate=22050;
            const float length=.50f;
            int samples=Mathf.RoundToInt(rate*length);
            var data=new float[samples];
            for(int i=0;i<samples;i++)
            {
                float t=i/(float)rate;
                float envelope=0f;
                float local=-1f;
                foreach(float start in new[]{.025f,.285f})
                {
                    float age=t-start;
                    if(age>=0f&&age<.17f)
                    {
                        local=age;
                        float pulse=Mathf.Clamp01(age/.018f)*Mathf.Exp(-age*12f);
                        envelope=Mathf.Max(envelope,pulse);
                    }
                }
                if(local<0f)continue;
                float frequency=145f-34f*Mathf.Clamp01(local/.17f)+8f*Mathf.Sin(local*32f);
                float phase=2f*Mathf.PI*frequency*local;
                float voice=Mathf.Sin(phase)*.62f+Mathf.Sin(phase*2.13f)*.23f+Mathf.Sin(phase*3.2f)*.11f;
                float rasp=(Mathf.Sin(t*1771f)+Mathf.Sin(t*2819f))*.025f;
                data[i]=Mathf.Clamp((voice+rasp)*envelope*.34f,-.8f,.8f);
            }
            _kluskaBarkClip=AudioClip.Create("Kluska / dwa krótkie szczeknięcia",samples,1,rate,false);
            _kluskaBarkClip.SetData(data,0);
            _kluskaBarkSource.clip=null;
            _kluskaBarkSource.volume=.72f;
        }

        private bool TryStartResidentConversation()
        {
            int start=UnityEngine.Random.Range(0,ResidentPairs.GetLength(0));
            for(int n=0;n<ResidentPairs.GetLength(0);n++)
            {
                int i=(start+n)%ResidentPairs.GetLength(0);
                if(i==_lastSocialExchange&&n<ResidentPairs.GetLength(0)-1)continue;
                if(!_estateActors.TryGetValue(ResidentPairs[i,0],out var a)||a.root==null||
                   !_estateActors.TryGetValue(ResidentPairs[i,1],out var b)||b.root==null)continue;
                float between=Vector3.Distance(a.root.transform.position,b.root.transform.position);
                float near=Vector3.Distance((a.root.transform.position+b.root.transform.position)*.5f,_adventurePlayer.transform.position);
                if(between<1.0f||between>15f||near>19f)continue;
                Vector3 lookA=b.root.transform.position-a.root.transform.position;lookA.y=0;
                Vector3 lookB=-lookA;
                if(lookA.sqrMagnitude>.01f)a.root.transform.rotation=Quaternion.LookRotation(lookA);
                if(lookB.sqrMagnitude>.01f)b.root.transform.rotation=Quaternion.LookRotation(lookB);
                a.motion?.OneShot("wave",.55f);
                _lastSocialExchange=i;
                string first=ResidentPairs[i,2];float seconds=Mathf.Clamp(2.4f+first.Length*.035f,3.2f,6f);
                ShowAmbientLine(a.root.transform,first,seconds,true);
                _socialReplySpeaker=b.root.transform;
                _socialReplyLine=ResidentPairs[i,3];
                _socialReplyAt=Time.unscaledTime+seconds;
                _socialNextAt=Time.unscaledTime+26f+UnityEngine.Random.Range(0f,12f);
                return true;
            }
            return false;
        }

        private void UpdateAmbientSocialLife()
        {
            if(!_adventureActive||_adventurePlayer==null)return;
            float now=Time.unscaledTime;
            if(_socialBubble!=null&&_socialBubble.activeSelf)
            {
                if(now>=_socialBubbleUntil)_socialBubble.SetActive(false);
                else if(_office!=null)
                {
                    Vector3 toward=_office.transform.position-_socialBubble.transform.position;
                    if(toward.sqrMagnitude>.001f)_socialBubble.transform.rotation=Quaternion.LookRotation(toward,Vector3.up);
                }
            }
            if(_adventureRadioOpen||_adventureEnding||_parkFightActive)return;
            if(!string.IsNullOrEmpty(_socialReplyLine)&&now>=_socialReplyAt)
            {
                ShowAmbientLine(_socialReplySpeaker,_socialReplyLine,Mathf.Clamp(2.4f+_socialReplyLine.Length*.035f,3.2f,6f),true);
                _socialReplyLine=null;_socialReplySpeaker=null;
                _socialNextAt=now+25f+UnityEngine.Random.Range(0f,10f);
            }
            if(now>=_socialNextAt)
            {
                if(UnityEngine.Random.value<.37f)
                {
                    int pick=UnityEngine.Random.Range(0,JoannaQuips.Length-1);if(pick>=_lastJoannaQuip&&_lastJoannaQuip>=0)pick++;
                    _lastJoannaQuip=pick;ShowAmbientLine(_adventurePlayer.transform,JoannaQuips[pick],4.6f,true);
                    _socialNextAt=now+22f+UnityEngine.Random.Range(0f,16f);
                }
                else if(!TryStartResidentConversation())
                {
                    int pick=UnityEngine.Random.Range(0,JoannaQuips.Length-1);if(pick>=_lastJoannaQuip&&_lastJoannaQuip>=0)pick++;
                    _lastJoannaQuip=pick;ShowAmbientLine(_adventurePlayer.transform,JoannaQuips[pick],4.6f,true);
                    _socialNextAt=now+22f;
                }
            }
            if(_kluskaBarkNextAt<=0f)_kluskaBarkNextAt=now+UnityEngine.Random.Range(21f,33f);
            if(now>=_kluskaBarkNextAt&&_sfxEnabled&&!_adventureEnding)
            {
                EnsureKluskaBark();
                if(_kluskaBarkSource!=null&&_kluskaBarkClip!=null)
                {
                    _kluskaBarkSource.PlayOneShot(_kluskaBarkClip,.52f);
                    ShowAmbientLine(_adventureKluska.transform,"Hau! Hau!",1.35f,false);
                }
                _kluskaBarkNextAt=now+UnityEngine.Random.Range(30f,46f);
            }
        }

        private void CancelAmbientConversation(){
            _socialReplyLine=null;_socialReplySpeaker=null;_socialReplyAt=0;
            if(_socialBubble!=null)_socialBubble.SetActive(false);
            _socialNextAt=Time.unscaledTime+15f;
        }

        private void ClearAdventureSocialLife()
        {
            if(_socialBubble!=null)Destroy(_socialBubble);
            _socialBubble=null;_socialBubbleText=null;_socialBubbleSpeaker=null;
            if(_kluskaBarkSource!=null)_kluskaBarkSource.Stop();
            if(_kluskaBarkClip!=null)Destroy(_kluskaBarkClip);
            _kluskaBarkSource=null;_kluskaBarkClip=null;
            _socialReplyLine=null;_socialReplySpeaker=null;
            _socialNextAt=0f;_socialReplyAt=0f;_kluskaBarkNextAt=0f;_lastSocialExchange=_lastJoannaQuip=-1;
        }
    }
}
