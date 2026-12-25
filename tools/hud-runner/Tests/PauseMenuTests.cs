using System;
using System.Linq;
using Game.UI.Skins.MainMenu;
using Xunit;

namespace HudRunner.Tests
{
    public class PauseMenuTests
    {
        static PauseState Sample() => new PauseState(true, "Palety · Magazyn → skład", 1234, 800,
            new DateTime(2026, 12, 26, 9, 5, 1));

        [Fact]
        public void OnlyTheDeliveryRouteMaySupplyRoadDistance()
        {
            var state = Sample();
            Assert.Equal("Palety", state.Cargo);
            Assert.Equal("Cel: Skład", state.Destination);
            Assert.Equal("Zostało 1,2 km", state.Remaining);
            Assert.Equal("Zapisano 26.12.2026 09:05:01", state.Checkpoint);
            var detour = new PauseState(true, "etap2-tam", double.NaN, 45, null);
            Assert.Equal("Ładunek", detour.Cargo);
            Assert.Equal("Miejsce dostawy", detour.Destination);
            Assert.Equal("45 m w linii prostej", detour.Remaining);
            Assert.DoesNotContain("Zapisano", detour.Checkpoint);
            var free = new PauseState(false, null, null, null, DateTime.Now);
            Assert.Equal("Jazda swobodna", free.Cargo);
            Assert.Empty(free.Remaining);
            Assert.DoesNotContain("Zapisano", free.Checkpoint);
        }

        [Fact]
        public void KeysBackAndSettingsNeverLeaveTheDrive()
        {
            var state = Sample();
            int resume = 0, settings = 0;
            state.Resume = () => resume++;
            var menu = new MainMenuModel(pause: state) { Settings = () => settings++ };
            Assert.Equal(MenuCommand.Resume, menu.First);
            Assert.Equal(new[] { MenuCommand.Resume, MenuCommand.Keys, MenuCommand.Settings, MenuCommand.Exit },
                MainMenuModel.Order.Where(menu.Enabled));
            menu.Run(MenuCommand.Keys);
            Assert.Equal(MenuPage.Keys, menu.Page);
            Assert.True(menu.Back());
            Assert.Equal(MenuPage.Home, menu.Page);
            menu.Run(MenuCommand.Settings);
            Assert.Equal(1, settings);
            Assert.Equal(0, resume);
            Assert.True(menu.Back());
            Assert.False(menu.Back());
            Assert.Equal(1, resume);
        }

        [Fact]
        public void FailedSaveKeepsPauseAndRetryExitsExactlyOnce()
        {
            int saves = 0, exits = 0;
            var state = Sample();
            state.Save = () => ++saves == 2;
            state.Exit = () => exits++;
            var menu = new MainMenuModel(pause: state);
            menu.Run(MenuCommand.Exit);
            Assert.Equal(0, exits);
            Assert.NotEmpty(menu.Notice);
            Assert.True(menu.Enabled(MenuCommand.Resume));
            menu.Run(MenuCommand.Exit);
            menu.Run(MenuCommand.Exit);
            Assert.Equal(2, saves);
            Assert.Equal(1, exits);
        }
    }
}
