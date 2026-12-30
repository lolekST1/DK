mergeInto(LibraryManager.library, {
  // Browsers fetch their list of voices only once somebody asks for it.
  DKVoices: function () {
    if (window.speechSynthesis) speechSynthesis.getVoices();
  },

  DKSay: function (textPointer, languagePointer, volume) {
    if (!window.speechSynthesis) return;
    var language = UTF8ToString(languagePointer);
    var said = new SpeechSynthesisUtterance(UTF8ToString(textPointer));
    said.lang = language;
    said.volume = volume;
    said.rate = 0.95;

    // One that is installed in the system starts at once and works without the internet.
    var fitting = speechSynthesis.getVoices().filter(function (v) { return v.lang.slice(0, 2).toLowerCase() === language.slice(0, 2); });
    var voice = fitting.find(function (v) { return v.localService && v.default; }) || fitting.find(function (v) { return v.localService; }) || fitting[0];
    if (voice) said.voice = voice;

    // Kept, because Chrome falls silent halfway when the sentence is garbage collected.
    window.dkSaid = said;
    speechSynthesis.cancel();
    speechSynthesis.speak(said);
  }
});
