using System;

namespace TileLab
{
    // Q5-09 integration candidate. Coordinates relative to the KTL centre, absolute EVRF.
    public static class SceneContact
    {
        // authored_overrides: first scene edge segments, along / depth / EVRF metres.
        // Taper the matching gravel lip to zero at the next scene vertex.
        public static readonly (float x,float h,float dx,float d,float dh,float width)[] Lips =
        {
            (45.235f,136.264f,44.622f,.529f,136.279f,-.155f),
            (53.659f,136.264f,48.213f,4.695f,136.279f,.151f),
            (1621.619f,138.259f,1622.835f,4.572f,138.241f,-.149f),
            (1627.311f,138.259f,1628.151f,3.159f,138.241f,.149f)
        };
        public static (int e,int h,int n) Fit(string id, float endN, float east, float north,
            bool towardsScene, int column, int e, int h, int n)
        {
            if (id != "podlaskie-090-108" || east <= 1008) return (e,h,n);
            // authored_overrides: scene road_collision at E=758539, in centimetres
            // along the west border from N=613631. Source: probe.py scene vertices.
            int centre, left, right, crown, rim;
            if (Math.Abs(1024-endN-49.44) < .03)
                (centre,left,right,crown,rim) = (4945,4523,5366,13632,13626);
            else if (Math.Abs(1024-endN-1624.48) < .03)
                (centre,left,right,crown,rim) = (162446,162162,162731,13831,13826);
            else return (e,h,n);

            // WORKING_VALUE: rotate over 16 m. A 15 cm lip accommodates oblique
            // cuts on the scene side. Preserve the measured crossfall at the rim.
            int k = (column-2)*(towardsScene ? 1 : -1);
            int along = k == 0 ? centre : k < 0 ? left : right;
            if (Math.Abs(k)==2) along += Math.Sign(k)*15;
            double weight = Math.Min(1,(east-1008)/16d);
            int Blend(int current, double target) => (int)Math.Round(current+(target-current)*weight);
            return (Blend(e,east*100d), Blend(h,k==0 ? crown : rim),
                Blend(n,102400-along+(north-endN)*100d));
        }
    }
}

