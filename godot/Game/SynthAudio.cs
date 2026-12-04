#nullable enable
using Godot;
using System;

namespace ProjectMenagerie.Game;

/// <summary>
/// 100% offline procedural PCM audio synthesizer using Godot AudioStreamGenerator.
/// Zero external audio files or network calls.
/// </summary>
public partial class SynthAudio : Node
{
    private AudioStreamPlayer _player = null!;
    private AudioStreamGenerator _gen = null!;
    private AudioStreamGeneratorPlayback? _playback;
    private const float MixRate = 22050f;

    public override void _Ready()
    {
        _gen = new AudioStreamGenerator { MixRate = MixRate, BufferLength = 0.25f };
        _player = new AudioStreamPlayer { Stream = _gen };
        AddChild(_player);
        _player.Play();
        _playback = _player.GetStreamPlayback() as AudioStreamGeneratorPlayback;
    }

    public void PlayTap(float volume) => PlayTone(520f, 580f, 0.06f, volume * 0.25f);
    public void PlayHit(float volume) => PlayTone(220f, 110f, 0.11f, volume * 0.35f);
    public void PlaySummon(float volume) => PlayTone(440f, 880f, 0.18f, volume * 0.30f);
    public void PlayHatch(float volume) => PlayTone(523f, 784f, 0.18f, volume * 0.30f);
    public void PlayVictory(float volume) => PlayTone(392f, 659f, 0.22f, volume * 0.35f);

    private void PlayTone(float freqStart, float freqEnd, float durationSec, float amp)
    {
        if (amp <= 0.01f || _playback == null) return;
        int frames = Math.Min(_playback.GetFramesAvailable(), (int)(MixRate * durationSec));
        if (frames <= 0) return;

        double phase = 0.0;
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)frames;
            float freq = Mathf.Lerp(freqStart, freqEnd, t);
            float env = 1.0f - t;
            float sample = (float)Math.Sin(phase * Math.Tau) * env * amp;
            _playback.PushFrame(new Vector2(sample, sample));
            phase += freq / MixRate;
        }
    }
}
