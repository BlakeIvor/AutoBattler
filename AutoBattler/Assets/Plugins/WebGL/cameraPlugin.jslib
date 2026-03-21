mergeInto(LibraryManager.library, {
  WebGL_OpenCamera: function() {
    if (typeof document === 'undefined') return;
    if (document.getElementById('unityCameraPanel')) {
      document.getElementById('unityCameraPanel').style.display = 'flex';
      return;
    }

    var panel = document.createElement('div');
    panel.id = 'unityCameraPanel';
    panel.style.position = 'absolute';
    panel.style.left = '0px';
    panel.style.top = '0px';
    panel.style.width = '100%';
    panel.style.height = '100%';
    panel.style.zIndex = '100000';
    panel.style.display = 'flex';
    panel.style.justifyContent = 'center';
    panel.style.alignItems = 'center';
    panel.style.background = 'rgba(0,0,0,0.2)';

    var video = document.createElement('video');
    video.id = 'unityCameraVideo';
    video.style.maxWidth = '100%';
    video.style.maxHeight = '100%';
    video.style.objectFit = 'cover';
    video.setAttribute('playsinline', '');
    video.setAttribute('autoplay', '');
    video.setAttribute('muted', '');

    panel.appendChild(video);

    var closeBtn = document.createElement('button');
    closeBtn.id = 'unityCameraCloseBtn';
    closeBtn.innerHTML = 'Close';
    closeBtn.style.position = 'absolute';
    closeBtn.style.top = '10px';
    closeBtn.style.right = '10px';
    closeBtn.style.padding = '8px 12px';
    closeBtn.style.fontSize = '16px';
    closeBtn.style.zIndex = '100001';
    panel.appendChild(closeBtn);

    closeBtn.onclick = function() {
      var el = document.getElementById('unityCameraPanel');
      if (el) el.parentNode.removeChild(el);
      if (window._unityCameraStream) {
        try { window._unityCameraStream.getTracks().forEach(function(t){ t.stop(); }); } catch(e){}
        window._unityCameraStream = null;
      }
      // stop any QR scanner
      if (window._unityQRInterval) { clearInterval(window._unityQRInterval); window._unityQRInterval = null; }
    };

    document.body.appendChild(panel);

    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      console.error('getUserMedia not supported by this browser.');
      return;
    }

    navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: 'environment' } }, audio: false })
      .then(function(stream) {
        window._unityCameraStream = stream;
        try {
          video.srcObject = stream;
        } catch (e) {
          video.src = window.URL.createObjectURL(stream);
        }
        video.play().catch(function(){});
      })
      .catch(function(err) {
        console.error('Error opening camera: ', err);
      });
  },

  WebGL_CloseCamera: function() {
    var el = document.getElementById('unityCameraPanel');
    if (el) el.parentNode.removeChild(el);
    if (window._unityCameraStream) {
      try { window._unityCameraStream.getTracks().forEach(function(t){ t.stop(); }); } catch(e){}
      window._unityCameraStream = null;
    }
    if (window._unityQRInterval) { clearInterval(window._unityQRInterval); window._unityQRInterval = null; }
    window._unityQRCallback = null;
  },

  // Start QR scanner: passes result to Unity via SendMessage(gameObjectName, methodName, data)
  WebGL_StartQRScanner: function(gameObjectNamePtr, methodNamePtr) {
    // Use UTF8ToString directly (Module.UTF8ToString is not always available in Unity WebGL loader)
    var gameObjectName = (typeof UTF8ToString === 'function') ? UTF8ToString(gameObjectNamePtr) : (Module && typeof Module.UTF8ToString === 'function' ? Module.UTF8ToString(gameObjectNamePtr) : '');
    var methodName = (typeof UTF8ToString === 'function') ? UTF8ToString(methodNamePtr) : (Module && typeof Module.UTF8ToString === 'function' ? Module.UTF8ToString(methodNamePtr) : '');

    // helper: robust SendMessage wrapper for different loader setups
    function _sendMessage(go, method, data) {
      try {
        if (typeof window.SendMessage === 'function') { window.SendMessage(go, method, data); return true; }
        if (typeof SendMessage === 'function') { SendMessage(go, method, data); return true; }
        if (window.unityInstance && typeof window.unityInstance.SendMessage === 'function') { window.unityInstance.SendMessage(go, method, data); return true; }
        if (typeof Module !== 'undefined') {
          if (typeof Module.SendMessage === 'function') { Module.SendMessage(go, method, data); return true; }
          if (Module.unityInstance && typeof Module.unityInstance.SendMessage === 'function') { Module.unityInstance.SendMessage(go, method, data); return true; }
        }
      } catch (e) { /* ignore */ }
      console.warn('SendMessage not available to forward QR result to Unity.');
      return false;
    }

    // helper: close overlay and cleanup
    function _closeOverlay() {
      var el = document.getElementById('unityCameraPanel');
      if (el) el.parentNode.removeChild(el);
      if (window._unityCameraStream) {
        try { window._unityCameraStream.getTracks().forEach(function(t){ t.stop(); }); } catch(e){}
        window._unityCameraStream = null;
      }
      if (window._unityQRInterval) { clearInterval(window._unityQRInterval); window._unityQRInterval = null; }
      window._unityQRCallback = null;
    }

    // Ensure video element is present or create minimal one (not visible)
    var video = document.getElementById('unityCameraVideo');
    if (!video) {
      video = document.createElement('video');
      video.id = 'unityCameraVideo';
      video.setAttribute('playsinline', '');
      video.setAttribute('autoplay', '');
      video.setAttribute('muted', '');
      video.style.display = 'none';
      document.body.appendChild(video);
    }

    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      console.error('getUserMedia not supported by this browser.');
      return;
    }

    // Save callback info
    window._unityQRCallback = { gameObjectName: gameObjectName, methodName: methodName };

    navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: 'environment' } }, audio: false })
      .then(function(stream) {
        window._unityCameraStream = stream;
        try { video.srcObject = stream; } catch(e) { video.src = window.URL.createObjectURL(stream); }
        video.play().catch(function(){});

        // Start scanning loop after video plays
        var canvas = document.createElement('canvas');
        var ctx = canvas.getContext('2d');

        function tryDetectWithBarcodeAPI() {
          try {
            if (!('BarcodeDetector' in window)) return false;
            var detector = new BarcodeDetector({formats: ['qr_code']});
            window._unityQRInterval = setInterval(function() {
              detector.detect(video).then(function(barcodes) {
                if (barcodes && barcodes.length > 0) {
                  var value = barcodes[0].rawValue || (barcodes[0].rawData && barcodes[0].rawData.toString());
                  if (value) {
                    // send to Unity via wrapper
                    try { _sendMessage(window._unityQRCallback.gameObjectName, window._unityQRCallback.methodName, value); } catch (e) { console.warn('SendMessage wrapper failed', e); }
                    // close overlay and cleanup after any detection
                    _closeOverlay();
                  }
                }
              }).catch(function(err){});
            }, 500);
            return true;
          } catch(e) { return false; }
        }

        function loadJsQRAndScan() {
          // load jsQR from CDN if not already loaded
          function startLoop() {
            window._unityQRInterval = setInterval(function() {
              if (video.readyState !== video.HAVE_ENOUGH_DATA) return;
              canvas.width = video.videoWidth;
              canvas.height = video.videoHeight;
              ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
              var imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
              if (typeof window.jsQR === 'function') {
                var code = window.jsQR(imageData.data, imageData.width, imageData.height);
                if (code && code.data) {
                  try { _sendMessage(window._unityQRCallback.gameObjectName, window._unityQRCallback.methodName, code.data); } catch (e) { console.warn('SendMessage wrapper failed', e); }
                  // close overlay and cleanup after any detection
                  _closeOverlay();
                }
              }
            }, 300);
          }

          if (typeof window.jsQR === 'function') { startLoop(); return; }

          var script = document.createElement('script');
          script.src = 'https://unpkg.com/jsqr/dist/jsQR.js';
          script.onload = function() { startLoop(); };
          script.onerror = function() { console.error('Failed to load jsQR fallback script.'); };
          document.head.appendChild(script);
        }

        // Try BarcodeDetector first, fallback to jsQR
        if (!tryDetectWithBarcodeAPI()) {
          loadJsQRAndScan();
        }

      })
      .catch(function(err) {
        console.error('Error opening camera for QR scanning: ', err);
      });
  },

  WebGL_StopQRScanner: function() {
    if (window._unityQRInterval) { clearInterval(window._unityQRInterval); window._unityQRInterval = null; }
    window._unityQRCallback = null;
    if (window._unityCameraStream) {
      try { window._unityCameraStream.getTracks().forEach(function(t){ t.stop(); }); } catch(e){}
      window._unityCameraStream = null;
    }
  }

});