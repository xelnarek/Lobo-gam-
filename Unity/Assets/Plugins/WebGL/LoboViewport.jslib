mergeInto(LibraryManager.library, {
  LoboWebControlCenterReady: function(page,ax,ay,dx,dy,bx,by,vx,vy,playing,aspect) {
    var d=document.documentElement.dataset;d.loboAudioX=String(ax);d.loboAudioY=String(ay);d.loboDataX=String(dx);d.loboDataY=String(dy);d.loboBackX=String(bx);d.loboBackY=String(by);d.loboVoiceTestX=String(vx);d.loboVoiceTestY=String(vy);d.loboPreparedVoice=playing?"playing":"idle";d.loboControlAspect=String(aspect);d.loboControlPage=String(page);d.loboScene='night-settings';
  },
  LoboWebSettingsTarget: function(x,y,aspect) { var d=document.documentElement.dataset;d.loboSettingsX=String(x);d.loboSettingsY=String(y);d.loboSettingsAspect=String(aspect); },
  LoboWebSceneReady: function(state,x,y) {
    var root=document.documentElement;
    root.dataset.loboVisibleX=String(x);
    root.dataset.loboVisibleY=String(y);
    root.dataset.loboScene=UTF8ToString(state);
  },
  LoboDeviceVoice: function (ptr, volume, speed, allowNetwork) {
    try { window.loboSpeakPolish(UTF8ToString(ptr),volume,speed,!!allowNetwork); } catch (_) {}
  },
  LoboDeviceVoiceStatus: function (allowNetwork) {
    try { return window.loboPolishVoiceStatus(!!allowNetwork); } catch (_) { return 0; }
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
