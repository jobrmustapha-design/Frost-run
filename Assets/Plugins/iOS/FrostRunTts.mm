// =============================================================================
// FROST RUN — FrostRunTts.mm  (V3 réactions vocales, iOS)
// Pont AVSpeechSynthesizer : synthèse vocale native iOS, 100 % hors-ligne,
// aucune donnée envoyée. Appelé depuis NativeTts.cs via DllImport
// "__Internal". Ne peut être compilé/testé que sur Mac/Xcode ou appareil
// iOS : voir docs/VOICE.md pour la vérification à faire au premier build.
// =============================================================================
#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *FrostRunSynthesizer(void)
{
    static AVSpeechSynthesizer *synth = nil;
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        synth = [[AVSpeechSynthesizer alloc] init];
    });
    return synth;
}

// Voix installée pour la langue ("fr-FR" / "en-US"), nil si absente.
// Repli sur la langue de base ("fr") si la variante régionale manque.
static AVSpeechSynthesisVoice *FrostRunVoiceForLanguage(NSString *languageTag)
{
    if (languageTag.length == 0) return nil;
    AVSpeechSynthesisVoice *voice =
        [AVSpeechSynthesisVoice voiceWithLanguage:languageTag];
    if (voice != nil) return voice;
    NSString *base = [[languageTag componentsSeparatedByString:@"-"] firstObject];
    for (AVSpeechSynthesisVoice *candidate in
         [AVSpeechSynthesisVoice speechVoices])
    {
        if ([candidate.language hasPrefix:base]) return candidate;
    }
    return nil;
}

extern "C" {

// 1 si une voix existe (langue précise, ou n'importe laquelle si NULL).
int FrostRunTts_IsAvailable(const char *languageTag)
{
    if (languageTag == NULL)
        return [AVSpeechSynthesisVoice speechVoices].count > 0 ? 1 : 0;
    NSString *tag = [NSString stringWithUTF8String:languageTag];
    return FrostRunVoiceForLanguage(tag) != nil ? 1 : 0;
}

// pitch/rate relatifs (1 = neutre, profils héros côté C#), volume 0..1.
void FrostRunTts_Speak(const char *text, const char *languageTag,
                       float pitch, float rate, float volume)
{
    if (text == NULL) return;
    NSString *string = [NSString stringWithUTF8String:text];
    if (string.length == 0) return;
    NSString *tag = languageTag != NULL
        ? [NSString stringWithUTF8String:languageTag] : @"fr-FR";
    AVSpeechSynthesisVoice *voice = FrostRunVoiceForLanguage(tag);
    if (voice == nil) return; // langue absente : texte animé seul côté jeu

    AVSpeechUtterance *utterance =
        [AVSpeechUtterance speechUtteranceWithString:string];
    utterance.voice = voice;
    // pitchMultiplier : 0.5 (grave) .. 2.0 (aigu), 1 = neutre.
    utterance.pitchMultiplier = MIN(2.0f, MAX(0.5f, pitch));
    // rate iOS : 0..1, débit par défaut 0.5 ; notre rate est un facteur.
    float iosRate = AVSpeechUtteranceDefaultSpeechRate * MAX(0.5f, MIN(1.6f, rate));
    utterance.rate = MIN(AVSpeechUtteranceMaximumSpeechRate,
                         MAX(AVSpeechUtteranceMinimumSpeechRate, iosRate));
    utterance.volume = MIN(1.0f, MAX(0.0f, volume));

    AVSpeechSynthesizer *synth = FrostRunSynthesizer();
    // VoiceGate (C#) gère déjà file et priorités : on coupe l'ancienne.
    if (synth.isSpeaking)
        [synth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    [synth speakUtterance:utterance];
}

void FrostRunTts_Stop(void)
{
    AVSpeechSynthesizer *synth = FrostRunSynthesizer();
    if (synth.isSpeaking)
        [synth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
}

int FrostRunTts_IsSpeaking(void)
{
    return FrostRunSynthesizer().isSpeaking ? 1 : 0;
}

} // extern "C"
