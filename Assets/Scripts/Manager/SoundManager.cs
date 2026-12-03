using System.Collections;
using UnityEngine;
using Zillneuron.Utilities;
using Zillneuron.Blockmates.Services.SignIn;

public class SoundManager :MonoSingleton<SoundManager>
{
    private bool soundOn;
    private bool musicOn;
    private bool musicStarted;
    private bool musicPaused;
    private bool musicPausedForResult;
    private AccountService accountService;

    [SerializeField]
    private AudioSource moveSound;
    [SerializeField]
    private AudioSource buttonSound;
    [SerializeField]
    private AudioSource winSound;
    [SerializeField]
    private AudioSource backgroundMusic;

    public bool SoundOn { get { return soundOn; } }
    public bool MusicOn { get { return musicOn; } }

    protected override void OnInstanceCreated()
    {
        base.OnInstanceCreated();

        // One SoundManager (with its child AudioSources) lives for the whole session.
        // MonoSingleton destroys any duplicate that a later scene load would create.
        DontDestroyOnLoad(transform.root.gameObject);

        if (backgroundMusic != null)
        {
            backgroundMusic.loop = true;
        }

        accountService = AccountService.Instance;
        if (accountService != null)
        {
            accountService.OnSettingsChanged += ApplySettings;
            soundOn = accountService.SoundEnabled;
            musicOn = accountService.MusicEnabled;
        }
    }

    private IEnumerator Start()
    {
        // LoadingView.Start restores the saved profile during the first frame.
        // Waiting one frame applies the saved Music setting before the first note plays.
        yield return null;

        musicStarted = true;
        UpdateMusic();
    }

    private void OnDestroy()
    {
        if (accountService != null)
        {
            accountService.OnSettingsChanged -= ApplySettings;
        }
    }

    public void SwitchSound(bool on)
    {
        if (accountService == null)
        {
            return;
        }

        accountService.SetSoundEnabled(on);
    }

    public void SwitchMusic(bool on)
    {
        if (accountService == null)
        {
            return;
        }

        accountService.SetMusicEnabled(on);
    }

    public void SetMusicPausedForResult(bool paused)
    {
        musicPausedForResult = paused;
        UpdateMusic();
    }

    private void ApplySettings(SettingsData settings)
    {
        soundOn = settings.SoundEnabled;
        if (!soundOn)
        {
            StopSoundEffects();
        }

        musicOn = settings.MusicEnabled;
        UpdateMusic();
    }

    private void UpdateMusic()
    {
        if (!musicStarted || backgroundMusic == null)
        {
            return;
        }

        if (!musicOn || musicPausedForResult)
        {
            if (backgroundMusic.isPlaying)
            {
                backgroundMusic.Pause();
                musicPaused = true;
            }

            return;
        }

        if (backgroundMusic.isPlaying)
        {
            return;
        }

        // Resume from the paused position; start from the beginning only the first time.
        if (musicPaused)
        {
            backgroundMusic.UnPause();
            musicPaused = false;
        }
        else
        {
            backgroundMusic.Play();
        }
    }

    private void StopSoundEffects()
    {
        if (moveSound != null)
        {
            moveSound.Stop();
        }

        if (buttonSound != null)
        {
            buttonSound.Stop();
        }

        if (winSound != null)
        {
            winSound.Stop();
        }
    }

    public void PlayMoveSound()
    {
        if (!soundOn || moveSound == null)
        {
            return;
        }

        moveSound.Play();
    }

    public void StopMoveSound()
    {
        if (moveSound == null)
        {
            return;
        }

        moveSound.Stop();
    }

    public void PlayButtonSound()
    {
        if (!soundOn || buttonSound == null)
        {
            return;
        }

        // PlayOneShot lets quick repeated clicks overlap instead of cutting each other off.
        // A non-clip Audio Generator can't be one-shot, so fall back to Play().
        AudioClip clip = buttonSound.clip;
        if (clip != null)
        {
            buttonSound.PlayOneShot(clip);
        }
        else
        {
            buttonSound.Play();
        }
    }

    public void PlayWinSound()
    {
        if (!soundOn || winSound == null)
        {
            return;
        }

        winSound.Play();
    }
}
