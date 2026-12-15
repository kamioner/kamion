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
        string original;
        public bool Dirty => original != null && original != SkinCatalog.Current.Info.id;
        public void Begin() => original = SkinCatalog.Current.Info.id;
        public void Step(int delta)
        {
            var skins = SkinCatalog.Items;
            int next = (SkinCatalog.Index + delta + skins.Count) % skins.Count;
            SkinCatalog.Select(skins[next].Info.id, false);
        }
        public void Default() => SkinCatalog.Select("dysp", false);
        public void Apply()
        {
            if (!Dirty) return;
            Begin();
            SkinCatalog.Select(original, true);
        }
        public void Cancel()
        {
            if (Dirty) SkinCatalog.Select(original, false);
            original = null;
        }
    }
}
