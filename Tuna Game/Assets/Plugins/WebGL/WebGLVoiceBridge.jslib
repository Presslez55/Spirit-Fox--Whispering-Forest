mergeInto(LibraryManager.library, {
  WebGLVoice_Start: function (langCode) {
    try {
      if (!window.__tunaWebGLVoice) {
        window.__tunaWebGLVoice = {
          active: false,
          micReady: 0,
          pending: 0,
          stream: null,
          audioCtx: null,
          analyser: null,
          dataArray: null,
          recognition: null,
          lang: 'id-ID',
          cmdQueue: [],
          lastCmdText: '',
          lastCmdTime: 0,
          resumeHooked: false
        };
      }

      var state = window.__tunaWebGLVoice;
      state.lang = (langCode === 1) ? 'en-US' : 'id-ID';
      state.active = true;

      if (!state.resumeHooked) {
        state.resumeHooked = true;
        var resumeFn = function () {
          try {
            if (state.audioCtx && state.audioCtx.state === 'suspended') {
              state.audioCtx.resume();
            }
          } catch (e) {}
        };
        window.addEventListener('pointerdown', resumeFn, false);
        window.addEventListener('keydown', resumeFn, false);
      }

      if (!state.stream && navigator.mediaDevices && navigator.mediaDevices.getUserMedia) {
        state.pending = 1;
        navigator.mediaDevices.getUserMedia({ audio: true, video: false }).then(function (stream) {
          state.pending = 0;
          if (!state.active) {
            try {
              var tracks = stream.getTracks();
              for (var i = 0; i < tracks.length; i++) tracks[i].stop();
            } catch (e) {}
            return;
          }
          state.stream = stream;
          var AudioCtx = window.AudioContext || window.webkitAudioContext;
          if (AudioCtx) {
            state.audioCtx = new AudioCtx();
            var source = state.audioCtx.createMediaStreamSource(stream);
            state.analyser = state.audioCtx.createAnalyser();
            state.analyser.fftSize = 256;
            source.connect(state.analyser);
            state.dataArray = new Uint8Array(state.analyser.fftSize);
            if (state.audioCtx.state === 'suspended') {
              try { state.audioCtx.resume(); } catch (e) {}
            }
          }
          state.micReady = 1;
        }).catch(function () {
          state.pending = 0;
          state.micReady = 0;
        });
      }

      var SpeechRec = window.SpeechRecognition || window.webkitSpeechRecognition;
      if (SpeechRec && !state.recognition) {
        var keywords = [
          { w: 'kanan', id: 1 }, { w: 'maju', id: 2 }, { w: 'jalan', id: 3 },
          { w: 'right', id: 4 }, { w: 'go', id: 5 }, { w: 'forward', id: 6 },
          { w: 'kiri', id: 7 }, { w: 'mundur', id: 8 }, { w: 'left', id: 9 }, { w: 'back', id: 10 },
          { w: 'lompat', id: 11 }, { w: 'loncat', id: 12 }, { w: 'jump', id: 13 }, { w: 'up', id: 14 },
          { w: 'tunduk', id: 15 }, { w: 'jongkok', id: 16 }, { w: 'sembunyi', id: 17 },
          { w: 'crouch', id: 18 }, { w: 'down', id: 19 }, { w: 'hide', id: 20 },
          { w: 'berdiri', id: 21 }, { w: 'stand', id: 22 },
          { w: 'berhenti', id: 23 }, { w: 'diam', id: 24 }, { w: 'stop', id: 25 }, { w: 'hold', id: 26 }
        ];

        var rec = new SpeechRec();
        rec.continuous = true;
        rec.interimResults = true;
        rec.maxAlternatives = 3;
        rec.lang = state.lang;

        rec.onresult = function (event) {
          if (!state.active) return;
          try {
            var now = Date.now();
            for (var i = event.resultIndex; i < event.results.length; i++) {
              var res = event.results[i];
              var matched = false;
              for (var a = 0; a < res.length && !matched; a++) {
                var alt = res[a];
                var transcript = (alt.transcript || '').toLowerCase().trim();
                if (!transcript) continue;
                var words = transcript.split(/\s+/);
                for (var wi = words.length - 1; wi >= 0 && !matched; wi--) {
                  var word = words[wi].replace(/[^a-z]/g, '');
                  for (var k = 0; k < keywords.length; k++) {
                    if (word === keywords[k].w) {
                      if (state.lastCmdText === word && (now - state.lastCmdTime) < 450) {
                        matched = true;
                        break;
                      }
                      state.lastCmdText = word;
                      state.lastCmdTime = now;
                      var conf = (typeof alt.confidence === 'number' && alt.confidence > 0) ? alt.confidence : 0.78;
                      if (state.cmdQueue.length < 16) {
                        state.cmdQueue.push({ id: keywords[k].id, conf: conf });
                      }
                      matched = true;
                      break;
                    }
                  }
                }
              }
            }
          } catch (e) {}
        };

        rec.onerror = function (ev) {
          if (ev && (ev.error === 'not-allowed' || ev.error === 'service-not-allowed')) {
            state.active = false;
          }
        };

        rec.onend = function () {
          if (state.active && state.recognition === rec) {
            setTimeout(function () {
              if (state.active && state.recognition === rec) {
                try {
                  rec.lang = state.lang;
                  rec.start();
                } catch (e) {}
              }
            }, 300);
          }
        };

        state.recognition = rec;
        try {
          rec.start();
        } catch (e) {}
      }
    } catch (e) {}
  },

  WebGLVoice_SetLanguage: function (langCode) {
    if (window.__tunaWebGLVoice) {
      window.__tunaWebGLVoice.lang = (langCode === 1) ? 'en-US' : 'id-ID';
      if (window.__tunaWebGLVoice.recognition) {
        try {
          window.__tunaWebGLVoice.recognition.lang = window.__tunaWebGLVoice.lang;
        } catch (e) {}
      }
    }
  },

  WebGLVoice_IsMicReady: function () {
    return (window.__tunaWebGLVoice && window.__tunaWebGLVoice.micReady) ? 1 : 0;
  },

  WebGLVoice_IsPendingPermission: function () {
    return (window.__tunaWebGLVoice && window.__tunaWebGLVoice.pending) ? 1 : 0;
  },

  WebGLVoice_GetRms: function () {
    var state = window.__tunaWebGLVoice;
    if (!state || !state.micReady || !state.analyser || !state.dataArray) return 0.0;
    try {
      if (state.audioCtx && state.audioCtx.state === 'suspended') {
        return 0.0;
      }
      state.analyser.getByteTimeDomainData(state.dataArray);
      var sum = 0.0;
      var len = state.dataArray.length;
      for (var i = 0; i < len; i++) {
        var norm = (state.dataArray[i] - 128.0) / 128.0;
        sum += norm * norm;
      }
      return Math.sqrt(sum / len);
    } catch (e) {
      return 0.0;
    }
  },

  WebGLVoice_PopCommandCode: function () {
    var state = window.__tunaWebGLVoice;
    if (!state || !state.cmdQueue || state.cmdQueue.length === 0) return 0;
    var item = state.cmdQueue.shift();
    var pct = Math.max(1, Math.min(100, Math.round((item.conf || 0.78) * 100)));
    return (item.id * 1000) + pct;
  },

  WebGLVoice_Stop: function () {
    var state = window.__tunaWebGLVoice;
    if (!state) return;
    state.active = false;
    state.micReady = 0;
    state.pending = 0;
    state.cmdQueue = [];
    if (state.recognition) {
      try { state.recognition.stop(); } catch (e) {}
      state.recognition = null;
    }
    if (state.stream) {
      try {
        var tracks = state.stream.getTracks();
        for (var i = 0; i < tracks.length; i++) tracks[i].stop();
      } catch (e) {}
      state.stream = null;
    }
    if (state.audioCtx) {
      try { state.audioCtx.close(); } catch (e) {}
      state.audioCtx = null;
    }
    state.analyser = null;
    state.dataArray = null;
  }
});
