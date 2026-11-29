using UnityEngine;

namespace PhysicsDemo
{
    /// <summary>
    /// 质点：记录质量、位置、速度、受力（对应参考工程里的 class Mass）
    /// </summary>
    public class Mass
    {
        public float m;
        public Vector3 pos;
        public Vector3 vel;
        public Vector3 force;

        public Mass(float mass)
        {
            m = mass;
            pos = Vector3.zero;
            vel = Vector3.zero;
            force = Vector3.zero;
        }

        public void ApplyForce(Vector3 f)
        {
            force += f;
        }

        public void ResetForce()
        {
            force = Vector3.zero;
        }

        /// <summary>欧拉积分：v += F/m * dt，p += v * dt</summary>
        public void Simulate(float dt)
        {
            vel += force / m * dt;
            pos += vel * dt;
        }
    }

    /// <summary>
    /// 弹簧：连接两个质点，带内阻尼（对应参考工程里的 class Spring）
    /// 弹力 F = -(p1-p2)/|p1-p2| * (r - 松弛长度) * 弹性系数
    /// 阻尼 F =  -(v1-v2) * 阻尼系数
    /// </summary>
    public class Spring
    {
        public Mass mass1;
        public Mass mass2;
        public float springConstant;
        public float springLength;
        public float frictionConstant;
        public float currentLength;

        public Spring(Mass a, Mass b, float k, float restLength, float friction)
        {
            mass1 = a;
            mass2 = b;
            springConstant = k;
            springLength = restLength;
            frictionConstant = friction;
            currentLength = restLength;
        }

        public void Solve()
        {
            Vector3 springVector = mass1.pos - mass2.pos;
            float r = springVector.magnitude;
            currentLength = r;

            Vector3 force = Vector3.zero;
            if (r > 1e-6f)
                force += springVector / r * (r - springLength) * (-springConstant);

            force += (mass2.vel - mass1.vel) * frictionConstant;

            mass1.ApplyForce(force);
            mass2.ApplyForce(-force);
        }
    }

    /// <summary>
    /// 绳索模拟：一列质点用弹簧串起来，一端固定在 anchorPos 上，
    /// 受重力、空气阻力、地面反力/摩擦/缓冲（对应参考工程里的 class RopeSimulation）
    /// </summary>
    public class RopeSimulation
    {
        public int numOfMasses;
        public Mass[] masses;
        public Spring[] springs;

        public Vector3 gravitation = new Vector3(0f, -9.81f, 0f);
        public Vector3 anchorPos = Vector3.zero;
        public Vector3 anchorVel = Vector3.zero;
        /// <summary>为 true 时锚点位置由外部（自动演示）直接驱动，不再按速度积分</summary>
        public bool externallyDrivenAnchor = false;

        public float massValue = 0.05f;
        public float springConstant = 10000f;
        public float springLength = 0.05f;
        public float springFriction = 0.2f;

        public float airFriction = 0.02f;
        public float groundRepulsion = 100f;
        public float groundFriction = 0.2f;
        public float groundAbsorption = 2f;
        public float groundHeight = -1.5f;

        public RopeSimulation(int count)
        {
            numOfMasses = Mathf.Max(2, count);
            Build();
        }

        public void Build()
        {
            masses = new Mass[numOfMasses];
            for (int i = 0; i < numOfMasses; i++)
                masses[i] = new Mass(massValue);

            springs = new Spring[numOfMasses - 1];
            for (int i = 0; i < numOfMasses - 1; i++)
                springs[i] = new Spring(masses[i], masses[i + 1], springConstant, springLength, springFriction);

            Reset();
        }

        public void Reset()
        {
            anchorPos = Vector3.zero;
            anchorVel = Vector3.zero;
            for (int i = 0; i < numOfMasses; i++)
            {
                masses[i].pos = new Vector3(i * springLength, 0f, 0f);
                masses[i].vel = Vector3.zero;
                masses[i].ResetForce();
            }
        }

        /// <summary>一次完整模拟：清力 -> 受力 -> 积分</summary>
        public void Operate(float dt)
        {
            for (int i = 0; i < numOfMasses; i++)
                masses[i].ResetForce();
            Solve();
            Simulate(dt);
        }

        void Solve()
        {
            for (int i = 0; i < numOfMasses - 1; i++)
                springs[i].Solve();

            for (int i = 0; i < numOfMasses; i++)
            {
                Mass mass = masses[i];

                // 万有引力 F = m * g
                mass.ApplyForce(gravitation * mass.m);
                // 空气阻力
                mass.ApplyForce(-mass.vel * airFriction);

                if (mass.pos.y < groundHeight)
                {
                    Vector3 v = mass.vel;
                    v.y = 0f;
                    mass.ApplyForce(-v * groundFriction);

                    v = mass.vel;
                    v.x = 0f;
                    v.z = 0f;
                    if (v.y < 0f)
                        mass.ApplyForce(-v * groundAbsorption);

                    Vector3 f = new Vector3(0f, groundRepulsion, 0f) * (groundHeight - mass.pos.y);
                    mass.ApplyForce(f);
                }
            }
        }

        void Simulate(float dt)
        {
            for (int i = 0; i < numOfMasses; i++)
                masses[i].Simulate(dt);

            if (!externallyDrivenAnchor)
                anchorPos += anchorVel * dt;

            if (anchorPos.y < groundHeight)
            {
                anchorPos.y = groundHeight;
                anchorVel.y = 0f;
            }

            masses[0].pos = anchorPos;
            masses[0].vel = anchorVel;
        }

        public void ApplyParams(float k, float friction, float air, float gravity, float gFriction)
        {
            springConstant = k;
            springFriction = friction;
            airFriction = air;
            gravitation = new Vector3(0f, -gravity, 0f);
            groundFriction = gFriction;

            if (springs != null)
            {
                for (int i = 0; i < springs.Length; i++)
                {
                    springs[i].springConstant = k;
                    springs[i].frictionConstant = friction;
                }
            }
        }
    }
}
