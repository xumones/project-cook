using System;
using System.Collections.Generic;

namespace ProjectCook.Music
{
    public enum MusicLoop
    {
        /// <summary>จบเพลงแล้วไปเพลงถัดไป จบเพลงสุดท้ายกลับไปเพลงแรก</summary>
        All,

        /// <summary>วนเพลงเดิม</summary>
        One
    }

    /// <summary>ตรรกะเล่นเพลงของเครื่องหนึ่งเครื่อง: เพลงไหน เล่นอยู่ไหม วนแบบไหน ไม่ผูกกับฉากและเสียงจริง (MusicSpeaker เป็นคนออกเสียง)</summary>
    public sealed class MusicPlayback
    {
        private readonly IReadOnlyList<DiscSO> discs;
        private DiscSO current;

        /// <summary>เพลง สถานะเล่น หรือการวนเปลี่ยน</summary>
        public event Action Changed;

        /// <summary>discs คือรายการสด เพิ่มแผ่นทีหลังได้</summary>
        public MusicPlayback(IReadOnlyList<DiscSO> discs)
        {
            this.discs = discs;
        }

        public DiscSO Current => current != null ? current : discs.Count > 0 ? discs[0] : null;

        public bool IsPlaying { get; private set; }

        public MusicLoop Loop { get; private set; }

        public bool CanSkip => discs.Count > 1;

        /// <summary>เพิ่มทุกครั้งที่ต้องเริ่มเพลงจากต้น ลำโพงใช้รู้ว่าต้องเริ่มใหม่ แม้เป็นเพลงเดิม</summary>
        public int StartCount { get; private set; }

        public void TogglePlay()
        {
            if (Current == null) return;

            IsPlaying = !IsPlaying;
            Changed?.Invoke();
        }

        /// <summary>เล่นแผ่นที่เลือก แผ่นเดิมที่หยุดอยู่ = เล่นต่อจากเดิม</summary>
        public void Play(DiscSO disc)
        {
            if (disc == null) return;

            IsPlaying = true;
            if (disc == Current) Changed?.Invoke();
            else Start(disc);
        }

        public void Next() => Skip(1);

        public void Previous() => Skip(-1);

        public void SetLoop(MusicLoop loop)
        {
            if (Loop == loop) return;

            Loop = loop;
            Changed?.Invoke();
        }

        /// <summary>เพลงเล่นจบเอง (ไม่ใช่ผู้เล่นกดหยุด)</summary>
        public void HandleTrackEnded() => Start(Loop == MusicLoop.One ? Current : Neighbour(1));

        private void Skip(int direction)
        {
            if (CanSkip) Start(Neighbour(direction));
        }

        private DiscSO Neighbour(int direction)
        {
            int index = 0;
            for (int i = 0; i < discs.Count; i++)
            {
                if (discs[i] == Current) index = i;
            }
            return discs.Count > 0 ? discs[(index + direction + discs.Count) % discs.Count] : null;
        }

        private void Start(DiscSO disc)
        {
            if (disc == null) return;

            current = disc;
            StartCount++;
            Changed?.Invoke();
        }
    }
}
