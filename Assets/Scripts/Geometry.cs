using System;
using System.Collections.Generic;

namespace Yunting.Core
{
    // The only coordinate conversion is done at import. Unity's positive Y rotation
    // maps +X toward -Z. Double precision is used for predicates, not serialization.
    internal struct Planar
    {
        public readonly double X, Z;
        public Planar(double x, double z) { X = x; Z = z; }
        public static Planar operator +(Planar a, Planar b) { return new Planar(a.X + b.X, a.Z + b.Z); }
        public static Planar operator -(Planar a, Planar b) { return new Planar(a.X - b.X, a.Z - b.Z); }
        public static Planar operator *(Planar a, double k) { return new Planar(a.X * k, a.Z * k); }
        public double Dot(Planar v) { return X * v.X + Z * v.Z; }
        public double LengthSq { get { return X * X + Z * Z; } }
    }

    internal struct Footprint
    {
        // Metres. Allow flush contacts and 5 mm of placement / export tolerance.
        // The extra micrometre absorbs float round-off in typical room coordinates.
        internal const double Skin = .005001;
        internal const double Rad = Math.PI / 180;
        public readonly Planar C, U, V;
        public readonly double A, B, H;

        public Footprint(Planar origin, double yaw, double w, double d, double h, bool fromHinge)
        {
            double theta = (yaw % 360) * Rad;
            double cos = Math.Cos(theta), sin = Math.Sin(theta);
            U = new Planar(cos, -sin);
            V = new Planar(sin, cos);
            A = w * .5;
            B = d * .5;
            H = h;
            C = fromHinge ? origin + U * A : origin;
        }

        public Planar Corner(int index)
        {
            return C + U * ((index & 1) == 0 ? A : -A) + V * ((index & 2) == 0 ? B : -B);
        }

        public double Radius(Planar axis)
        {
            return Math.Abs(U.Dot(axis)) * A + Math.Abs(V.Dot(axis)) * B;
        }

        public bool Beyond(Floor floor)
        {
            double ex = Math.Abs(U.X) * A + Math.Abs(V.X) * B;
            double ez = Math.Abs(U.Z) * A + Math.Abs(V.Z) * B;
            return C.X - ex < floor.minX - Skin || C.X + ex > floor.maxX + Skin ||
                   C.Z - ez < floor.minZ - Skin || C.Z + ez > floor.maxZ + Skin;
        }

        public double DistanceSquared(Planar p)
        {
            Planar delta = p - C;
            double dx = Math.Max(0, Math.Abs(delta.Dot(U)) - A);
            double dz = Math.Max(0, Math.Abs(delta.Dot(V)) - B);
            return dx * dx + dz * dz;
        }

        // Minimum penetration along the two axes of each box. Both are floor-mounted.
        public double Depth(Footprint b)
        {
            Planar d = b.C - C;
            double cs = Math.Abs(U.Dot(b.U)), sn = Math.Abs(V.Dot(b.U));
            double x = A + b.A * cs + b.B * sn - Math.Abs(d.Dot(U));
            double z = B + b.A * sn + b.B * cs - Math.Abs(d.Dot(V));
            double u = b.A + A * cs + B * sn - Math.Abs(d.Dot(b.U));
            double v = b.B + A * sn + B * cs - Math.Abs(d.Dot(b.V));
            return Math.Min(Math.Min(H, b.H), Math.Min(Math.Min(x, z), Math.Min(u, v)));
        }
    }

    internal static class DoorSweep
    {
        const double Tau = 2 * Math.PI;
        const double Skin = Footprint.Skin;

        internal static Footprint At(Door leaf, double t)
        {
            return new Footprint(new Planar(leaf.x + t * leaf.dx, leaf.z + t * leaf.dz),
                leaf.yaw + t * leaf.angle, leaf.w, leaf.d, leaf.h, true);
        }

        // Intersect the open time interval of overlap on each fixed SAT axis.
        static bool Clip(Planar axis, Footprint leaf, Footprint item, Planar delta, ref double lo, ref double hi)
        {
            double d = (leaf.C - item.C).Dot(axis);
            double speed = delta.Dot(axis);
            double r = leaf.Radius(axis) + item.Radius(axis) - Skin;
            if (r <= 0) return false;
            if (Math.Abs(speed) <= 1e-14) return Math.Abs(d) < r;
            double t0 = (-r - d) / speed, t1 = (r - d) / speed;
            lo = Math.Max(lo, Math.Min(t0, t1));
            hi = Math.Min(hi, Math.Max(t0, t1));
            return lo < hi;
        }

        static bool Sliding(Door door, Footprint item, out float hit)
        {
            Footprint leaf = At(door, 0);
            Planar delta = new Planar(door.dx, door.dz);
            double lo = 0, hi = 1;
            hit = 0;
            if (!Clip(leaf.U, leaf, item, delta, ref lo, ref hi) ||
                !Clip(leaf.V, leaf, item, delta, ref lo, ref hi) ||
                !Clip(item.U, leaf, item, delta, ref lo, ref hi) ||
                !Clip(item.V, leaf, item, delta, ref lo, ref hi)) return false;
            hit = (float)(.5 * (lo + hi));
            return At(door, hit).Depth(item) > Skin;
        }

        static void AddRoot(List<double> cuts, double theta, double span)
        {
            theta %= Tau;
            if (theta < 0) theta += Tau;
            if (theta > 0 && theta < span) cuts.Add(theta / span);
        }

        // Signed distance to each side is a*cos(theta) + b*sin(theta) - c.
        // Include every root, even if this corner is not currently the support point.
        static void Corners(List<double> cuts, Planar corner, Planar origin, Planar axis,
                            double half, double sign, double span)
        {
            double a = corner.Dot(axis);
            double b = sign * (corner.Z * axis.X - corner.X * axis.Z);
            double radius = Math.Sqrt(a*a + b*b);
            if (radius == 0) return;
            double centre = origin.Dot(axis);
            double phi = Math.Atan2(b, a);
            for (int side = -1; side <= 1; side += 2)
            {
                double v = (side * (half - Skin) - centre) / radius;
                if (v < -1 || v > 1) continue;
                double d = Math.Acos(v);
                AddRoot(cuts, phi + d, span);
                AddRoot(cuts, phi - d, span);
            }
        }

        // No fixed angular step. Each of the eight directed SAT inequalities keeps
        // its truth value between consecutive corner/plane events. Test one point
        // per interval, returning an actual, reproducible colliding pose.
        internal static bool Intersects(Door door, Footprint item, out float hit)
        {
            hit = 0;
            if (Math.Min(door.h, item.H) <= Skin) return false;
            if (door.angle == 0) return Sliding(door, item, out hit);

            Planar pivot = new Planar(door.x, door.z);
            double r2 = (double)door.w * door.w + .25 * door.d * door.d;
            if (item.DistanceSquared(pivot) > r2) return false;

            var leaf = At(door, 0);
            List<double> cuts = new List<double>(66) { 0, 1 };
            double sign = Math.Sign(door.angle);
            double span = Math.Abs(door.angle) * Footprint.Rad;
            for (int i = 0; i < 4; ++i)
            {
                Planar p = leaf.Corner(i) - pivot;
                Corners(cuts, p, pivot - item.C, item.U, item.A, sign, span);
                Corners(cuts, p, pivot - item.C, item.V, item.B, sign, span);
                // Rotate the item backwards in the door's closed reference frame.
                Planar q = item.Corner(i) - pivot;
                Corners(cuts, q, pivot - leaf.C, leaf.U, leaf.A, -sign, span);
                Corners(cuts, q, pivot - leaf.C, leaf.V, leaf.B, -sign, span);
            }
            cuts.Sort();
            double best = Skin;
            for (int i = 1; i < cuts.Count; ++i)
            {
                if (cuts[i] == cuts[i-1]) continue;
                float t = (float)(.5 * (cuts[i - 1] + cuts[i]));
                double depth = At(door, t).Depth(item);
                if (depth > best)
                {
                    hit = t;
                    best = depth;
                }
            }
            return best > Skin;
        }
    }
}
