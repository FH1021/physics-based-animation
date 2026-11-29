using UnityEngine;

namespace PhysicsDemo
{
    /// <summary>
    /// 场景总控：相机、模式切换、参数面板（GUI）、轨道相机操作
    /// </summary>
    public class DemoController : MonoBehaviour
    {
        public static DemoController Instance;

        Camera ropeCam;
        Camera particleCam;
        AudioListener ropeListener;
        AudioListener particleListener;

        RopeDemo rope;
        ParticleDemo particle;

        public int Mode { get; private set; }
        public RopeDemo Rope { get { return rope; } }
        public ParticleDemo Particle { get { return particle; } }

        Font cjk;
        GUIStyle panelStyle, labelStyle, titleStyle, subStyle, buttonStyle, buttonActiveStyle;
        Texture2D panelTex, buttonTex, buttonActiveTex;

        // 轨道相机参数（yaw 水平角, elev 仰角, dist 距离）
        float yawR = -8f, elevR = 22f, distR = 7.6f;
        float yawP = 0f, elevP = 5f, distP = 34f;
        readonly Vector3 ropeTarget = new Vector3(1.9f, -0.55f, 0f);

        float fpsAcc = 0f;
        int fpsCount = 0;
        float fpsShow = 0f;

        void Awake()
        {
            Instance = this;
            cjk = Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 16);
            if (cjk == null) cjk = GUI.skin.font;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            BuildCameras();
            BuildDemos();

            bool startParticle = false;
            bool startDemo = false;
            foreach (string a in System.Environment.GetCommandLineArgs())
            {
                string lower = a.ToLowerInvariant();
                if (lower == "-particle" || lower == "--particle") startParticle = true;
                if (lower == "-demo" || lower == "--demo") startDemo = true;
            }
            SetMode(startParticle ? 1 : 0);

            if (startDemo)
            {
                var ds = gameObject.AddComponent<DemoScript>();
                ds.Begin();
            }
        }

        /// <summary>演示脚本使用的相机控制入口</summary>
        public void SetRopeView(float yaw, float elev, float dist)
        {
            yawR = yaw; elevR = elev; distR = dist;
        }

        public void SetParticleView(float yaw, float elev, float dist)
        {
            yawP = yaw; elevP = elev; distP = dist;
        }

        void BuildCameras()
        {
            GameObject ropeCamGo = new GameObject("绳索相机");
            ropeCamGo.transform.SetParent(transform, false);
            ropeCam = ropeCamGo.AddComponent<Camera>();
            ropeCam.clearFlags = CameraClearFlags.SolidColor;
            ropeCam.backgroundColor = new Color(0.015f, 0.02f, 0.05f, 1f);
            ropeCam.fieldOfView = 45f;
            ropeCam.nearClipPlane = 0.05f;
            ropeCam.farClipPlane = 400f;
            ropeCam.allowMSAA = true;
            ropeListener = ropeCamGo.AddComponent<AudioListener>();

            GameObject particleCamGo = new GameObject("粒子相机");
            particleCamGo.transform.SetParent(transform, false);
            particleCam = particleCamGo.AddComponent<Camera>();
            particleCam.clearFlags = CameraClearFlags.SolidColor;
            particleCam.backgroundColor = new Color(0f, 0f, 0f, 1f);
            particleCam.fieldOfView = 45f;
            particleCam.nearClipPlane = 0.05f;
            particleCam.farClipPlane = 400f;
            particleCam.allowMSAA = true;
            particleListener = particleCamGo.AddComponent<AudioListener>();
        }

        void BuildDemos()
        {
            GameObject ropeRoot = new GameObject("绳索演示");
            ropeRoot.transform.SetParent(transform, false);
            rope = ropeRoot.AddComponent<RopeDemo>();
            rope.Init(ropeCam, this);

            GameObject particleRoot = new GameObject("粒子系统演示");
            particleRoot.transform.SetParent(transform, false);
            particle = particleRoot.AddComponent<ParticleDemo>();
            particle.Init(particleCam, this);
        }

        public void SetMode(int m)
        {
            Mode = m;
            rope.gameObject.SetActive(m == 0);
            particle.gameObject.SetActive(m == 1);
            ropeCam.enabled = m == 0;
            particleCam.enabled = m == 1;
            ropeListener.enabled = m == 0;
            particleListener.enabled = m == 1;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
                SetMode(Mode == 0 ? 1 : 0);

            if (Input.GetKeyDown(KeyCode.Escape))
                Application.Quit();

            if (Mode == 0)
                OrbitInput(ref yawR, ref elevR, ref distR, 3.5f, 20f);
            else
                OrbitInput(ref yawP, ref elevP, ref distP, 16f, 75f);

            // 复刻原始工程的 1/2 缩放（粒子演示）
            if (Mode == 1)
            {
                if (Input.GetKey(KeyCode.Alpha1)) distP = Mathf.Max(16f, distP - 12f * Time.deltaTime);
                if (Input.GetKey(KeyCode.Alpha2)) distP = Mathf.Min(75f, distP + 12f * Time.deltaTime);
            }

            fpsAcc += Time.deltaTime;
            fpsCount++;
            if (fpsAcc >= 0.5f)
            {
                fpsShow = fpsCount / fpsAcc;
                fpsAcc = 0f;
                fpsCount = 0;
            }
        }

        void OrbitInput(ref float yaw, ref float elev, ref float dist, float minDist, float maxDist)
        {
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3.5f;
                elev += Input.GetAxis("Mouse Y") * 2.5f;
                elev = Mathf.Clamp(elev, -15f, 75f);
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
                dist = Mathf.Clamp(dist - scroll * 6f, minDist, maxDist);
        }

        void LateUpdate()
        {
            if (Mode == 0)
                PlaceCamera(ropeCam, ropeTarget, yawR, elevR, distR);
            else
                PlaceCamera(particleCam, Vector3.zero, yawP, elevP, distP);
        }

        void PlaceCamera(Camera c, Vector3 target, float yaw, float elev, float dist)
        {
            float cy = Mathf.Deg2Rad * yaw;
            float ce = Mathf.Deg2Rad * elev;
            Vector3 offset = new Vector3(Mathf.Sin(cy) * Mathf.Cos(ce), Mathf.Sin(ce), Mathf.Cos(cy) * Mathf.Cos(ce));
            c.transform.position = target + offset * dist;
            c.transform.LookAt(target);
        }

        void EnsureStyles()
        {
            if (panelStyle != null) return;

            panelTex = SolidTexture(new Color(0.03f, 0.04f, 0.08f, 0.86f));
            buttonTex = SolidTexture(new Color(0.14f, 0.18f, 0.30f, 0.95f));
            buttonActiveTex = SolidTexture(new Color(0.85f, 0.62f, 0.10f, 0.95f));

            panelStyle = new GUIStyle();
            panelStyle.normal.background = panelTex;
            panelStyle.border = new RectOffset(8, 8, 8, 8);

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.font = cjk;
            labelStyle.fontSize = 14;
            labelStyle.normal.textColor = new Color(0.82f, 0.88f, 1f);

            subStyle = new GUIStyle(labelStyle);
            subStyle.fontSize = 12;
            subStyle.normal.textColor = new Color(0.55f, 0.65f, 0.85f);

            titleStyle = new GUIStyle(labelStyle);
            titleStyle.fontSize = 18;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(1f, 0.84f, 0.25f);

            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.font = cjk;
            buttonStyle.fontSize = 13;
            buttonStyle.normal.background = buttonTex;
            buttonStyle.hover.background = buttonActiveTex;
            buttonStyle.active.background = buttonActiveTex;
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
            buttonStyle.border = new RectOffset(6, 6, 4, 4);

            buttonActiveStyle = new GUIStyle(buttonStyle);
            buttonActiveStyle.normal.background = buttonActiveTex;
            buttonActiveStyle.normal.textColor = new Color(0.05f, 0.05f, 0.05f);
            buttonActiveStyle.hover.textColor = Color.white;
        }

        Texture2D SolidTexture(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        float Row(float y, string name, float value, float min, float max, string format, out float newValue)
        {
            GUI.Label(new Rect(24f, y + 3f, 150f, 20f), name, labelStyle);
            newValue = GUI.HorizontalSlider(new Rect(168f, y + 9f, 176f, 16f), value, min, max);
            GUI.Label(new Rect(352f, y + 3f, 70f, 20f), value.ToString(format), labelStyle);
            return y + 24f;
        }

        void OnGUI()
        {
            EnsureStyles();
            GUI.skin.font = cjk;

            float y = 14f;
            float px = 14f;
            float w = 452f;

            float panelH = Mode == 0 ? 500f : 425f;
            GUI.Box(new Rect(px, y, w, panelH), "", panelStyle);

            float ty = y + 12f;
            GUI.Label(new Rect(px + 14f, ty, w - 28f, 26f), "基于物理的动画", titleStyle);
            ty += 26f;
            GUI.Label(new Rect(px + 14f, ty, w - 28f, 18f),
                Mode == 0 ? "柔体模拟 · 质点—弹簧链绳索" : "粒子系统 · 1000 粒彩虹粒子", subStyle);
            ty += 24f;

            // 模式切换
            if (GUI.Button(new Rect(px + 14f, ty, 120f, 28f), "① 绳索柔体", Mode == 0 ? buttonActiveStyle : buttonStyle))
                SetMode(0);
            if (GUI.Button(new Rect(px + 142f, ty, 120f, 28f), "② 粒子系统", Mode == 1 ? buttonActiveStyle : buttonStyle))
                SetMode(1);
            if (GUI.Button(new Rect(px + 270f, ty, 74f, 28f), "退出", buttonStyle))
                Application.Quit();
            ty += 38f;

            if (Mode == 0) DrawRopePanel(px, ty, w);
            else DrawParticlePanel(px, ty, w);

            // 右下角提示
            GUI.Label(new Rect(Screen.width - 300f, Screen.height - 30f, 290f, 20f),
                string.Format("FPS {0:F0}   Tab 切换模式", fpsShow), subStyle);
        }

        void DrawRopePanel(float px, float y, float w)
        {
            var sim = rope.sim;
            float ny;

            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "物理参数（拖动滑块实时生效）", subStyle);
            y += 22f;

            y = Row(y, "弹性系数 k", rope.springK, 1000f, 30000f, "F0", out ny);
            rope.springK = ny;
            y = Row(y, "弹簧内阻尼", rope.springDamp, 0f, 1.2f, "F2", out ny);
            rope.springDamp = ny;
            y = Row(y, "空气阻力", rope.airFriction, 0f, 0.08f, "F3", out ny);
            rope.airFriction = ny;
            y = Row(y, "重力加速度", rope.gravityMag, 0f, 20f, "F2", out ny);
            rope.gravityMag = ny;
            y = Row(y, "地面摩擦", rope.groundFriction, 0f, 0.8f, "F2", out ny);
            rope.groundFriction = ny;

            y = Row(y, "质点数", rope.massCount, 20f, 200f, "F0", out ny);
            rope.massCount = Mathf.RoundToInt(ny);

            y += 4f;
            if (GUI.Button(new Rect(px + 14f, y, 118f, 26f), "重置绳索", buttonStyle))
                rope.ResetRope();
            if (GUI.Button(new Rect(px + 140f, y, 118f, 26f), "末端冲量", buttonStyle))
                rope.GiveImpulse();
            bool auto = GUI.Toggle(new Rect(px + 268f, y + 4f, 100f, 20f), rope.autoSwing, " 自动摆动");
            if (auto != rope.autoSwing) rope.autoSwing = auto;
            y += 40f;

            if (sim != null)
            {
                float restTotal = sim.numOfMasses * sim.springLength;
                GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), string.Format(
                    "质点 {0} · 段长 {1:F3} m · 总长 {2:F2} m · 质量 {3:F3} kg",
                    sim.numOfMasses, sim.springLength, restTotal, sim.massValue), subStyle);
                y += 20f;
                GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), string.Format(
                    "锚点 ({0:F2}, {1:F2}, {2:F2}) · 地面 y = {3:F2}",
                    sim.anchorPos.x, sim.anchorPos.y, sim.anchorPos.z, sim.groundHeight), subStyle);
                y += 24f;
            }

            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "方向键/WASD 移动锚点 · Home/End 升降", subStyle);
            y += 18f;
            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "空格 给末端冲量 · R 重置 · F 恢复自动摆动", subStyle);
            y += 18f;
            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "鼠标右键拖动旋转视角 · 滚轮缩放", subStyle);
        }

        void DrawParticlePanel(float px, float y, float w)
        {
            ParticleDemo p = particle;
            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "参数（拖动滑块实时生效）", subStyle);
            y += 22f;

            float ny;
            y = Row(y, "减速系数", p.slowdown, 0.5f, 5f, "F2", out ny);
            p.slowdown = ny;
            y = Row(y, "重力漂移", p.pullY, -2f, 1f, "F2", out ny);
            p.pullY = ny;
            y = Row(y, "横向初速", p.xspeed, -200f, 200f, "F0", out ny);
            p.xspeed = ny;
            y = Row(y, "纵向初速", p.yspeed, -200f, 200f, "F0", out ny);
            p.yspeed = ny;

            y += 2f;
            if (GUI.Button(new Rect(px + 14f, y, 118f, 26f), "换配色", buttonStyle))
                p.col = (p.col + 1) % 12;
            if (GUI.Button(new Rect(px + 140f, y, 118f, 26f), "重置粒子", buttonStyle))
                p.ResetParticles();
            GUI.Label(new Rect(px + 268f, y + 4f, 120f, 20f), "当前色号 " + (p.col + 1) + "/12", labelStyle);
            y += 32f;

            bool autoColor = GUI.Toggle(new Rect(px + 14f, y, 140f, 20f), p.autoColor, " 自动换色（彩虹）");
            p.autoColor = autoColor;
            y += 24f;

            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "粒子 1000 · 加性混合 · 寿命渐隐 · 每粒随机衰减", subStyle);
            y += 20f;
            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "1/2 缩放 · 3/4 加快/减慢 · 空格 换色", subStyle);
            y += 18f;
            GUI.Label(new Rect(px + 14f, y, w - 28f, 18f), "方向键 调整喷射方向 · R 重置 · 右键拖动旋转", subStyle);
        }
    }
}
