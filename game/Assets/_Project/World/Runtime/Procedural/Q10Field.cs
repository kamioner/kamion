using System;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        Material Q10FieldMaterial(long eastCm,long northCm)
        {
            var template=Resources.Load<Material>("Q10Field");
            if (!template) throw new InvalidOperationException("Missing Q10Field material");
            var material=Own(new Material(template) { name="NMT" });
            // WORKING_VALUE periods. Reduce in centimetres before conversion to float.
            float Phase(long corner,int period)=>(corner+102400)%period*.01f;
            material.SetVector("_Q10Phase",new Vector4(Phase(eastCm,700),Phase(northCm,700),
                Phase(eastCm,5300),Phase(northCm,5300)));
            material.SetVector("_Q10Rows",new Vector4(Phase(eastCm,204800),Phase(northCm,204800),0,0));
            return material;
        }
    }
}
