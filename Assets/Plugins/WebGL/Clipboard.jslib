mergeInto(LibraryManager.library, {
  // 0 is still trying, 1 done, 2 refused with the text up for copying by hand, 3 that window closed again.
  DKCopied: function () { return window.dkCopied || 0; },

  DKCopy: function (textPointer, hintPointer, closePointer) {
    var text = UTF8ToString(textPointer), hint = UTF8ToString(hintPointer), close = UTF8ToString(closePointer);
    window.dkCopied = 0;

    function byHand() {
      window.dkCopied = 2;
      var page = document.createElement('div');
      page.style.cssText = 'position:fixed;inset:0;z-index:9999;display:flex;flex-direction:column;gap:12px;align-items:center;justify-content:center;background:rgba(0,0,0,.85);color:#e6d9c2;font:18px sans-serif';
      var line = document.createElement('div');
      line.textContent = hint;
      var area = document.createElement('textarea');
      area.readOnly = true;
      area.value = text;
      area.style.cssText = 'width:80%;height:70%;font:14px monospace';
      var button = document.createElement('button');
      button.textContent = close;
      button.style.cssText = 'font-size:18px;padding:8px 24px';
      button.onclick = function () {
        page.remove();
        window.dkCopied = 3;
      };
      page.append(line, area, button);
      // In full screen only what is inside the game's own element can be seen.
      (document.fullscreenElement && document.fullscreenElement.tagName !== 'CANVAS' ? document.fullscreenElement : document.body).append(page);
      area.focus();
      area.select();
    }

    if (!navigator.clipboard) byHand();
    else navigator.clipboard.writeText(text).then(function () { window.dkCopied = 1; }, byHand);
  }
});
