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
  }
});