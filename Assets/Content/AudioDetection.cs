using NUnit.Framework.Internal;
using OpenAI;
using Samples.Whisper;
using TMPro;
using UnityEngine;

public class AudioDetection : MonoBehaviour
{
    [SerializeField] private readonly int maxMessageDuration = 5;
    [SerializeField] private readonly float maxSilenceDuration = 0.75f;

    private readonly string fileName = "output.wav";
    private AudioClip clip;
    [SerializeField] private bool isRecording;
    [SerializeField] private float messageTimer = 5;
    [SerializeField] private float silenceTimer = 0.75f;
    private OpenAIApi openai = new OpenAIApi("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");

    public float loudnessSensibility = 100;
    public float threshold = 0.1f;
    int sampleWindow = 64;

    private AudioClip loudnessClip;
    private AudioClip speechClip;

    int startIndex = 0;
    int endIndex = 0;
    string microphoneName = "";

    public SpriteRenderer micImage;
    public Shower Shower;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartListening();
    }

    // Update is called once per frame
    void Update()
    {
        float loudness = GetLoudnessFromMicrophone() * loudnessSensibility;
        CheckTimer(loudness);

        Color c = micImage.color;
        c.a = isRecording ? 1 : 0;
        micImage.color = c;

        
    }

    public void StartListening()
    {
        MicrophoneToAudioClip();
        messageTimer = maxMessageDuration;
        silenceTimer = maxSilenceDuration;
    }

    public void StopListening()
    {
        Microphone.End(null);
    }

    public void MicrophoneToAudioClip()
    {
        foreach (var device in Microphone.devices)
        {
            Debug.Log("Mic device: " + device);
        }
        microphoneName = Microphone.devices[0];
        loudnessClip = Microphone.Start(
                            deviceName: microphoneName,
                            loop: true,
                            lengthSec: 30,
                            frequency: AudioSettings.outputSampleRate
                        );
    }


    public void CheckTimer(float loudness)
    {
        bool aboveThreshold = loudness >= threshold;
        loudness = aboveThreshold ? loudness : 0;
        int micPos = Microphone.GetPosition(microphoneName);
        if (aboveThreshold)
        {
            if(!isRecording)
            {
                isRecording = true;
                startIndex = micPos;
            }
            silenceTimer = maxSilenceDuration;
        }
        if(isRecording)
        {
            messageTimer -= Time.deltaTime;
            silenceTimer -= !aboveThreshold ? Time.deltaTime : 0;
        }
        if(messageTimer <= 0 || silenceTimer <= 0)
        {
            isRecording = false;
            messageTimer = maxMessageDuration;
            silenceTimer = maxSilenceDuration;
            endIndex = micPos;
            AudioClip speechClip = ExtractClipSegment(loudnessClip, startIndex, endIndex);
            EndRecording(speechClip);
        }
    }

    /// <summary>
    /// Extracts a sub-clip from the looped micClip between startIndex and endIndex.
    /// Handles wrap-around if endIndex < startIndex (e.g., crossing the end of the clip).
    /// Returns a new AudioClip containing only that audio segment.
    /// </summary>
    AudioClip ExtractClipSegment(AudioClip source, int startIndex, int endIndex)
    {
        // If endIndex >= startIndex, we can copy directly. Otherwise, we wrap around.
        int totalSamples = source.samples;
        int channels = source.channels;
        float[] sourceData = new float[totalSamples * channels];
        source.GetData(sourceData, 0); // get all data from the mic clip

        if (endIndex >= startIndex)
        {
            int length = endIndex - startIndex;
            float[] samples = new float[length * channels];
            System.Array.Copy(sourceData, startIndex * channels, samples, 0, length * channels);

            return CreateClipFromSamples(samples, source.frequency, channels);
        }
        else
        {
            // Wrap-around scenario
            int part1Length = (totalSamples - startIndex) * channels;
            float[] part1 = new float[part1Length];
            System.Array.Copy(sourceData, startIndex * channels, part1, 0, part1Length);

            int part2Length = endIndex * channels;
            float[] part2 = new float[part2Length];
            System.Array.Copy(sourceData, 0, part2, 0, part2Length);

            float[] combined = new float[part1Length + part2Length];
            part1.CopyTo(combined, 0);
            part2.CopyTo(combined, part1Length);

            return CreateClipFromSamples(combined, source.frequency, channels);
        }
    }

    /// <summary>
    /// Utility to create an AudioClip from a raw float[] array.
    /// </summary>
    AudioClip CreateClipFromSamples(float[] samples, int frequency, int channels)
    {
        // Create an empty AudioClip and load the samples
        AudioClip newClip = AudioClip.Create(
            name: "SpeechSegment",
            lengthSamples: samples.Length / channels,
            channels: channels,
            frequency: frequency,
            stream: false
        );
        newClip.SetData(samples, 0);
        return newClip;
    }

    private async void EndRecording(AudioClip speechClip)
    {
        Debug.Log("Transcripting...");
        //Microphone.End(null);

        byte[] data = SaveWav.Save(fileName, speechClip);
        var req = new CreateAudioTranscriptionsRequest
        {
            FileData = new FileData() { Data = data, Name = "audio.wav" },
            // File = Application.persistentDataPath + "/" + fileName,
            Model = "whisper-1",
            Language = "en"
        };
        var res = await openai.CreateAudioTranscription(req);
        //message.text = res.Text;
        Debug.Log(res.Text);
        Shower.InterpretUserSpeech(res.Text);
    }
    public float GetLoudnessFromMicrophone()
    {
        return GetLoudnessFromAudioClip(Microphone.GetPosition(Microphone.devices[0]), loudnessClip);
    }

    public float GetLoudnessFromAudioClip(int clipPosition, AudioClip clip)
    {
        int startPosition = clipPosition - sampleWindow;
        if(startPosition < 0 ) 
            return 0;

        float[] waveData = new float[sampleWindow];

        clip.GetData(waveData, startPosition);

        // compute loudness
        float totalLoudness = 0;

        for (int i = 0; i < sampleWindow; i++)
        {
            totalLoudness += Mathf.Abs(waveData[i]);
        }
        return totalLoudness / sampleWindow;

    }
}
