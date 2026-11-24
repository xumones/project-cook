using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.Core;
using ProjectCook.Inventory;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>หน้าจอกระเป๋า: เปิด/ปิด เข้าโหมดกระเป๋า ปลดล็อกเมาส์ วาดใหม่เมื่อของเปลี่ยน และส่งที่เก็บที่ขอเปิด (ตู้) ไปเป็น panel บนพื้นที่ panel</summary>
    // การจัดวาง panel เป็นงานของ PanelWorkspace ตัวนี้แค่เปิดปิดและผูกข้อมูล
    public class InventoryScreen : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Action เปิดหน้าต่าง (World/OpenInventory)")]
        [SerializeField] private InputActionReference openAction;

        [Tooltip("Action ปิดหน้าต่าง (Menu/Close)")]
        [SerializeField] private InputActionReference closeAction;

        [Header("Panels")]
        [SerializeField] private PanelWorkspace workspace;

        [Tooltip("panel ของที่เก็บที่ไม่ได้ส่ง prefab ของตัวเองมา (PanelView + StorageView)")]
        [SerializeField] private GameObject defaultContainerPanel;

        [Header("Views")]
        [SerializeField] private HandSlotView[] hands;
        [SerializeField] private BagSlotView bagSlot;
        [SerializeField] private StorageView bodyView;
        [SerializeField] private StorageView bagView;

        [SerializeField] private ItemDragController dragController;
        [SerializeField] private ContextMenuView contextMenu;

        [Tooltip("ระยะมือของผู้เล่น มีจุดวางที่เอื้อมถึงในภาพ = เปิดหน้าต่างมุมมอง")]
        [SerializeField] private PlayerReach playerReach;

        /// <summary>เมนูคลิกขวาที่ช่อง ตาราง และหัว panel ในหน้าจอนี้ใช้ร่วมกัน</summary>
        public ContextMenuView ContextMenu => contextMenu;

        // แคชไว้ตอน subscribe เพราะตอนหยุดเกม Instance อาจคืน null ก่อน OnDestroy
        private PlayerInventory inventory;
        private EquipmentManager equipment;

        // ที่เก็บที่เปิดคู่กันรอบล่าสุด null = เปิดแค่กระเป๋า
        private ItemStorage container;

        // ตารางใน panel ของที่เก็บที่เปิดอยู่
        private StorageView containerView;

        // คำขอที่เปิดหน้าต่างอยู่ ล้างตอนปิด
        private StorageWindow window;

        private bool isOpen;

        private void Start()
        {
            inventory = PlayerInventory.Instance;
            if (inventory != null)
            {
                inventory.Storage.Changed += RefreshIfOpen;
            }

            equipment = EquipmentManager.Instance;
            if (equipment != null)
            {
                equipment.HandsChanged += RefreshIfOpen;
            }

            ItemStorage.OpenRequested += Open;
            workspace.CloseRequested += HandlePanelClose;

            // สร้างตารางไว้ตั้งแต่ต้น ตอนเปิดครั้งแรกเลย์เอาต์จะได้เข้าที่แล้ว
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.Storage.Changed -= RefreshIfOpen;
            if (equipment != null) equipment.HandsChanged -= RefreshIfOpen;
            ItemStorage.OpenRequested -= Open;
            workspace.CloseRequested -= HandlePanelClose;
            SetContainer(null);
        }

        private void Update()
        {
            // ปุ่มเปิดอยู่ในชุด World (เดินและในสถานี) ปุ่มปิด (Tab/Esc) อยู่ในชุด Menu ที่เปิดเฉพาะตอนหน้าต่างอยู่บนสุด
            // ปุ่มปิดปิดเมนูคลิกขวาก่อน กดอีกครั้งจึงปิดหน้าต่าง
            if (!isOpen && openAction.WasPressedThisFrame()) Open(default);
            else if (isOpen && closeAction.WasPressedThisFrame() && contextMenu.IsOpen) contextMenu.Close();
            else if (isOpen && closeAction.WasPressedThisFrame()) Close();
        }

        private void Open(StorageWindow request)
        {
            window = request;
            SetContainer(request.Storage);
            isOpen = true;
            GameModeManager.Instance.Enter(this, GameMode.Inventory);
            CursorManager.RequestUnlock(this);

            workspace.gameObject.SetActive(true);
            // เช็กตอนเปิดครั้งเดียว ระหว่างเปิดกระเป๋าผู้เล่นเดินและหันกล้องไม่ได้ ภาพจึงไม่เปลี่ยน
            if (playerReach != null && playerReach.AnyReachable(Camera.main)) workspace.OpenView();
            OpenContainerView(request);
            Refresh();
        }

        private void OpenContainerView(StorageWindow request)
        {
            containerView = null;
            if (request.Storage == null) return;

            PanelView panel = workspace.OpenContext(request.PanelPrefab != null ? request.PanelPrefab : defaultContainerPanel, request.Title);
            containerView = panel.GetComponentInChildren<StorageView>(true);

            // ปุ่มให้ของ: แสดงเฉพาะที่เก็บที่ขอปุ่มยืนยัน
            PanelConfirmButton confirm = panel.GetComponentInChildren<PanelConfirmButton>(true);
            if (confirm != null) confirm.Bind(request.Confirm != null ? Confirm : null);
        }

        private void HandlePanelClose(PanelView panel)
        {
            // panel ของที่เก็บที่เปิดอยู่คือหน้าต่างนั้น ปิด panel = ปิดหน้าต่าง
            if (isOpen && panel == workspace.ContextPanel) Close();
        }

        private void Confirm()
        {
            if (!isOpen) return;

            window.Confirm?.Invoke();
            Close();
        }

        private void SetContainer(ItemStorage next)
        {
            if (container != null) container.Changed -= RefreshIfOpen;
            container = next;
            if (container != null) container.Changed += RefreshIfOpen;
            dragController.SetOpenContainer(container);
        }

        private void Close()
        {
            // แผงจะถูกปิดระหว่างลาก ทำให้ไม่มี EndDrag มาเก็บเงาให้
            dragController.Cancel();
            contextMenu.Close();
            isOpen = false;
            workspace.CloseContext();
            workspace.CloseView();
            workspace.gameObject.SetActive(false);
            containerView = null;
            CursorManager.ReleaseUnlock(this);
            GameModeManager.Instance.Exit(this);

            // แจ้งหลังออกจากโหมดกระเป๋าแล้ว เจ้าของหน้าต่างจะได้เริ่มอย่างอื่นต่อได้ทันที (เช่น กลับไปคุย)
            Action closed = window.Closed;
            window = default;
            closed?.Invoke();
        }

        private void RefreshIfOpen()
        {
            if (isOpen) Refresh();
        }

        private void Refresh()
        {
            foreach (HandSlotView hand in hands) hand.Refresh();
            bagSlot.Refresh();

            if (container != null && containerView != null) containerView.Show(container, container.Grids);

            if (inventory == null) return;
            bodyView.Show(inventory.Storage, inventory.BodyGrids);
            bagView.Show(inventory.Storage, inventory.BagGrids);
        }
    }
}
