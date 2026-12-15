using NUnit.Framework;

namespace Game.Tests
{
    public sealed class SkinCatalogTests
    {
        [Test]
        public void ValidatePackagesAndSelection() => Game.Editor.SkinValidation.Validate();
    }
}
