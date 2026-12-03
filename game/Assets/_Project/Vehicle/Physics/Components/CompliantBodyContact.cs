using System;

namespace Game.Vehicle.Physics
{
    /// <summary>
    /// ADR 0165. Solves a unilateral, implicit spring-damper at each ground-facing box corner and
    /// Coulomb friction on the accumulated impulses. The host supplies the unconstrained velocity
    /// prediction and applies the resulting force and torque about the centre of mass once.
    /// </summary>
    public class CompliantBodyContact
    {
        public const int CornersPerBox = 8;
        public const double DefaultFrequency = 4.0, DefaultDamping = 1.0; // WORKING_VALUE, ADR 0165
        public double Hertz = DefaultFrequency, DampingRatio = DefaultDamping;
        public double Friction = 0.6; // WORKING_VALUE, same as the original graybox PhysicsMaterial
        public int Iterations = 10;
        public double CastAbove = 0.5, SpeculativeReach = 0.1;

        readonly Vec3[] _cornersLocal;
        readonly Vec3[] _r, _n, _t1, _t2;
        readonly double[] _rhs, _soft, _sc, _mn, _mt1, _mt2, _jn, _jt1, _jt2;
        int _count;

        /// <summary>Extra force / torque about the CoM (world) for this step = contact impulse / dt. Valid after <see cref="Solve"/>.</summary>
        public Vec3 Force { get; private set; }
        public Vec3 Torque { get; private set; }
        /// <summary>Corners in (or near) contact this step.</summary>
        public int ContactCount => _count;
        /// <summary>Corners with a non-zero normal impulse this step.</summary>
        public int ActiveContacts { get; private set; }
        /// <summary>Deepest corner penetration found at the start of this step [m] (0 when none).</summary>
        public double MaxPenetration { get; private set; }
        /// <summary>Index of the deepest corner this step (8 per collider box, in collider order); -1 when none is below the road.</summary>
        public int DeepestCorner { get; private set; } = -1;
        /// <summary>Total normal impulse this step [N s].</summary>
        public double NormalImpulse { get; private set; }
        /// <summary>Elastic energy stored in the corner springs at the start of this step, sum 0.5 k pen^2 [J].</summary>
        public double SpringEnergy { get; private set; }

        public CompliantBodyContact(BodyBoxDefinition[] boxes)
        {
            int count = 0;
            foreach (var b in boxes) if (b.ground) count++;
            _cornersLocal = new Vec3[count * CornersPerBox];
            int k = 0;
            foreach (var b in boxes)
            {
                if (!b.ground) continue;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            _cornersLocal[k++] = b.Center + new Vec3(sx * 0.5 * b.Size.x, sy * 0.5 * b.Size.y, sz * 0.5 * b.Size.z);
            }
            int n = _cornersLocal.Length;
            _r = new Vec3[n]; _n = new Vec3[n]; _t1 = new Vec3[n]; _t2 = new Vec3[n];
            _rhs = new double[n]; _soft = new double[n]; _sc = new double[n]; _mn = new double[n]; _mt1 = new double[n]; _mt2 = new double[n];
            _jn = new double[n]; _jt1 = new double[n]; _jt2 = new double[n];
        }

        public int CornerCount => _cornersLocal.Length;
        public Vec3 CornerLocal(int i) => _cornersLocal[i];

        double _mass;
        Mat3 _invInertiaLocal;
        Quat _rotation;

        /// <summary>Samples the road and builds the contact rows. A false result leaves a zero wrench.</summary>
        public bool FindContacts(in ChassisState body, double mass, Mat3 invInertiaLocal, double dt, IGroundQuery ground)
        {
            Force = Vec3.Zero;
            Torque = Vec3.Zero;
            _count = 0;
            ActiveContacts = 0;
            MaxPenetration = 0;
            DeepestCorner = -1;
            NormalImpulse = 0;
            SpringEnergy = 0;
            _mass = mass;
            _invInertiaLocal = invInertiaLocal;
            _rotation = body.Rotation;
            Vec3 com = body.CenterOfMassWorld;
            Vec3 down = new Vec3(0, -1, 0);
            // Implicit spring-damper per corner: normal impulse j = dt (k pen_end + c rate_end), pen_end = pen + dt rate_end,
            // rate_end = -vn_end  =>  j = dt k pen - dt (k dt + c) vn_end.  PGS form on the accumulated j:
            //   dj = (pen k/(k dt + c) - vn - sc j) / (1/m_eff + sc),  sc = 1 / (dt (k dt + c)).
            double omega = 2 * Math.PI * Hertz;
            for (int i = 0; i < _cornersLocal.Length; i++)
            {
                Vec3 p = body.Position + _rotation * _cornersLocal[i];
                if (!ground.Raycast(p + Vec3.Up * CastAbove, down, CastAbove + SpeculativeReach, out GroundHit hit)) continue;
                Vec3 nrm = hit.Normal;
                double pen = Vec3.Dot(hit.Point - p, nrm); // > 0: corner below the surface
                if (pen < -SpeculativeReach) continue;
                int c = _count++;
                _r[c] = p - com; _n[c] = nrm;
                Vec3 t1 = Math.Abs(nrm.x) < 0.9 ? Vec3.Cross(nrm, Vec3.Right).Normalized : Vec3.Cross(nrm, Vec3.Forward).Normalized;
                _t1[c] = t1; _t2[c] = Vec3.Cross(nrm, t1);
                // pen >= 0: implicit spring-damper target.  pen < 0 (above): free approach up to the gap this step
                // (speculative, no tunnelling); only the predicted part below the surface feels the soft contact, so
                // the damper never pushes a corner that is still above the road.
                _mn[c] = EffMass(_r[c], nrm); _mt1[c] = EffMass(_r[c], t1); _mt2[c] = EffMass(_r[c], _t2[c]);
                double k = _mn[c] * omega * omega, kc = k * dt + 2 * DampingRatio * _mn[c] * omega;
                _rhs[c] = pen >= 0 ? pen * k / kc : pen / dt;
                _sc[c] = 1.0 / (dt * kc);
                _soft[c] = 1.0 / (1.0 / _mn[c] + _sc[c]);
                _jn[c] = 0; _jt1[c] = 0; _jt2[c] = 0;
                if (pen > MaxPenetration) { MaxPenetration = pen; DeepestCorner = i; }
                if (pen > 0) SpringEnergy += 0.5 * k * pen * pen;
            }
            return _count > 0;
        }

        /// <summary>Solves the contact wrench against the host's predicted end-of-step velocities.</summary>
        public void Solve(double dt, Vec3 v, Vec3 w)
        {
            Vec3 jLin = Vec3.Zero, jAng = Vec3.Zero;
            for (int it = 0; it < Iterations; it++)
            {
                for (int c = 0; c < _count; c++)
                {
                    Vec3 r = _r[c];
                    // normal: implicit spring-damper, unilateral (j >= 0: the road only pushes)
                    double vn = Vec3.Dot(v + Vec3.Cross(w, r), _n[c]);
                    double dj = _soft[c] * (_rhs[c] - vn - _sc[c] * _jn[c]);
                    double jOld = _jn[c];
                    _jn[c] = Math.Max(0, jOld + dj);
                    dj = _jn[c] - jOld;
                    if (dj != 0) Apply(r, _n[c] * dj, ref v, ref w, ref jLin, ref jAng);
                    // friction (circular Coulomb cone on the accumulated tangential impulse)
                    Vec3 vp = v + Vec3.Cross(w, r);
                    double a1 = _jt1[c] - _mt1[c] * Vec3.Dot(vp, _t1[c]);
                    double a2 = _jt2[c] - _mt2[c] * Vec3.Dot(vp, _t2[c]);
                    double lim = Friction * _jn[c];
                    double mag = Math.Sqrt(a1 * a1 + a2 * a2);
                    if (mag > lim) { double s = mag > 1e-12 ? lim / mag : 0; a1 *= s; a2 *= s; }
                    double d1 = a1 - _jt1[c], d2 = a2 - _jt2[c];
                    _jt1[c] = a1; _jt2[c] = a2;
                    if (d1 != 0 || d2 != 0) Apply(r, _t1[c] * d1 + _t2[c] * d2, ref v, ref w, ref jLin, ref jAng);
                }
            }
            int active = 0; double jnSum = 0;
            for (int c = 0; c < _count; c++) if (_jn[c] > 0) { active++; jnSum += _jn[c]; }
            ActiveContacts = active; NormalImpulse = jnSum;
            Force = jLin / dt;
            Torque = jAng / dt;
        }

        Vec3 InvInertiaWorld(Vec3 x) => _rotation * (_invInertiaLocal * _rotation.InverseRotate(x));
        double EffMass(Vec3 r, Vec3 d)
        {
            Vec3 rd = Vec3.Cross(r, d);
            double k = 1.0 / _mass + Vec3.Dot(rd, InvInertiaWorld(rd));
            return 1.0 / k;
        }

        void Apply(Vec3 r, Vec3 j, ref Vec3 v, ref Vec3 w, ref Vec3 jLin, ref Vec3 jAng)
        {
            Vec3 l = Vec3.Cross(r, j);
            v += j / _mass;
            w += InvInertiaWorld(l);
            jLin += j; jAng += l;
        }

    }
}
