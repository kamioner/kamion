using Game.Controls;

namespace Game.UI.Skins
{
    public sealed class HudReadout
    {
        int speed = int.MinValue;
        public string Speed { get; private set; }
        public string Gear { get; private set; }

        public bool SetSpeed(int next)
        {
            if (next == speed) return false;
            speed = next;
            Speed = HudTexts.Speed(next);
            return true;
        }

        public bool SetGear(string next)
        {
            if (ReferenceEquals(Gear, next)) return false;
            Gear = next;
            return true;
        }
    }

    public sealed class SkinChoice
    {
        const string DefaultId = "dysp";
        string original;
        string pending;
        public string SelectedId => pending ?? SkinCatalog.Current.Info.id;
        public Skin Selected
        {
            get
            {
                string id = SelectedId;
                var skins = SkinCatalog.Items;
                for (int i = 0; i < skins.Count; i++)
                    if (skins[i].Info.id == id) return skins[i];
                return SkinCatalog.Current;
            }
        }
        public bool Dirty => original != null && original != SelectedId;
        public void Begin()
        {
            original = SkinCatalog.Current.Info.id;
            pending = null;
        }
        public void Step(int delta)
        {
            var skins = SkinCatalog.Items;
            int current = SkinCatalog.Index;
            string id = SelectedId;
            for (int i = 0; i < skins.Count; i++)
                if (skins[i].Info.id == id) { current = i; break; }
            pending = null;
            int next = (current + delta + skins.Count) % skins.Count;
            SkinCatalog.Select(skins[next].Info.id, false);
        }
        public void Default() => pending = DefaultId;
        public void Apply()
        {
            if (original == null) return;
            string target = SelectedId;
            bool changed = original != target || target != SkinCatalog.Current.Info.id;
            original = target;
            pending = null;
            if (changed) SkinCatalog.Select(target, true);
        }
        public void Cancel()
        {
            if (original != null && original != SkinCatalog.Current.Info.id)
                SkinCatalog.Select(original, false);
            pending = null;
            original = null;
        }
    }
}
