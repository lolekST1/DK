mergeInto(LibraryManager.library, {
  // Holds the newest report until the tab is hidden or closed, which the game itself is told of too late.
  DKMail: function (toPointer, idPointer, reportPointer, now) {
    var id = UTF8ToString(idPointer);

    if (!window.dkPost) {
      window.dkPost = function () {
        var mail = window.dkMail;
        if (!mail || mail.sent === mail.report) return;
        // Whoever tries a build at home is not a player.
        var to = /^(localhost|127\.0\.0\.1)$/.test(location.hostname) ? '/report' : mail.to;
        if (navigator.sendBeacon && navigator.sendBeacon(to, new URLSearchParams({ id: mail.id, report: mail.report }))) mail.sent = mail.report;
      };
      document.addEventListener('visibilitychange', function () { if (document.hidden) window.dkPost(); });
      window.addEventListener('pagehide', function () { window.dkPost(); });
    }

    var last = window.dkMail;
    if (last && last.id !== id) window.dkPost();
    window.dkMail = { to: UTF8ToString(toPointer), id: id, report: UTF8ToString(reportPointer), sent: last && last.id === id ? last.sent : null };
    if (now) window.dkPost();
  },

  DKMailForget: function () { window.dkMail = null; }
});
