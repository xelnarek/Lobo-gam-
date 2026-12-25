mergeInto(LibraryManager.library, {
  LoboWebSceneReady: function(state,x,y) {
    var root=document.documentElement;
    root.dataset.loboScene=UTF8ToString(state);
    root.dataset.loboVisibleX=String(x);
    root.dataset.loboVisibleY=String(y);
  },
  LoboDeviceVoice: function (ptr, volume, speed) {
    try {
      var voice = window.speechSynthesis;
      if (!voice) return;
      voice.cancel();
      var text = UTF8ToString(ptr);
      if (!text || !volume) return;
      var polish = voice.getVoices().find(function(v){ return v.localService && /^pl(-|$)/i.test(v.lang); });
      if (!polish) return;
      var line = new SpeechSynthesisUtterance(text);
      line.voice = polish; line.lang = "pl-PL"; line.volume = volume; line.rate = speed;
      voice.speak(line);
    } catch (_) {}
  },
  LoboWebRenderScale: function () {
    return window.loboRenderScale || 1;
  },
  LoboWebResolutionMode: function () {
    return window.loboResolutionMode || 0;
  },
  LoboSaveWebResolutionMode: function(mode) {
    try {
      if(mode<0 || mode>3 || mode!==Math.floor(mode)) return 0;
      window.localStorage.setItem('lobo.renderMode',String(mode));
      return 1;
    } catch (_) { return 0; }
  },
  LoboRestartWebPlayer: function () { window.location.reload(); },
  LoboOpenRoomInvite: function (codePtr) {
    try { return window.loboOpenRoomInvite(UTF8ToString(codePtr)) ? 1 : 0; }
    catch (_) { return 0; }
  }
});
