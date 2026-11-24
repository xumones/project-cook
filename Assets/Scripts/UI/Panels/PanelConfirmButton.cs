using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectCook.UI
{
    /// <summary>ปุ่มยืนยันใน panel ของที่เก็บ (กล่องให้ของ: ให้) ซ่อนตัวเองถ้าที่เก็บที่เปิดไม่ได้ขอปุ่มยืนยัน</summary>
    // หน้าจอกระเป๋าเป็นคนผูกว่ากดแล้วทำอะไร panel ไม่ต้องรู้จักเจ้าของที่เก็บ
    [RequireComponent(typeof(Button))]
    public class PanelConfirmButton : MonoBehaviour
    {
        private Action pressed;

        private void Awake() => GetComponent<Button>().onClick.AddListener(() => pressed?.Invoke());

        public void Bind(Action onPressed)
        {
            pressed = onPressed;
            gameObject.SetActive(onPressed != null);
        }
    }
}
