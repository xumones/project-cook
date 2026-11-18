using System;
using System.Collections.Generic;

namespace ProjectCook.Core
{
    /// <summary>โหมดที่ซ้อนกันตามเจ้าของ เจ้าของละหนึ่งชั้น ชั้นที่เข้าทีหลังอยู่บนสุด ไม่มีชั้นเลย = เดินสำรวจ</summary>
    public sealed class ModeStack
    {
        private struct Layer
        {
            public UnityEngine.Object Owner;

            // จดชื่อไว้ตอนเข้า หลังเจ้าของถูกทำลายอ่านชื่อไม่ได้แล้ว
            public string OwnerName;
            public GameMode Mode;
        }

        private readonly List<Layer> layers = new List<Layer>();

        public GameMode Current => layers.Count > 0 ? layers[layers.Count - 1].Mode : GameMode.Exploring;

        public bool Contains(GameMode mode)
        {
            foreach (Layer layer in layers)
            {
                if (layer.Mode == mode) return true;
            }
            return false;
        }

        /// <summary>เข้าโหมดเป็นชั้นบนสุด ถ้าเจ้าของมีชั้นอยู่แล้วจะถูกแทนที่</summary>
        public void Enter(UnityEngine.Object owner, GameMode mode)
        {
            Exit(owner);
            layers.Add(new Layer { Owner = owner, OwnerName = owner != null ? owner.name : "(none)", Mode = mode });
        }

        /// <summary>ออกจากชั้นของเจ้าของไม่ว่าจะอยู่ชั้นไหน false = เจ้าของไม่มีชั้นอยู่</summary>
        public bool Exit(UnityEngine.Object owner)
        {
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                if (layers[i].Owner != owner) continue;

                layers.RemoveAt(i);
                return true;
            }
            return false;
        }

        /// <summary>มีชั้นที่เจ้าของถูกทำลายไปแล้วโดยไม่ได้ออกไหม</summary>
        public bool HasDestroyedOwner
        {
            get
            {
                foreach (Layer layer in layers)
                {
                    // Unity ถือว่าวัตถุที่ถูกทำลายแล้วเท่ากับ null
                    if (layer.Owner == null) return true;
                }
                return false;
            }
        }

        /// <summary>ตัดชั้นของเจ้าของที่ถูกทำลายไปแล้วโดยไม่ได้ออก คืนจำนวนชั้นที่ตัด</summary>
        public int RemoveDestroyed(Action<string, GameMode> onRemoved)
        {
            int removed = 0;
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                if (layers[i].Owner != null) continue;

                onRemoved?.Invoke(layers[i].OwnerName, layers[i].Mode);
                layers.RemoveAt(i);
                removed++;
            }
            return removed;
        }
    }
}
