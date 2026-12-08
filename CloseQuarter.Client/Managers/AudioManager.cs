using Silk.NET.OpenAL;
using NLayer;

namespace CloseQuarter.Client.Managers;

public static class AudioManager
{
    private static AL _al = null!;
    private static ALContext _alc = null!;
    private static unsafe Device* _device;
    private static unsafe Context* _context;

    private static readonly object _audioLock = new();

    private static uint _bgmBuffer;
    private static uint _bgmSource;
    private static int _bgmGeneration = 0;

    private static readonly Dictionary<string, uint> _sfxBuffers = new();
    private static readonly List<uint> _activeSfxSources = new();

    public static bool IsInitialized { get; private set; }

    public static unsafe void Initialize()
    {
        try
        {
            _al = AL.GetApi();
            _alc = ALContext.GetApi();

            _device = _alc.OpenDevice("");
            if (_device == null)
            {
                Console.WriteLine("[Audio Error] Could not open OpenAL device.");
                return;
            }

            _context = _alc.CreateContext(_device, null);
            _alc.MakeContextCurrent(_context);

            IsInitialized = true;
            Console.WriteLine("[Audio] OpenAL initialized successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Audio Error] Could not initialize audio module: {ex.Message}");
        }
    }

    public static void PlayBGM(string filePath, float volume = 0.5f)
    {
        if (!IsInitialized) return;

        int currentGen;
        lock (_audioLock)
        {
            _bgmGeneration++;
            currentGen = _bgmGeneration;
            StopBGMInternal();
        }

        string resolvedPath = ResolveAudioPath(filePath);

        Task.Run(() =>
        {
            try
            {
                var audio = AudioLoader.Load(resolvedPath);

                lock (_audioLock)
                {
                    // Dacă între timp s-a cerut altă melodie sau StopBGM(), ignorăm încărcarea veche
                    if (!IsInitialized || currentGen != _bgmGeneration) return;

                    _bgmBuffer = _al.GenBuffer();
                    _bgmSource = _al.GenSource();

                    unsafe
                    {
                        fixed (byte* ptr = audio.Data)
                        {
                            _al.BufferData(_bgmBuffer, audio.Format, ptr, audio.Data.Length, audio.SampleRate);
                        }
                    }

                    _al.SetSourceProperty(_bgmSource, SourceInteger.Buffer, (int)_bgmBuffer);
                    _al.SetSourceProperty(_bgmSource, SourceBoolean.Looping, true);
                    _al.SetSourceProperty(_bgmSource, SourceFloat.Gain, Math.Clamp(volume, 0f, 1f));

                    _al.SourcePlay(_bgmSource);
                    Console.WriteLine($"[Audio] Playing BGM: {resolvedPath}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Audio Error] Error playing BGM: {ex.Message}");
            }
        });
    }

    public static void SetBGMVolume(float volume)
    {
        if (!IsInitialized) return;

        lock (_audioLock)
        {
            if (_bgmSource == 0) return;
            _al.SetSourceProperty(_bgmSource, SourceFloat.Gain, Math.Clamp(volume, 0f, 1f));
        }
    }

    public static void StopBGM()
    {
        if (!IsInitialized) return;

        lock (_audioLock)
        {
            _bgmGeneration++;
            StopBGMInternal();
        }
    }

    private static void StopBGMInternal()
    {
        if (_bgmSource != 0)
        {
            _al.SourceStop(_bgmSource);
            _al.DeleteSource(_bgmSource);
            _bgmSource = 0;
        }

        if (_bgmBuffer != 0)
        {
            _al.DeleteBuffer(_bgmBuffer);
            _bgmBuffer = 0;
        }
    }

    public static void PreloadSFX(string filePath)
    {
        if (!IsInitialized) return;

        try
        {
            string resolvedPath = ResolveAudioPath(filePath);
            lock (_audioLock)
            {
                GetOrLoadSfxBuffer(resolvedPath);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Audio Error] Error preloading SFX: {ex.Message}");
        }
    }

    public static void PlaySFX(string filePath, float volume = 1.0f)
    {
        if (!IsInitialized) return;

        try
        {
            string resolvedPath = ResolveAudioPath(filePath);

            lock (_audioLock)
            {
                CleanupFinishedSfxInternal();
                uint buffer = GetOrLoadSfxBuffer(resolvedPath);

                uint source = _al.GenSource();
                _al.SetSourceProperty(source, SourceInteger.Buffer, (int)buffer);
                _al.SetSourceProperty(source, SourceFloat.Gain, Math.Clamp(volume, 0f, 1f));
                _al.SourcePlay(source);

                _activeSfxSources.Add(source);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Audio Error] Error playing SFX: {ex.Message}");
        }
    }

    private static uint GetOrLoadSfxBuffer(string resolvedPath)
    {
        if (_sfxBuffers.TryGetValue(resolvedPath, out uint existingBuffer))
        {
            return existingBuffer;
        }

        var audio = AudioLoader.Load(resolvedPath);
        uint buffer = _al.GenBuffer();

        unsafe
        {
            fixed (byte* ptr = audio.Data)
            {
                _al.BufferData(buffer, audio.Format, ptr, audio.Data.Length, audio.SampleRate);
            }
        }

        _sfxBuffers[resolvedPath] = buffer;
        return buffer;
    }

    private static void CleanupFinishedSfxInternal()
    {
        for (int i = _activeSfxSources.Count - 1; i >= 0; i--)
        {
            uint src = _activeSfxSources[i];
            _al.GetSourceProperty(src, GetSourceInteger.SourceState, out int state);
            if (state != (int)SourceState.Playing)
            {
                _al.DeleteSource(src);
                _activeSfxSources.RemoveAt(i);
            }
        }
    }

    private static string ResolveAudioPath(string path)
    {
        if (File.Exists(path)) return path;

        string cleanPath = path.Replace("./CloseQuarter.Client/", "")
                               .Replace("CloseQuarter.Client/", "");

        string inBaseDir = Path.Combine(AppContext.BaseDirectory, cleanPath);
        if (File.Exists(inBaseDir)) return inBaseDir;

        string inProjectDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", cleanPath));
        if (File.Exists(inProjectDir)) return inProjectDir;

        return path;
    }

    public static unsafe void Shutdown()
    {
        if (!IsInitialized) return;

        lock (_audioLock)
        {
            _bgmGeneration++;
            StopBGMInternal();

            foreach (var src in _activeSfxSources)
            {
                _al.DeleteSource(src);
            }
            _activeSfxSources.Clear();

            foreach (var buffer in _sfxBuffers.Values)
            {
                _al.DeleteBuffer(buffer);
            }
            _sfxBuffers.Clear();

            _alc.MakeContextCurrent(null);
            _alc.DestroyContext(_context);
            _alc.CloseDevice(_device);

            IsInitialized = false;
        }

        Console.WriteLine("[Audio] OpenAL shut down successfully.");
    }
}

public static class AudioLoader
{
    public record AudioData(byte[] Data, BufferFormat Format, int SampleRate);

    public static AudioData Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"[Audio] Audio file not found: {filePath}");
        }

        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".mp3" => LoadMp3(filePath),
            ".wav" => LoadWav(filePath),
            _ => throw new NotSupportedException($"Unsupported audio format: {ext}")
        };
    }

    private static AudioData LoadMp3(string filePath)
    {
        using var mpegFile = new MpegFile(filePath);

        int channels = mpegFile.Channels;
        int sampleRate = mpegFile.SampleRate;

        int estimatedSamples = (int)(mpegFile.Length / sizeof(float)) + 4096;
        var floatSamples = new List<float>(Math.Max(estimatedSamples, 65536));

        var readBuffer = new float[4096 * channels];
        int samplesRead;

        while ((samplesRead = mpegFile.ReadSamples(readBuffer, 0, readBuffer.Length)) > 0)
        {
            for (int i = 0; i < samplesRead; i++)
            {
                floatSamples.Add(readBuffer[i]);
            }
        }

        byte[] pcmBytes = new byte[floatSamples.Count * 2];
        for (int i = 0; i < floatSamples.Count; i++)
        {
            float clamped = Math.Clamp(floatSamples[i], -1.0f, 1.0f);
            short pcm16 = (short)(clamped * short.MaxValue);
            pcmBytes[i * 2] = (byte)(pcm16 & 0xFF);
            pcmBytes[i * 2 + 1] = (byte)((pcm16 >> 8) & 0xFF);
        }

        BufferFormat format = channels switch
        {
            1 => BufferFormat.Mono16,
            2 => BufferFormat.Stereo16,
            _ => throw new NotSupportedException($"Unsupported MP3 channel count: {channels}")
        };

        return new AudioData(pcmBytes, format, sampleRate);
    }

    private static AudioData LoadWav(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        using var reader = new BinaryReader(stream);

        string riff = new string(reader.ReadChars(4));
        if (riff != "RIFF") throw new InvalidDataException("File is not a valid RIFF format.");

        reader.ReadInt32();
        string wave = new string(reader.ReadChars(4));
        if (wave != "WAVE") throw new InvalidDataException("File is not a valid WAVE format.");

        short channels = 0;
        int sampleRate = 0;
        short bitsPerSample = 0;
        byte[]? audioData = null;

        while (reader.BaseStream.Position < reader.BaseStream.Length)
        {
            string chunkId = new string(reader.ReadChars(4));
            int chunkSize = reader.ReadInt32();

            if (chunkId == "fmt ")
            {
                reader.ReadInt16();
                channels = reader.ReadInt16();
                sampleRate = reader.ReadInt32();
                reader.ReadInt32();
                reader.ReadInt16();
                bitsPerSample = reader.ReadInt16();

                if (chunkSize > 16)
                    reader.ReadBytes(chunkSize - 16);
            }
            else if (chunkId == "data")
            {
                audioData = reader.ReadBytes(chunkSize);
                break;
            }
            else
            {
                reader.ReadBytes(chunkSize);
            }
        }

        if (audioData == null)
            throw new InvalidDataException("Audio data not found in WAV file.");

        BufferFormat format = (channels, bitsPerSample) switch
        {
            (1, 8) => BufferFormat.Mono8,
            (1, 16) => BufferFormat.Mono16,
            (2, 8) => BufferFormat.Stereo8,
            (2, 16) => BufferFormat.Stereo16,
            _ => throw new NotSupportedException($"Unsupported WAV format: {channels} channels, {bitsPerSample} bits per sample.")
        };

        return new AudioData(audioData, format, sampleRate);
    }
}