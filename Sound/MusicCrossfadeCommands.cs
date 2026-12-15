using System;
using HECSFramework.Core;
using UnityEngine;

namespace Commands
{
    [Documentation(Doc.Audio, "Smoothly changes the music of Owner: the music Owner plays now fades to silence and Clip fades in from silence over Seconds of real time (not scaled by Time.timeScale). Clip null - the music of Owner only fades out. StartAt - the second of Clip to start from. If Clip of Owner still sounds (fading out), that source fades back in from where it is instead of a second copy. Received by SoundGlobalSystem; PlaySoundCommand is not changed by it")]
    public struct CrossfadeMusicCommand : IGlobalCommand
    {
        public Guid Owner;
        public AudioClip Clip;
        public bool IsRepeatable;
        public float Seconds;
        public float StartAt;
    }

    [Documentation(Doc.Audio, Doc.Request, "Request: how many seconds the music of Owner still plays - float.PositiveInfinity for a looped clip, 0 when nothing of Owner plays or it is fading out. Answered by SoundGlobalSystem")]
    public struct GetMusicLeftCommand : ICommand
    {
        public Guid Owner;
    }
}
