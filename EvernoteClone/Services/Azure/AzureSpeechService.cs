using System;
using System.Threading.Tasks;
using EvernoteClone.Configuration;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;

namespace EvernoteClone.Services.Azure;

public class AzureSpeechService(AzureSpeechOptions options) : ISpeechService
{
    public async Task<string?> RecognizeAsync()
    {
        if (string.IsNullOrWhiteSpace(options.Key))
            throw new ServiceException("AzureSpeech:Key is not configured.");

        try
        {
            return await RecognizePhraseAsync();
        }
        catch (ApplicationException exception)
        {
            // El SDK lanza ApplicationException, por ejemplo, cuando no hay micrófono.
            throw new ServiceException("Speech recognition is not available. Check the microphone.", exception);
        }
    }

    private async Task<string?> RecognizePhraseAsync()
    {
        var speechConfig = SpeechConfig.FromSubscription(options.Key, options.Region);
        using var audioConfig = AudioConfig.FromDefaultMicrophoneInput();
        using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);

        return GetText(await recognizer.RecognizeOnceAsync());
    }

    private static string? GetText(SpeechRecognitionResult result)
    {
        return result.Reason switch
        {
            ResultReason.RecognizedSpeech => result.Text,
            ResultReason.Canceled => throw new ServiceException("Speech recognition failed. Check the Azure Speech key and region."),
            _ => null
        };
    }
}
