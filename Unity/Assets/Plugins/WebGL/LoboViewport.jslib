mergeInto(LibraryManager.library, {
  LoboWebControlCenterReady: function(page,ax,ay,dx,dy,bx,by,vx,vy,playing,aspect) {
    var d=document.documentElement.dataset;d.loboAudioX=String(ax);d.loboAudioY=String(ay);d.loboDataX=String(dx);d.loboDataY=String(dy);d.loboBackX=String(bx);d.loboBackY=String(by);d.loboVoiceTestX=String(vx);d.loboVoiceTestY=String(vy);d.loboPreparedVoice=playing?"playing":"idle";d.loboControlAspect=String(aspect);d.loboControlPage=String(page);d.loboScene='night-settings';
  },
  LoboWebSettingsTarget: function(x,y,aspect) { var d=document.documentElement.dataset;d.loboSettingsX=String(x);d.loboSettingsY=String(y);d.loboSettingsAspect=String(aspect); },
  LoboWebHomePanelState: function(collapsed,x,y,mascot) { var d=document.documentElement.dataset;d.loboHomeMenuCollapsed=String(collapsed);d.loboHomeToggleX=String(x);d.loboHomeToggleY=String(y);d.loboMascotVisible=String(mascot); },
  LoboWebDeskPanelState: function(collapsed,x,y,aspect) { var d=document.documentElement.dataset;d.loboDeskCollapsed=String(collapsed);d.loboDeskToggleX=String(x);d.loboDeskToggleY=String(y);d.loboDeskAspect=String(aspect); },
  LoboWebTouchCapable: function(){return (navigator.maxTouchPoints>0||(window.matchMedia&&window.matchMedia('(pointer:coarse)').matches))?1:0;},
  LoboWebAdventureTouch: function(mx,my,mr,lx,ly,lr,yaw,touch,aspect) {
    var d=document.documentElement.dataset;
    d.loboAdventureMoveX=String(mx);d.loboAdventureMoveY=String(my);d.loboAdventureMoveRadius=String(mr);
    d.loboAdventureLookX=String(lx);d.loboAdventureLookY=String(ly);d.loboAdventureLookRadius=String(lr);
    d.loboAdventureYaw=String(yaw);d.loboAdventureTouch=String(touch);d.loboAdventureTouchAspect=String(aspect);
  },
  LoboWebAdventureResume: function(x,y) { var d=document.documentElement.dataset;d.loboAdventureResumeX=String(x);d.loboAdventureResumeY=String(y); },
  LoboWebAdventureStart: function(x,y) { var d=document.documentElement.dataset;d.loboAdventureStartX=String(x);d.loboAdventureStartY=String(y); },
  LoboWebAdventureFrame: function(x,y,z,ex,ey,models,focus,entrance,estateClues) { var d=document.documentElement.dataset;d.loboAdventurePlayerX=String(x);d.loboAdventurePlayerY=String(y);d.loboAdventurePlayerZ=String(z);d.loboAdventureExitX=String(ex);d.loboAdventureExitY=String(ey);d.loboAdventureModels=String(models);d.loboAdventureFocus=UTF8ToString(focus);d.loboAdventureEntrance=String(entrance);d.loboEstateClues=String(estateClues); },
  LoboWebAdventureHud: function(mb,pt,ix,iy,combat,modal,expanded,tx,ty,action) {
    var d=document.documentElement.dataset;
    d.loboAdventureMissionBottom=String(mb);d.loboAdventurePromptTop=String(pt);
    d.loboAdventureInteractX=String(ix);d.loboAdventureInteractY=String(iy);
    d.loboAdventureCombat=String(combat);d.loboAdventureModal=String(modal);
    d.loboAdventureTaskExpanded=String(expanded);d.loboAdventureTaskX=String(tx);d.loboAdventureTaskY=String(ty);
    d.loboAdventureAction=UTF8ToString(action);
  },
  LoboWebAdventureMap: function(open,mx,my,ox,oy,cx,cy,rx,ry,selection) {
    var d=document.documentElement.dataset;d.loboAdventureAtlas=String(open);d.loboAdventureMapX=String(mx);d.loboAdventureMapY=String(my);
    d.loboAdventureMapObjectiveX=String(ox);d.loboAdventureMapObjectiveY=String(oy);d.loboAdventureMapCloseX=String(cx);d.loboAdventureMapCloseY=String(cy);
    d.loboAdventureMapClearX=String(rx);d.loboAdventureMapClearY=String(ry);d.loboAdventureMapSelection=UTF8ToString(selection);
  },
  LoboWebAdventureFilm: function(mode,x,y,music,scuffle,playing) {var d=document.documentElement.dataset;d.loboAdventureFilm=UTF8ToString(mode);d.loboAdventureFilmSkipX=String(x);d.loboAdventureFilmSkipY=String(y);d.loboAdventureParkMusic=String(music);d.loboAdventureParkScuffle=String(scuffle);d.loboAdventureAccordionPlaying=String(playing);},
  LoboWebAdventureDog: function(x,y,z,scent,tx,ty) {var d=document.documentElement.dataset;d.loboAdventureDogX=String(x);d.loboAdventureDogY=String(y);d.loboAdventureDogZ=String(z);d.loboAdventureDogScent=UTF8ToString(scent);d.loboAdventureGuideX=String(tx);d.loboAdventureGuideY=String(ty);},
  LoboWebAdventureDialogue: function(ax,ay,cx,cy,ux,uy) {var d=document.documentElement.dataset;d.loboAdventureUndoX=String(ux);d.loboAdventureUndoY=String(uy);d.loboAdventureAnswerX=String(ax);d.loboAdventureAnswerY=String(ay);d.loboAdventureCloseX=String(cx);d.loboAdventureCloseY=String(cy);},
  LoboWebAdventureTarget: function(x,y) { var d=document.documentElement.dataset;d.loboAdventureX=String(x);d.loboAdventureY=String(y); },
  LoboWebIntroMedia: function(prepared,playing,seconds) { var d=document.documentElement.dataset;d.loboIntroPrepared=String(prepared);d.loboIntroPlaying=String(playing);d.loboIntroSeconds=String(seconds); },
  LoboWebSceneReady: function(state,x,y) {
    var root=document.documentElement;
    root.dataset.loboVisibleX=String(x);
    root.dataset.loboVisibleY=String(y);
    root.dataset.loboScene=UTF8ToString(state);
  },
  LoboDeviceVoice: function (ptr, volume, speed, allowNetwork) {
    try { window.loboSpeakPolish(UTF8ToString(ptr),volume,speed,allowNetwork===1,allowNetwork===2); } catch (_) {}
  },
  LoboAdventureHasRecording: function (ptr) {
    try { return window.loboHasAdventureRecording(UTF8ToString(ptr)) ? 1 : 0; } catch (_) { return 0; }
  },
  LoboDeviceVoiceStatus: function (allowNetwork) {
    try { return window.loboPolishVoiceStatus(!!allowNetwork); } catch (_) { return 0; }
  },
  LoboResizeSurface: function(mode) {
    try {return window.loboResizeSurface && window.loboResizeSurface(mode) ? 1 : 0;} catch (_) {return 0;}
  },
  LoboPulse: function() {
    try {if (typeof navigator.vibrate === "function") navigator.vibrate(32);} catch (_) {}
  },
  LoboWebRenderScale: function () {
    var canvas=document.querySelector("#unity-canvas");var rect=canvas&&canvas.getBoundingClientRect();var measured=rect&&rect.width>0?canvas.width/rect.width:0;return Number.isFinite(measured)&&measured>0?measured:(window.loboRenderScale||1);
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
