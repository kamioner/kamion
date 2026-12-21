using System;
using System.IO;
using System.Collections.Generic;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;

// Local orthogonal axes: x along border, z into scene. Double-sided triangle replay.
sealed class Drive : IGroundQuery
{
    readonly List<(Vec3 a,Vec3 u,Vec3 v,Vec3 n)> mesh=new();
    Drive(int key)
    {
        using var r=new BinaryReader(File.OpenRead($"{key}.bin"));
        Vec3 Read()
        {
            double x=r.ReadDouble(), z=r.ReadDouble();
            return new Vec3(x,r.ReadDouble(),z);
        }
        while (r.BaseStream.Position<r.BaseStream.Length)
        {
            var a=Read();
            var u=Read()-a;
            var v=Read()-a;
            var n=Vec3.Cross(u,v).Normalized;
            if (Math.Abs(n.y)>.01) mesh.Add((a,u,v,n.y<0 ? -n : n));
        }
    }

    public bool Raycast(Vec3 origin,Vec3 direction,double maxDistance,out GroundHit hit)
    {
        hit=default;
        bool found=false;
        foreach (var (a,u,v,n) in mesh)
        {
            var p=Vec3.Cross(direction,v);
            double det=Vec3.Dot(u,p);
            if (Math.Abs(det)<1e-12) continue;
            var w=origin-a;
            double s=Vec3.Dot(w,p)/det;
            if (s<0 || s>1) continue;
            var q=Vec3.Cross(w,u);
            double t=Vec3.Dot(direction,q)/det;
            if (t<0 || t+s>1) continue;
            double d=Vec3.Dot(v,q)/det;
            if (d<0 || d>maxDistance) continue;
            maxDistance=d;
            hit=new GroundHit { Distance=d, Normal=n, Point=origin+direction*d,
                FrictionScale=1, RollingResistanceScale=1 };
            found=true;
        }
        return found;
    }

    double Height(Vec3 p)
    {
        if (!Raycast(p+Vec3.Up*500,-Vec3.Up,1000,out var h)) throw new InvalidDataException();
        return h.Point.y;
    }

    static void Main()
    {
        var defs=DefinitionSet.LoadDirectory("sim/Physics/Definitions/Data");
        foreach (var (key,x,slope) in new[]{(301,301d,0d),(49,49.44,-1615d/1392),(1624,1624.48,159d/597)})
        foreach (int dir in new[]{1,-1})
        {
            var ground=new Drive(key);
            var model=defs.CreateModel("tractor_4x2_generic",new SolverSettings());
            var body=new RigidBody6Dof(model.MassProps);
            var forward=new Vec3(slope,0,1).Normalized*dir;
            var start=new Vec3(x,0,0)-forward*5.5;
            double y=ground.Height(start);
            double pitch=Math.Atan2(y-ground.Height(start+forward*3.7),3.7);
            body.Position=start+Vec3.Up*y;
            body.Rotation=Quat.AngleAxis(Math.Atan2(forward.x,forward.z),Vec3.Up)*Quat.AngleAxis(pitch,new Vec3(1,0,0));
            // WORKING_VALUE: solo rolling start 4 m/s, 5 ms, default input.
            body.Velocity=forward*4;
            model.InitializeMoving(4,0);
            model.InitParking(false);
            int steps=0,lost=0,unloaded=0;
            while (body.Position.z*dir<1.5 && steps<1000)
            {
                model.Step(.005,body.State,default,ground);
                foreach (var w in model.Wheels)
                {
                    if (!w.Contact) lost++;
                    if (!(w.Fz>0)) unloaded++;
                }
                body.Integrate(.005,model.TotalForce,model.TotalTorque);
                steps++;
            }
            Console.WriteLine($"{key} dir={dir} steps={steps} lost={lost} unloaded={unloaded} end={body.Position.z:F3}");
            if (!(body.Position.z*dir>=1.5) || lost>0 || unloaded>0) Environment.ExitCode=1;
        }
    }
}
