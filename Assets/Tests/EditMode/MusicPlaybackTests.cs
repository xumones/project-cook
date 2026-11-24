using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ProjectCook.Music;

namespace ProjectCook.Tests
{
    public class MusicPlaybackTests
    {
        private readonly List<DiscSO> discs = new List<DiscSO>();

        [TearDown]
        public void TearDown()
        {
            foreach (DiscSO disc in discs) Object.DestroyImmediate(disc);
            discs.Clear();
        }

        private MusicPlayback Create(int count)
        {
            for (int i = 0; i < count; i++) discs.Add(ScriptableObject.CreateInstance<DiscSO>());
            return new MusicPlayback(discs);
        }

        [Test]
        public void NoDiscs_NothingPlays()
        {
            MusicPlayback playback = Create(0);
            playback.TogglePlay();
            playback.Next();

            Assert.IsNull(playback.Current);
            Assert.IsFalse(playback.IsPlaying);
        }

        [Test]
        public void Skip_WrapsBothWays_AndKeepsPlayState()
        {
            MusicPlayback playback = Create(2);
            playback.Previous();

            Assert.AreSame(discs[1], playback.Current);
            Assert.IsFalse(playback.IsPlaying);

            playback.TogglePlay();
            playback.Next();
            Assert.AreSame(discs[0], playback.Current);
            Assert.IsTrue(playback.IsPlaying);
        }

        [Test]
        public void TrackEnded_LoopAll_GoesToNext_SingleDiscRestarts()
        {
            MusicPlayback playback = Create(1);
            int starts = playback.StartCount;
            playback.HandleTrackEnded();

            Assert.AreSame(discs[0], playback.Current);
            Assert.Greater(playback.StartCount, starts);

            discs.Add(ScriptableObject.CreateInstance<DiscSO>());
            playback.HandleTrackEnded();
            Assert.AreSame(discs[1], playback.Current);
        }

        [Test]
        public void TrackEnded_LoopOne_RestartsSameDisc()
        {
            MusicPlayback playback = Create(2);
            playback.SetLoop(MusicLoop.One);
            int starts = playback.StartCount;
            playback.HandleTrackEnded();

            Assert.AreSame(discs[0], playback.Current);
            Assert.AreEqual(starts + 1, playback.StartCount);
        }

        [Test]
        public void Play_PickedDisc_StartsIt_SameDiscResumesWithoutRestart()
        {
            MusicPlayback playback = Create(2);
            playback.Play(discs[1]);

            Assert.AreSame(discs[1], playback.Current);
            Assert.IsTrue(playback.IsPlaying);

            playback.TogglePlay();
            int starts = playback.StartCount;
            playback.Play(discs[1]);
            Assert.IsTrue(playback.IsPlaying);
            Assert.AreEqual(starts, playback.StartCount);
        }

        [Test]
        public void NewDisc_DoesNotChangeTheCurrentOne()
        {
            MusicPlayback playback = Create(2);
            playback.Next();
            DiscSO current = playback.Current;
            discs.Insert(0, ScriptableObject.CreateInstance<DiscSO>());

            Assert.AreSame(current, playback.Current);
        }
    }
}
