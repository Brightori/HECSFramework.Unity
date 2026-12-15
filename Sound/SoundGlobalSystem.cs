using System;
using System.Collections.Generic;
using Commands;
using Components;
using DG.Tweening;
using HECSFramework.Core;
using HECSFramework.Unity;
using UnityEngine;
using UnityEngine.Audio;

namespace Systems
{
    [Serializable, BluePrint]
    [Documentation(Doc.Audio, Doc.Global, Doc.HECS, "Default sound solution for HECS, its all about 2d sound on this moment")]
    public sealed partial class SoundGlobalSystem : BaseSystem, ISoundGlobalSystem, IHaveActor, IUpdatable,
        IReactGlobalCommand<PlaySoundCommand>,
        IReactGlobalCommand<StopSoundCommand>,
        IReactGlobalCommand<UpdateSoundOptionsCommand>,
        IReactGlobalCommand<ChangeVolumeCommand>,
        IReactGlobalCommand<CrossfadeMusicCommand>,
        IRequestProvider<float, GetMusicLeftCommand>
    {
        private const float PendingStartSeconds = 2f;
        private const float CrossfadeOutOnPlaySound = 1f;

        [SerializeField] private AudioMixerGroup audioMixerGroup;

        public SoundVolumeComponent volumeComponent;

        private HECSList<SoundSourceContainer> soundSources = new HECSList<SoundSourceContainer>(32);

        private bool isDirty;

        public Actor Actor { get; set; }

        public override void InitSystem()
        {
            volumeComponent = EntityManager.GetSingleComponent<SoundVolumeComponent>();

            Actor.TryGetComponents<AudioSource>(out var soundSources);

            if (soundSources != null)
            {
                foreach (var s in soundSources)
                    this.soundSources.Add(new SoundSourceContainer(s));
            }
            else
                Debug.LogAssertion("нет аудио сорсов у актора глобальной аудио системы");

            SetupSoundGroup();

            if (Actor.TryGetComponent(out DefaultMusicMonoComponent defaultMusicMonoComponent))
            {
                CommandGlobalReact(new PlaySoundCommand { AudioType = SoundType.Music, IsRepeatable = true, Clip = defaultMusicMonoComponent.AudioClip, Owner = this.Owner.GUID });
            }
        }

        void SetupSoundGroup()
        {
            foreach (var go in soundSources)
                go.AudioSource.loop = false;
        }

        private void PlaySound(PlaySoundCommand playAudioCommand)
        {
            if (!volumeComponent.IsSoundOn)
                return;

            if (playAudioCommand.Clip == null)
                return;

            if (playAudioCommand.AudioType == SoundType.Music)
            {
                PlayMusic(playAudioCommand);
                return;
            }

            for (int i = 0; i < soundSources.Count; i++)
            {
                SoundSourceContainer soundSource = soundSources[i];

                if (!soundSource.IsBusy && !soundSource.IsPending && !soundSource.OnCrossfade)
                {
                    var source = soundSource.AudioSource;
                    soundSource.IsRepeatable = playAudioCommand.IsRepeatable;
                    soundSource.IsBusy = true;
                    soundSource.Owner = playAudioCommand.Owner;
                    soundSource.AudioType = playAudioCommand.AudioType;

                    source.volume = volumeComponent.SoundVolume * volumeComponent.MasterVolume;
                    source.clip = playAudioCommand.Clip;
                    source.loop = playAudioCommand.IsRepeatable;
                    source.Play();

                    soundSources[i] = soundSource;
                    return;
                }
            }
        }

        private void PlayMusic(PlaySoundCommand playAudioCommand)
        {
            for (int i = 0; i < soundSources.Count; i++)
            {
                ref SoundSourceContainer soundSource = ref soundSources[i];

                if (soundSource.AudioType == SoundType.Music)
                {
                    if (soundSource.IsCrossfadeMusic)
                        soundSource.CrossfadeTo(0f, CrossfadeOutOnPlaySound);
                    else
                        soundSource.StopFade();
                }
            }

            if (playAudioCommand.IsRepeatable)
            {
                StopFromSource(playAudioCommand.Owner, playAudioCommand.Clip);
            }

            for (int i = 0; i < soundSources.Count; i++)
            {
                ref SoundSourceContainer soundSource = ref soundSources[i];

                if (!soundSource.IsBusy && !soundSource.IsPending && !soundSource.OnFade && !soundSource.OnCrossfade)
                {
                    var source = soundSource.AudioSource;
                    soundSource.IsRepeatable = playAudioCommand.IsRepeatable;
                    soundSource.IsBusy = true;
                    soundSource.Owner = playAudioCommand.Owner;
                    soundSource.AudioType = playAudioCommand.AudioType;
                    source.clip = playAudioCommand.Clip;
                    source.loop = playAudioCommand.IsRepeatable;
                    source.volume = volumeComponent.MusicVolume * volumeComponent.MasterVolume;
                    source.Play();
                    isDirty = true;
                    return;
                }
            }
        }

        public void CommandGlobalReact(CrossfadeMusicCommand command)
        {
            if (IsDisposed)
                return;

            var seconds = Mathf.Max(0f, command.Seconds);
            var canPlay = command.Clip != null && volumeComponent.IsSoundOn;
            SoundSourceContainer kept = null;

            for (int i = 0; i < soundSources.Count; i++)
            {
                var source = soundSources[i];

                if (source.AudioType != SoundType.Music || source.Owner != command.Owner || source.AudioSource.clip == null || source.OnFade)
                    continue;

                var sounds = source.AudioSource.isPlaying || source.IsPending;

                if (canPlay && kept == null && sounds && source.AudioSource.clip == command.Clip)
                {
                    kept = source;
                    source.IsRepeatable = command.IsRepeatable;
                    source.AudioSource.loop = command.IsRepeatable;
                    source.CrossfadeTo(1f, seconds);
                }
                else if (sounds)
                {
                    source.CrossfadeTo(0f, seconds);
                }
                else
                {
                    source.Stop();
                }
            }

            isDirty = true;

            if (!canPlay || kept != null)
                return;

            for (int i = 0; i < soundSources.Count; i++)
            {
                var source = soundSources[i];

                if (source.IsBusy || source.IsPending || source.OnFade || source.OnCrossfade)
                    continue;

                var audio = source.AudioSource;
                source.IsBusy = true;
                source.IsCrossfadeMusic = true;
                source.IsRepeatable = command.IsRepeatable;
                source.Owner = command.Owner;
                source.AudioType = SoundType.Music;
                source.Weight = seconds > 0f ? 0f : 1f;
                source.CrossfadeTo(1f, seconds);
                audio.clip = command.Clip;
                audio.loop = command.IsRepeatable;
                source.UpdateVolume(volumeComponent);
                audio.Play();
                source.StartAt = Mathf.Clamp(command.StartAt, 0f, Mathf.Max(0f, command.Clip.length - 0.05f));
                source.PendingUntil = Time.unscaledTime + PendingStartSeconds;

                if (source.StartAt > 0f)
                    audio.time = source.StartAt;

                return;
            }

            Debug.LogError($"[SoundGlobalSystem] no free AudioSource for the music {command.Clip.name}: add sources to the sound actor");
        }

        public float Request(GetMusicLeftCommand command)
        {
            for (int i = 0; i < soundSources.Count; i++)
            {
                var source = soundSources[i];
                var audio = source.AudioSource;

                if (source.AudioType != SoundType.Music || source.Owner != command.Owner || audio.clip == null)
                    continue;

                if (source.OnFade || (source.OnCrossfade && source.WeightTarget <= 0f))
                    continue;

                if (audio.isPlaying)
                    return audio.loop ? float.PositiveInfinity : Mathf.Max(0f, audio.clip.length - audio.time);

                if (source.IsPending)
                    return audio.loop ? float.PositiveInfinity : Mathf.Max(0f, audio.clip.length - source.StartAt);
            }

            return 0f;
        }

        public void StopAllFromSource(Guid owner)
        {
            for (int i = 0; i < soundSources.Count; i++)
            {
                soundSources.Data[i].StopFade();
            }
        }

        public void StopFromSource(Guid owner, AudioClip sound)
        {
            for (int i = 0; i < soundSources.Count; i++)
            {
                ref var soundSource = ref soundSources[i];

                if (soundSource.Owner == owner && soundSource.AudioSource.clip == sound)
                {
                    soundSource.StopFade();
                    return;
                }
            }
        }


        public void CommandGlobalReact(PlaySoundCommand command)
        {
            if (IsDisposed)
                return;

            PlaySound(command);
        }

        public void CommandGlobalReact(StopSoundCommand command)
        {
            if (IsDisposed)
                return;

            StopFromSource(command.Owner, command.Clip);
        }

        public override void Dispose()
        {
            base.Dispose();

            if (!EntityManager.IsAlive)
                return;

            foreach (var s in soundSources.ToArray())
            {
                if (s.AudioTween != null)
                    DOTween.Kill(s.AudioTween);

                s.AudioSource.Stop();
            }

            DOTween.KillAll();
        }

        public void CommandGlobalReact(UpdateSoundOptionsCommand command)
        {
            volumeComponent.IsSoundOn = command.IsSoundOn;
        }

        public void CommandGlobalReact(ChangeVolumeCommand command)
        {
            switch (command.VolumeType)
            {
                case VolumeType.Master:
                    volumeComponent.MasterVolume = command.Volume;
                    break;
                case VolumeType.Sound:
                    volumeComponent.SoundVolume = command.Volume;
                    break;
                case VolumeType.Music:
                    volumeComponent.MusicVolume = command.Volume;
                    break;
            }

            foreach (var s in soundSources)
            {
                s.UpdateVolume(volumeComponent);
            }
        }

        public void UpdateLocal()
        {
            if (!isDirty)
                return;

            isDirty = false;

            for (var i = 0; i < soundSources.Count; i++)
            {
                var s = soundSources[i];

                if (s.OnCrossfade)
                {
                    if (s.StepCrossfade(Time.unscaledDeltaTime, volumeComponent))
                        isDirty = true;

                    continue;
                }

                if (s.OnFade)
                {
                    s.Progress -= Time.deltaTime;
                    s.AudioSource.volume = Mathf.Lerp(s.AudioSource.volume, 0f, s.Progress);

                    if (s.Progress < 0f)
                    {
                        s.Stop();
                    }
                    else
                    {
                        isDirty = true;
                    }
                }
            }
        }
    }

    public class SoundSourceContainer
    {
        public AudioSource AudioSource;
        public Guid Owner;
        public SoundType AudioType;
        public Tween AudioTween;

        public bool IsRepeatable;
        public bool OnFade;
        public float Progress;

        public bool OnCrossfade;
        public bool IsCrossfadeMusic;
        public float Weight = 1f;
        public float WeightTarget = 1f;
        public float WeightSeconds;
        public float StartAt;
        public float PendingUntil;

        private bool isBusy;

        public bool IsBusy { get => isBusy && AudioSource.isPlaying; set => isBusy = value; }

        public bool IsPending => isBusy && !AudioSource.isPlaying && Time.unscaledTime < PendingUntil;

        public SoundSourceContainer(AudioSource audioSource)
        {
            AudioSource = audioSource;
        }

        public void StopFade()
        {
            Progress = 1;
            OnFade = true;
        }

        public void CrossfadeTo(float target, float seconds)
        {
            WeightTarget = target;
            WeightSeconds = Mathf.Max(0f, seconds);
            OnCrossfade = true;

            if (WeightSeconds <= 0f)
                Weight = target;
        }

        public bool StepCrossfade(float deltaTime, SoundVolumeComponent volumeComponent)
        {
            var step = WeightSeconds > 0f ? Mathf.Max(0f, deltaTime) / WeightSeconds : 1f;
            Weight = Mathf.MoveTowards(Weight, WeightTarget, step);
            UpdateVolume(volumeComponent);

            if (!Mathf.Approximately(Weight, WeightTarget))
                return true;

            OnCrossfade = false;

            if (WeightTarget <= 0f)
                Stop();

            return false;
        }

        public void Stop()
        {
            OnCrossfade = false;
            IsCrossfadeMusic = false;
            Weight = 1f;
            WeightTarget = 1f;
            StartAt = 0f;
            PendingUntil = 0f;
            AudioSource.Stop();
            AudioSource.clip = null;
            Owner = Guid.Empty;
            isBusy = false;
            IsRepeatable = false;
            AudioType = SoundType.Sound;
            AudioSource.loop = false;
            OnFade = false;
        }

        public override bool Equals(object obj)
        {
            return obj is SoundSourceContainer container &&
                   EqualityComparer<AudioSource>.Default.Equals(AudioSource, container.AudioSource) &&
                   Owner.Equals(container.Owner) &&
                   AudioType == container.AudioType;
        }

        public void UpdateVolume(SoundVolumeComponent volumeComponent)
        {
            switch (AudioType)
            {
                case SoundType.Sound:
                    AudioSource.volume = volumeComponent.SoundVolume * volumeComponent.MasterVolume;
                    break;
                case SoundType.Music:
                    AudioSource.volume = volumeComponent.MusicVolume * volumeComponent.MasterVolume * Weight;
                    break;
            }
        }

        public override int GetHashCode()
        {
            int hashCode = 1844660361;
            hashCode = hashCode * -1521134295 + EqualityComparer<AudioSource>.Default.GetHashCode(AudioSource);
            hashCode = hashCode * -1521134295 + Owner.GetHashCode();
            hashCode = hashCode * -1521134295 + AudioType.GetHashCode();
            return hashCode;
        }
    }

    public enum SoundType
    {
        Sound = 0,
        Music = 1,
    }


    public interface ISoundGlobalSystem : ISystem { }
}