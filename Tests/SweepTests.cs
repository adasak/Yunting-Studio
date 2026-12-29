using System;
using Yunting.Core;

internal static class SweepTests
{
    // Independent check at one pose. Project actual rectangle vertices on
    // the two edge normals of each polygon, without using Core's OBB code.
    struct Point
    {
        public double x, z;
        public Point(double x, double z) { this.x = x; this.z = z; }
    }

    static Point[] Rectangle(double x, double z, double yaw, double left, double right, double depth)
    {
        double c = Math.Cos(yaw * Math.PI / 180), s = Math.Sin(yaw * Math.PI / 180);
        Point[] vertices = new Point[4];
        for (int i = 0; i < 4; ++i)
        {
            double u = (i == 0 || i == 3) ? left : right;
            double v = (i < 2 ? -.5 : .5) * depth;
            vertices[i] = new Point(x + c*u + s*v, z - s*u + c*v);
        }
        return vertices;
    }

    static bool Gap(Point[] a, Point[] b)
    {
        for (int i = 0; i < 2; ++i)
        {
            double x = a[i+1].z - a[i].z, z = a[i].x - a[i+1].x;
            double margin = .005001 * Math.Sqrt(x*x + z*z);
            double lo = double.MaxValue, hi = double.MinValue, first = lo, last = hi;
            for (int j = 0; j < 4; ++j)
            {
                double p = a[j].x*x + a[j].z*z, q = b[j].x*x + b[j].z*z;
                lo = Math.Min(p, lo); hi = Math.Max(p, hi);
                first = Math.Min(q, first); last = Math.Max(q, last);
            }
            if (hi-first <= margin || last-lo <= margin) return true;
        }
        return false;
    }

    static bool Oracle(Door d, Item p, Model m, double t)
    {
        Point[] leaf = Rectangle(d.x + d.dx*t, d.z + d.dz*t, d.yaw + d.angle*t, 0, d.w, d.d);
        double hw = m.w * .5 * p.scale;
        Point[] item = Rectangle(p.x, p.z, p.yaw, -hw, hw, m.d * (double)p.scale);
        return Math.Min(d.h, m.h * (double)p.scale) > .005001 && !Gap(leaf, item) && !Gap(item, leaf);
    }

    static void Expect(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
    }

    // Neither endpoint collides. Sampling just the open and closed door misses both cases.
    static void InteriorHit(Door door, double x, double z)
    {
        var obstacle = new Footprint(new Planar(x, z), 0, .08, .08, .75, false);
        float time;
        Expect(DoorSweep.At(door, 0).Depth(obstacle) <= 0, "closed end");
        Expect(DoorSweep.At(door, 1).Depth(obstacle) <= 0, "open end");
        Expect(DoorSweep.Intersects(door, obstacle, out time), "sweep");
        Expect(time > 0 && time < 1 && DoorSweep.At(door, time).Depth(obstacle) > Footprint.Skin, "contact");
    }

    public static void Main(string[] args)
    {
        InteriorHit(new Door { w=1, h=2, d=.05f, angle=90 }, .55, -.55);
        InteriorHit(new Door { w=1, h=2, d=.05f, angle=-90 }, .55, .55);
        InteriorHit(new Door { w=1, h=2, d=.05f, dz=2 }, .5, 1);
        InteriorHit(new Door { w=1, h=2, d=.05f, dx=-3 }, -1, 0);
        Differential();
        CodecTests.Read(args[0]);
        Console.WriteLine("PASS: four deterministic sweeps and randomized comparisons");
    }

    static void Differential()
    {
        var random = new Random(3021);
        Func<float> r = () => (float)(random.NextDouble()*2-1);
        int found = 0;
        for (int test = 0; test < 800; ++test)
        {
            var model = new Model { w=.52f+.5f*r(), d=.34f+.31f*r(), h=.8f };
            var door = new Door {
                floor = 1, id = "leaf", w = 1.2f + r(), d = .1f + .09f*r(), h = 2,
                yaw = 720*r(), x = r(), z = r()
            };
            if (test % 2 == 0) { door.dx = 1.6f*r(); door.dz = 1.6f*r(); }
            else door.angle = (test % 11 == 0 ? 360 : (test % 9 == 0 ? -360 : 330*r()));
            var p = new Item { x=door.x+1.5f*r(), z=door.z+1.5f*r(), yaw=390*r() };
            p.scale = 1.1f + .8f*r();
            var shape = new Footprint(new Planar(p.x, p.z), p.yaw, model.w*(double)p.scale,
                                      model.d*(double)p.scale, model.h*(double)p.scale, false);
            float hit;
            if (DoorSweep.Intersects(door, shape, out hit))
            {
                ++found;
                Expect(hit >= 0 && hit <= 1 &&
                       Oracle(door, p, model, hit), "witness " + test);
            }
            else
            {
                // A sample hit proves a missed collision. A sample miss does not
                // disprove one, so positive results are checked at their own t.
                for (int i = 0; i <= 300; ++i)
                    if (Oracle(door, p, model, i/300.0))
                        throw new Exception("missed sweep " + test + ", sample " + i);
                Expect(true, "no sampled contact");
            }
        }
        Expect(found > 100 && found < 700, "mix of positive and negative cases");
        Console.WriteLine("Sweeps: 800 generated, {0} reproducible collisions", found);
    }
}
