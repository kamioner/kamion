using System.Collections.Generic;
using System.Linq;
using Game.UI.Skins.MainMenu;
using Xunit;

namespace HudRunner.Tests
{
    public class MainMenuModelTests
    {
        static readonly PlaceChoice[] Places = { new PlaceChoice("tykocin", "Tykocin") };
        static SavedGame Saved(string destination = null) => new SavedGame
            { Company = "Trans Biebrza", Balance = 1246m, Place = "Tykocin", Destination = destination, Cargo = destination == null ? null : "Palety" };
        static MenuCommand[] Shown(MainMenuModel m) => MainMenuModel.Order.Where(m.Shows).ToArray();

        [Fact]
        public void NewPlayerStartsTheFirstCourseWithOnePress()
        {
            var names = new List<string>();
            var m = new MainMenuModel { Places = Places, StartNew = n => { names.Add(n); return null; } };
            Assert.Equal(new[] { MenuCommand.FirstCourse, MenuCommand.FreeDrive, MenuCommand.Settings, MenuCommand.About, MenuCommand.Quit }, Shown(m));
            Assert.Equal(MenuCommand.FirstCourse, m.First);
            m.Run(m.First);
            m.Run(m.First);
            Assert.Equal(new[] { "Moja firma" }, names);
            Assert.True(m.Loading);
        }

        [Fact]
        public void ReturningPlayerContinuesWithPlaceLoadAndBalance()
        {
            int starts = 0;
            var m = new MainMenuModel(Saved("Magazyn")) { Places = Places, Continue = () => starts++ };
            Assert.Equal(MenuCommand.Continue, m.First);
            Assert.DoesNotContain(MenuCommand.FirstCourse, Shown(m));
            Assert.Contains(MenuCommand.NewGame, Shown(m));
            Assert.Equal("Palety\nDokąd: Magazyn\nPostój: Tykocin", m.Detail(MenuCommand.Continue));
            Assert.EndsWith("246 zł", m.Balance);
            m.Run(MenuCommand.Continue);
            m.Run(MenuCommand.Continue);
            Assert.Equal(1, starts);
            Assert.Equal("Postój: Tykocin", new MainMenuModel(Saved()).Detail(MenuCommand.Continue));
        }

        [Fact]
        public void FreeDriveWaitsForTheOpenDelivery()
        {
            string place = null;
            var busy = new MainMenuModel(Saved("Magazyn")) { Places = Places, Drive = id => place = id };
            Assert.False(busy.Enabled(MenuCommand.FreeDrive));
            Assert.NotEqual("", busy.Detail(MenuCommand.FreeDrive));
            busy.DriveFrom("tykocin");
            Assert.Null(place);
            var free = new MainMenuModel(Saved()) { Places = Places, Drive = id => place = id };
            free.Run(MenuCommand.FreeDrive);
            Assert.Equal(MenuPage.FreeDrive, free.Page);
            free.DriveFrom("tykocin");
            Assert.Equal("tykocin", place);
            Assert.True(free.Loading);
        }

        [Fact]
        public void BlockedSaveMovesTheFocusToNewGame()
        {
            var save = Saved("Magazyn");
            save.Problem = "Brak miejsca";
            var m = new MainMenuModel(save) { Continue = () => Assert.Fail("start") };
            Assert.True(m.Shows(MenuCommand.Continue));
            Assert.Equal(MenuCommand.NewGame, m.First);
            Assert.Equal("Brak miejsca", m.Notice);
            m.Run(MenuCommand.Continue);
            Assert.False(m.Loading);
        }

        [Fact]
        public void UnreadableSaveStillStartsANewGame()
        {
            var m = new MainMenuModel(null, null, "Nie można odczytać") { StartNew = _ => null };
            Assert.Equal("Nie można odczytać", m.Notice);
            Assert.True(m.Enabled(m.First));
        }

        [Fact]
        public void ReadFailureRetriesWithoutStartingOrReplacingTheCompany()
        {
            int retries = 0;
            var m = new MainMenuModel(null, null, "Nie odczytano firmy")
            {
                RetryRead = () => retries++, Continue = () => Assert.Fail("start"),
                StartNew = _ => throw new System.Exception(), Places = Places
            };
            Assert.True(m.ReadFailed);
            Assert.Equal(MenuCommand.Continue, m.First);
            Assert.False(m.Shows(MenuCommand.FreeDrive));
            Assert.False(m.Shows(MenuCommand.FirstCourse));
            Assert.True(m.Shows(MenuCommand.NewGame));
            m.Run(m.First);
            Assert.False(m.Loading);
            Assert.Equal(1, retries);
        }

        [Fact]
        public void NewGameChecksTheName()
        {
            string started = null;
            var m = new MainMenuModel(Saved(), new[] { new CompanyChoice("a", "Trans Biebrza", 0), new CompanyChoice("b", "Moja firma", 0) })
                { StartNew = n => { started = n; return null; } };
            Assert.Equal("Moja firma 2", m.DraftName);
            m.Run(MenuCommand.NewGame);
            Assert.Equal(MenuPage.NewGame, m.Page);
            foreach (string bad in new[] { "  ", "trans biebrza", new string('a', 33), "\n", null })
            {
                m.DraftName = bad;
                Assert.False(m.ConfirmName());
                Assert.NotEqual("", m.Error);
            }
            Assert.Null(started);
            m.DraftName = " Nowa\n Spedycja ";
            Assert.True(m.ConfirmName());
            Assert.Equal("Nowa Spedycja", started);
            Assert.False(m.Back());
        }

        [Fact]
        public void FailedStartShowsWhyAndCanBeRepeated()
        {
            string answer = "Brak miejsca na dysku";
            var m = new MainMenuModel { StartNew = _ => answer };
            m.Run(MenuCommand.FirstCourse);
            Assert.False(m.Loading);
            Assert.Equal(answer, m.Notice);
            answer = null;
            m.Run(MenuCommand.FirstCourse);
            Assert.True(m.Loading);
        }

        [Fact]
        public void CompaniesAndBack()
        {
            var two = new[] { new CompanyChoice("a", "Trans Biebrza", 0), new CompanyChoice("b", "Druga", 0) };
            string chosen = null;
            var m = new MainMenuModel(Saved(), two) { SelectCompany = id => { chosen = id; return null; } };
            Assert.True(m.Shows(MenuCommand.Companies));
            Assert.False(new MainMenuModel(Saved(), two.Take(1).ToArray()).Shows(MenuCommand.Companies));
            Assert.True(new MainMenuModel(null, two.Take(1).ToArray()).Shows(MenuCommand.Companies));
            m.Run(MenuCommand.Companies);
            Assert.True(m.Choose("b"));
            Assert.Equal("b", chosen);
            Assert.True(m.Back());
            Assert.Equal(MenuPage.Home, m.Page);
            Assert.False(m.Back());
        }

        [Fact]
        public void OutsideNoticeGoesAwayWithTheNextCommand()
        {
            var m = new MainMenuModel(Saved());
            m.ShowNotice("Brak wolnego miejsca");
            Assert.Equal("Brak wolnego miejsca", m.Notice);
            m.Run(MenuCommand.Settings);
            Assert.Equal("", m.Notice);
        }
    }
}
