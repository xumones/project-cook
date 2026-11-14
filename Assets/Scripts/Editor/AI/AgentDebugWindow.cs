using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using ProjectCook.AI;

namespace ProjectCook.Editor
{
    /// <summary>หน้าต่าง debug ของ AI: ดูตัวละครทีละตัวแบบละเอียดทุกชั้น เครื่องมือทดสอบ และเส้นในฉาก</summary>
    // อ่านจาก AgentDebugSnapshot อย่างเดียว เครื่องมือมีผลเฉพาะตอนเล่น ไม่แก้ไฟล์ asset และไม่แตะ Time.timeScale
    public class AgentDebugWindow : EditorWindow
    {
        private static readonly float[] TimeScales = { 0f, 1f, 2f, 5f };
        private static readonly string[] TimeScaleLabels = { "Pause", "x1", "x2", "x5" };
        private static readonly Color MistakeColor = new Color(1f, 0.6f, 0.2f);

        private readonly AgentDebugSnapshot snapshot = new AgentDebugSnapshot();
        private readonly List<AgentBrain> agents = new List<AgentBrain>();
        private AgentBrain agent;
        private bool ready;
        private bool pinned;
        private Vector2 scroll;
        private GUIStyle mistakeStyle;
        private GUIStyle summaryStyle;

        private bool showBody = true;
        private bool showDecide = true;
        private bool showPlan = true;
        private bool showBeliefs = true;
        private bool showHistory = true;
        private bool showTools = true;

        [MenuItem("Window/Project Cook/Agent Debug")]
        private static void Open() => GetWindow<AgentDebugWindow>("Agent Debug");

        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawScene;
            Selection.selectionChanged += FollowSelection;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            Selection.selectionChanged -= FollowSelection;
        }

        // วาดใหม่ 10 ครั้งต่อวินาที พอสำหรับอ่านค่าโดยไม่ทำให้ editor ช้า
        private void OnInspectorUpdate()
        {
            if (!Application.isPlaying) return;

            Repaint();
            SceneView.RepaintAll();
        }

        private void FollowSelection()
        {
            if (pinned || Selection.activeGameObject == null) return;

            AgentBrain selected = Selection.activeGameObject.GetComponentInParent<AgentBrain>();
            if (selected == null) return;

            agent = selected;
            Repaint();
        }

        // เริ่มเล่นใหม่แล้วตัวที่เลือกไว้หายไป ดูจากที่เลือกอยู่ก่อน ถ้าไม่มีและในฉากมีอยู่ตัวเดียวก็ใช้ตัวนั้น
        private void PickDefaultAgent()
        {
            if (agent != null) return;

            GameObject selected = Selection.activeGameObject;
            if (selected != null) agent = selected.GetComponentInParent<AgentBrain>();
            if (agent == null && agents.Count == 1) agent = agents[0];
        }

        private void OnGUI()
        {
            mistakeStyle ??= new GUIStyle(EditorStyles.label) { normal = { textColor = MistakeColor } };
            summaryStyle ??= new GUIStyle(EditorStyles.helpBox) { fontSize = 13, wordWrap = true, padding = new RectOffset(8, 8, 6, 6) };

            // IMGUI วาดสองรอบ (จัดวางแล้ววาดจริง) จำนวนแถวต้องเท่ากันทั้งสองรอบ จึงดึงข้อมูลใหม่เฉพาะตอนจัดวาง
            if (Event.current.type == EventType.Layout) Refresh();

            DrawToolbar();
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode to see an agent's state.", MessageType.Info);
                return;
            }
            if (!ready)
            {
                EditorGUILayout.HelpBox("Select a character with an Agent Brain in the Hierarchy, or pick one above. Agents in a hidden scene are paused.", MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField(snapshot.Summary, summaryStyle);
            DrawBody();
            DrawDecide();
            DrawPlan();
            DrawBeliefs();
            DrawHistory();
            DrawTools();
            EditorGUILayout.EndScrollView();
        }

        private void Refresh()
        {
            agents.Clear();
            if (Application.isPlaying) agents.AddRange(FindObjectsByType<AgentBrain>(FindObjectsSortMode.InstanceID));
            PickDefaultAgent();

            ready = Application.isPlaying && agent != null && agent.isActiveAndEnabled;
            if (ready) snapshot.Capture(agent);
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                string[] names = new string[agents.Count];
                for (int i = 0; i < agents.Count; i++) names[i] = agents[i].name;

                int current = agents.IndexOf(agent);
                int picked = EditorGUILayout.Popup(current, names, EditorStyles.toolbarPopup, GUILayout.Width(160));
                if (picked != current && picked >= 0) agent = agents[picked];

                pinned = GUILayout.Toggle(pinned, new GUIContent("Pin", "Keep showing this agent when the selection changes"), EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(!Application.isPlaying))
                {
                    GUILayout.Label("AI time", EditorStyles.miniLabel);
                    int scaleIndex = System.Array.IndexOf(TimeScales, AITime.Scale);
                    int chosen = GUILayout.Toolbar(scaleIndex, TimeScaleLabels, EditorStyles.toolbarButton);
                    if (chosen != scaleIndex) AITime.Scale = TimeScales[chosen];
                }
            }
        }

        private void DrawBody()
        {
            showBody = EditorGUILayout.BeginFoldoutHeaderGroup(showBody, "Body");
            if (showBody)
            {
                MeterSet meters = agent.GetComponent<AgentVitals>().Meters;
                DrawMeters<NeedSO>("Needs (high = good)", meters);
                DrawMeters<WantSO>("Wants", meters);
                DrawMeters<FeelingSO>("Feelings", meters);

                EditorGUILayout.Space(2);
                EditorGUILayout.LabelField($"Wellbeing {snapshot.Wellbeing:0}  →  target {snapshot.WellbeingTarget:0}");
                EditorGUILayout.LabelField($"Walk x{snapshot.SpeedMultiplier:0.00} · Use time x{snapshot.UseTimeMultiplier:0.00} · Thinks every {snapshot.ThinkInterval:0.00} s",
                    EditorStyles.miniLabel);
                EditorGUILayout.LabelField($"Position {agent.transform.position:0.0}", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        // ลากแถบเพื่อตั้งค่าได้เลย ใช้ทดสอบ เช่น ตั้งให้หิวทันที
        private void DrawMeters<T>(string title, MeterSet meters) where T : MeterSO
        {
            bool any = false;
            foreach (MeterReading reading in snapshot.Meters)
            {
                if (!(reading.Meter is T)) continue;
                if (!any) EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                any = true;

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(reading.Meter.Label, GUILayout.Width(90));
                    float value = EditorGUILayout.Slider(reading.Value, 0f, MeterSO.Max);
                    if (!Mathf.Approximately(value, reading.Value)) meters.Set(reading.Meter, value);
                    EditorGUILayout.LabelField(reading.Meter.Describe(reading.Value), GUILayout.Width(60));
                }
            }
        }

        private void DrawDecide()
        {
            showDecide = EditorGUILayout.BeginFoldoutHeaderGroup(showDecide, "Decide");
            if (showDecide)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Goal", EditorStyles.miniBoldLabel);
                    EditorGUILayout.LabelField("Score", EditorStyles.miniBoldLabel, GUILayout.Width(50));
                    EditorGUILayout.LabelField("Rank", EditorStyles.miniBoldLabel, GUILayout.Width(40));
                }
                if (snapshot.Goals.Count == 0) EditorGUILayout.LabelField("No goal wants anything right now", EditorStyles.miniLabel);
                foreach (GoalReading goal in snapshot.Goals)
                {
                    GUIStyle style = goal.IsCurrent ? EditorStyles.boldLabel : EditorStyles.label;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(goal.IsCurrent ? goal.Label + "  (current)" : goal.Label, style);
                        EditorGUILayout.LabelField(goal.Score.ToString("0.000"), style, GUILayout.Width(50));
                        EditorGUILayout.LabelField(goal.Rank.ToString(), style, GUILayout.Width(40));
                    }
                }
                string band = snapshot.ScoreBand > 0f ? $"may pick within {snapshot.ScoreBand:P0} of the top" : "no random pick (has a plan)";
                EditorGUILayout.LabelField($"Committed: {(snapshot.Committed ? "yes" : "no")} · {band}", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawPlan()
        {
            showPlan = EditorGUILayout.BeginFoldoutHeaderGroup(showPlan, "Plan");
            if (showPlan)
            {
                if (snapshot.HoldReason != null) EditorGUILayout.LabelField("Paused: " + snapshot.HoldReason, EditorStyles.boldLabel);
                if (snapshot.PlanSteps.Count == 0) EditorGUILayout.LabelField("No plan", EditorStyles.miniLabel);
                for (int i = 0; i < snapshot.PlanSteps.Count; i++)
                {
                    if (i < snapshot.PlanIndex)
                    {
                        EditorGUILayout.LabelField($"{i + 1}. {snapshot.PlanSteps[i]}  (done)", EditorStyles.miniLabel);
                    }
                    else if (i == snapshot.PlanIndex)
                    {
                        string progress = snapshot.StepProgress != null ? "  " + snapshot.StepProgress : string.Empty;
                        EditorGUILayout.LabelField($"{i + 1}. {snapshot.PlanSteps[i]}{progress}", EditorStyles.boldLabel);
                    }
                    else
                    {
                        EditorGUILayout.LabelField($"{i + 1}. {snapshot.PlanSteps[i]}");
                    }
                }
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawBeliefs()
        {
            showBeliefs = EditorGUILayout.BeginFoldoutHeaderGroup(showBeliefs, "Beliefs vs truth");
            if (showBeliefs)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Object", EditorStyles.miniBoldLabel);
                    EditorGUILayout.LabelField("Believes", EditorStyles.miniBoldLabel, GUILayout.Width(60));
                    EditorGUILayout.LabelField("Truth", EditorStyles.miniBoldLabel, GUILayout.Width(50));
                    EditorGUILayout.LabelField("Seen", EditorStyles.miniBoldLabel, GUILayout.Width(70));
                }
                foreach (BeliefReading belief in snapshot.Beliefs)
                {
                    GUIStyle style = belief.Mistaken ? mistakeStyle : EditorStyles.label;
                    string flags = (belief.ReservedByOther ? " · reserved" : string.Empty) + (belief.FailedRecently ? " · failed recently" : string.Empty);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(belief.Label + flags, style);
                        EditorGUILayout.LabelField(belief.BelievedFree ? "Free" : "Busy", style, GUILayout.Width(60));
                        EditorGUILayout.LabelField(belief.ActuallyFree ? "Free" : "Busy", style, GUILayout.Width(50));
                        EditorGUILayout.LabelField(belief.Seen ? $"{belief.Age:0} s ago" : "never", style, GUILayout.Width(70));
                    }
                }
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawHistory()
        {
            showHistory = EditorGUILayout.BeginFoldoutHeaderGroup(showHistory, "History");
            if (showHistory)
            {
                if (snapshot.History.Count == 0) EditorGUILayout.LabelField("Nothing yet", EditorStyles.miniLabel);
                foreach (HistoryEntry entry in snapshot.History)
                {
                    int seconds = Mathf.FloorToInt(entry.Time);
                    EditorGUILayout.LabelField($"{seconds / 60:00}:{seconds % 60:00}  {entry.Text}", EditorStyles.wordWrappedLabel);
                }
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawTools()
        {
            showTools = EditorGUILayout.BeginFoldoutHeaderGroup(showTools, "Tools");
            if (showTools)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(new GUIContent("Force fail", "Act as if the current plan failed"))) agent.ForceFail();
                    if (GUILayout.Button(new GUIContent("Force lapse", "Act as if the agent forgot what it was doing"))) agent.ForceLapse();
                }

                ImperfectionSettings imperfection = agent.Imperfection;
                imperfection.baseValue = EditorGUILayout.Slider(new GUIContent("Imperfection", "This play session only; the profile asset is not changed"),
                    imperfection.baseValue, 0f, 1f);
                EditorGUILayout.LabelField("Changes here last for this play session only.", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        // ทางที่กำลังเดิน (เหลือง) เส้นไปหาของเป้าหมาย (ฟ้า) ระยะมองเห็น (วง) และบรรทัดสรุปเหนือหัว
        private void DrawScene(SceneView sceneView)
        {
            if (!Application.isPlaying || !ready || agent == null) return;

            Vector3 position = agent.transform.position;
            NavMeshAgent navAgent = agent.GetComponent<NavMeshAgent>();
            if (navAgent != null && navAgent.hasPath)
            {
                Handles.color = Color.yellow;
                Handles.DrawAAPolyLine(3f, navAgent.path.corners);
            }
            if (snapshot.HasTarget)
            {
                Handles.color = Color.cyan;
                Handles.DrawDottedLine(position + Vector3.up, snapshot.TargetPosition + Vector3.up, 4f);
            }

            Handles.color = new Color(0.4f, 0.8f, 1f, 0.35f);
            Handles.DrawWireDisc(position, Vector3.up, SmartObjectSensor.SightRange);
            Handles.Label(position + Vector3.up * 2.1f, snapshot.Summary, EditorStyles.whiteBoldLabel);
        }
    }
}
