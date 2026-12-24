using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private bool _archiveOpen, _catalogLoading, _catalogAll;
        private LoboCatalogEntry[] _catalog = new LoboCatalogEntry[0];
        private string _presetId = "", _catalogError = "";
        private int _catalogPage;
        private const int CatalogPageSize = 6;

        private void LoadCatalog()
        {
            if (_catalogLoading) return;
            _catalogLoading = true;
            _catalogError = "";
            ShowMenu();
            StartCoroutine(_api.GetCatalog(json => {
                _catalogLoading = false;
                try {
                    var data = JsonUtility.FromJson<LoboCatalogResponse>(json);
                    _catalog = (data?.cases ?? new LoboCatalogEntry[0]).Where(c=>c!=null && !string.IsNullOrEmpty(c.id) && Array.IndexOf(_themeIds,c.theme)>=0).ToArray();
                    if (_catalog.Length == 0) _catalogError = "Archiwum nie zwróciło scenariuszy.";
                } catch (Exception) { _catalogError="Nie udało się odczytać archiwum."; }
                if (_screen=="menu") ShowMenu();
            }, err => {
                _catalogLoading = false; _catalogError=err; if (_screen=="menu") ShowMenu();
            }));
        }

        private void DrawArchive(VisualElement parent)
        {
            var card = Surface(parent,"Archiwum fabularne");
            var current = _catalog.FirstOrDefault(c=>c.id==_presetId);
            Text(card,current == null ? "NOWA SPRAWA / AI dobiera fabułę do świata" : "WYBRANA SPRAWA / " + current.title,15,true,_amber);
            if (current != null) {
                Text(card,current.settingLabel,13,false,_muted); Text(card,current.spark,14);
                Action(card,"WRÓĆ DO LOSOWEJ SPRAWY AI",()=>{ _presetId=""; ShowMenu(); });
            }
            Action(card,_archiveOpen ? "ZAMKNIJ ARCHIWUM" : "PRZEGLĄDAJ GOTOWE SCENARIUSZE",()=>{
                _archiveOpen=!_archiveOpen; _catalogPage=0;
                if(_archiveOpen && _catalog.Length==0 && !_catalogLoading) LoadCatalog(); else ShowMenu();
            });
            if (!_archiveOpen) return;
            if (_catalogLoading) { Text(card,"Centrala otwiera katalog akt…",14,false,_muted); return; }
            if (_catalogError.Length>0) { Text(card,_catalogError,13); Action(card,"PONÓW",LoadCatalog); return; }
            Text(card,_catalog.Length+" spraw w katalogu. Każda ma odrębne dowody, zeznania i rozwiązanie zatwierdzane przez serwer.",13,false,_muted);
            Action(card,_catalogAll?"FILTR: WSZYSTKIE ŚWIATY":"FILTR: WYBRANY ŚWIAT",()=>{ _catalogAll=!_catalogAll; _catalogPage=0; ShowMenu(); });
            var entries = _catalog.Where(c=>_catalogAll || c.theme==_theme).ToArray();
            if (entries.Length==0) { Text(card,"Włącz wszystkie światy lub zmień klimat.",14); return; }
            int pages = (entries.Length+CatalogPageSize-1)/CatalogPageSize;
            _catalogPage=Mathf.Clamp(_catalogPage,0,pages-1);
            foreach(var entry in entries.Skip(_catalogPage*CatalogPageSize).Take(CatalogPageSize)) {
                var item=Surface(card);
                Text(item,entry.title,16,true,entry.id==_presetId?_amber:_paper);
                Text(item,entry.settingLabel,13,false,_muted);
                Text(item,entry.spark,14);
                Action(item,entry.id==_presetId?"WYBRANY SCENARIUSZ":"WYBIERZ AKTA",()=>{
                    _presetId=entry.id; _theme=entry.theme; _archiveOpen=false; ShowMenu();
                },entry.id==_presetId);
            }
            if(pages>1) {
                var nav=new VisualElement(); nav.style.flexDirection=FlexDirection.Row; nav.style.flexWrap=Wrap.Wrap; card.Add(nav);
                Action(nav,"‹ POPRZEDNIA",()=>{_catalogPage--; ShowMenu();}).SetEnabled(_catalogPage>0);
                Text(nav,(_catalogPage+1)+" / "+pages,14,true,_amber);
                Action(nav,"NASTĘPNA ›",()=>{_catalogPage++; ShowMenu();}).SetEnabled(_catalogPage+1<pages);
            }
        }
    }
}
