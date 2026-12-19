namespace PokerKing.Services.Audio
{
    /// <summary>
    /// Global music and sound effect controls.
    /// </summary>
    public interface IAudioService
    {
        bool MusicEnabled { get; set; }
        bool SfxEnabled { get; set; }

        void PlayBGM(string clipKey, bool loop = true);
        void StopBGM();
        void PlaySFX(string clipKey);
    }
}
