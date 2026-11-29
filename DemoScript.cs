using UnityEngine;

namespace PhysicsDemo
{
    /// <summary>
    /// 自动演示脚本：用命令行 -demo 启动，按时间线把绳索与粒子的各项功能依次演一遍，
    /// 用于录制演示视频（不影响手动操作）。
    /// </summary>
    public class DemoScript : MonoBehaviour
    {
        DemoController ctrl;
        RopeDemo rope;
        ParticleDemo particle;

        float t;
        bool started;

        bool bImpulse1, bMass40, bMass140, bMass80, bParticle, bResetP, bImpulse2, bRope, bMass180, bMass80b;

        public void Begin()
        {
            ctrl = DemoController.Instance;
            rope = ctrl.Rope;
            particle = ctrl.Particle;
            t = 0f;

            rope.autoSwing = true;
            rope.massCount = 80;
            rope.springK = 10000f;
            rope.springDamp = 0.2f;
            rope.airFriction = 0.02f;
            rope.gravityMag = 9.81f;
            rope.groundFriction = 0.2f;

            particle.slowdown = 2f;
            particle.pullY = -0.8f;
            particle.xspeed = 0f;
            particle.yspeed = 0f;
            particle.autoColor = true;

            ctrl.SetMode(0);
        }

        static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static float Ramp(float time, float a, float b)
        {
            return Ease((time - a) / Mathf.Max(0.01f, b - a));
        }

        void Update()
        {
            // 等窗口真正显示出来再开始计时，保证录制时开头完整
            if (!started)
            {
                if (Time.realtimeSinceStartup < 3f) return;
                started = true;
            }

            t += Time.deltaTime;

            // ---------- 1. 绳索开场：视角轻推 ----------
            if (t < 2.2f)
            {
                float p = Ramp(t, 0f, 2.2f);
                ctrl.SetRopeView(Mathf.Lerp(-8f, -18f, p), Mathf.Lerp(22f, 17f, p), Mathf.Lerp(7.6f, 6.9f, p));
                rope.autoSwing = true;
            }

            // ---------- 2. 参数滑块联动 ----------
            if (t >= 2.2f && t < 3.4f)
                rope.springK = Mathf.Lerp(10000f, 2600f, Ramp(t, 2.2f, 3.3f));
            else if (t >= 3.4f && t < 4.0f)
                rope.springK = Mathf.Lerp(2600f, 10000f, Ramp(t, 3.4f, 4.0f));
            else if (t >= 4.0f && t < 4.55f)
                rope.springDamp = Mathf.Lerp(0.2f, 0.9f, Ramp(t, 4.0f, 4.5f));
            else if (t >= 4.55f && t < 5.1f)
                rope.springDamp = Mathf.Lerp(0.9f, 0.2f, Ramp(t, 4.55f, 5.1f));
            else if (t >= 5.1f && t < 5.7f)
                rope.airFriction = Mathf.Lerp(0.02f, 0.07f, Ramp(t, 5.1f, 5.6f));
            else if (t >= 5.7f && t < 6.2f)
                rope.airFriction = Mathf.Lerp(0.07f, 0.02f, Ramp(t, 5.7f, 6.2f));
            else if (t >= 6.2f && t < 6.8f)
                rope.gravityMag = Mathf.Lerp(9.81f, 16f, Ramp(t, 6.2f, 6.8f));
            else if (t >= 6.8f && t < 7.3f)
                rope.gravityMag = Mathf.Lerp(16f, 9.81f, Ramp(t, 6.8f, 7.3f));
            else if (t >= 7.3f && t < 7.9f)
                rope.groundFriction = Mathf.Lerp(0.2f, 0.8f, Ramp(t, 7.3f, 7.9f));
            else if (t >= 7.9f && t < 8.4f)
                rope.groundFriction = Mathf.Lerp(0.8f, 0.2f, Ramp(t, 7.9f, 8.4f));

            // ---------- 3. 给末端冲量 ----------
            if (!bImpulse1 && t >= 8.5f)
            {
                bImpulse1 = true;
                rope.GiveImpulse();
            }

            // ---------- 4. 质点数切换（重建绳索） ----------
            if (!bMass40 && t >= 9.6f) { bMass40 = true; rope.massCount = 40; }
            if (!bMass140 && t >= 10.8f) { bMass140 = true; rope.massCount = 140; }
            if (!bMass80 && t >= 12.0f) { bMass80 = true; rope.massCount = 80; }

            // ---------- 5. 切到粒子系统 ----------
            if (!bParticle && t >= 13.0f)
            {
                bParticle = true;
                ctrl.SetMode(1);
                particle.ResetParticles();
                particle.autoColor = true;
                particle.slowdown = 2.4f;
                particle.pullY = -0.8f;
                ctrl.SetParticleView(0f, 5f, 34f);
            }

            if (t >= 13.0f && t < 16.0f)
            {
                float p = Ramp(t, 13.0f, 16.0f);
                ctrl.SetParticleView(0f, Mathf.Lerp(5f, 3f, p), Mathf.Lerp(34f, 24f, p));
                particle.slowdown = Mathf.Lerp(2.4f, 0.9f, p);
                particle.pullY = Mathf.Lerp(-0.8f, -1.0f, p);
            }
            else if (t >= 16.0f && t < 18.0f)
            {
                float p = Ramp(t, 16.2f, 18.0f);
                particle.slowdown = Mathf.Lerp(0.9f, 4.2f, p);
                particle.pullY = Mathf.Lerp(-1.0f, -1.6f, p);
                particle.xspeed = Mathf.Lerp(0f, 110f, p);
            }

            // ---------- 6. 手动换色 + 重置粒子 + 拉远 ----------
            if (!bResetP && t >= 18.0f)
            {
                bResetP = true;
                particle.ResetParticles();
                particle.autoColor = false;
                particle.col = 7;
                ctrl.SetParticleView(0f, 4f, 24f);
            }

            if (t >= 18.0f && t < 19.6f)
            {
                float p = Ramp(t, 18.1f, 19.5f);
                ctrl.SetParticleView(0f, 4f, Mathf.Lerp(24f, 40f, p));
                particle.slowdown = Mathf.Lerp(2.4f, 2.0f, p);
                particle.xspeed = Mathf.Lerp(0f, 60f, p);
            }

            // ---------- 7. 回到绳索，环绕视角 ----------
            if (!bRope && t >= 19.6f)
            {
                bRope = true;
                ctrl.SetMode(0);
                rope.massCount = 80;
                rope.springK = 10000f;
                rope.springDamp = 0.2f;
                rope.airFriction = 0.02f;
                rope.gravityMag = 9.81f;
                rope.groundFriction = 0.2f;
                rope.ResetRope();
                rope.autoSwing = true;
            }

            if (t >= 19.6f && t < 23.0f)
            {
                float p = Ramp(t, 19.8f, 23.0f);
                ctrl.SetRopeView(Mathf.Lerp(-8f, 30f, p), Mathf.Lerp(22f, 14f, p), Mathf.Lerp(6.9f, 8f, p));
                rope.autoSwing = true;
            }

            if (!bImpulse2 && t >= 22.0f)
            {
                bImpulse2 = true;
                rope.GiveImpulse();
            }

            // ---------- 8. 高精度绳索 ----------
            if (!bMass180 && t >= 23.5f) { bMass180 = true; rope.massCount = 180; }
            if (!bMass80b && t >= 25.5f) { bMass80b = true; rope.massCount = 80; }

            if (t >= 25.5f)
            {
                float p = Ramp(t, 25.5f, 28.5f);
                ctrl.SetRopeView(Mathf.Lerp(30f, 16f, p), Mathf.Lerp(14f, 19f, p), Mathf.Lerp(8f, 7.4f, p));
                rope.autoSwing = true;
            }
        }
    }
}
