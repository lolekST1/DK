mergeInto(LibraryManager.library, {
  // Browsers fetch their list of voices only once somebody asks for it.
  DKVoices: function () {
    if (window.speechSynthesis) speechSynthesis.getVoices();
  },

  DKSpeaking: function () {
    return window.speechSynthesis && speechSynthesis.speaking ? 1 : 0;
  },

  DKSay: function (textPointer, languagePointer) {
    if (!window.speechSynthesis) return;
    var language = UTF8ToString(languagePointer);
    var said = new SpeechSynthesisUtterance(UTF8ToString(textPointer));
    said.lang = language;
    said.rate = 0.95;

    // Zofia sounds far more natural than the rest, but only Edge has her and she speaks through the internet.
    // Otherwise one that is installed in the system, which starts at once and works offline.
    var fitting = speechSynthesis.getVoices().filter(function (v) { return v.lang.slice(0, 2).toLowerCase() === language.slice(0, 2); });
    var voice = (navigator.onLine && fitting.find(function (v) { return /Zofia.*Natural/.test(v.name); }))
      || fitting.find(function (v) { return v.localService && v.default; }) || fitting.find(function (v) { return v.localService; }) || fitting[0];
    if (voice) said.voice = voice;

    // Kept, because Chrome falls silent halfway when the sentence is garbage collected.
    window.dkSaid = said;
    speechSynthesis.cancel();
    speechSynthesis.speak(said);
  }
});
