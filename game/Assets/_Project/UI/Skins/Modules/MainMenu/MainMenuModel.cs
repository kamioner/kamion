using System;
using System.Collections.Generic;
using System.Text;

namespace Game.UI.Skins.MainMenu
{
    public enum MenuPage { Home, NewGame, Companies }

    public enum MenuCommand { Continue, NewGame, Companies, Settings, About, Quit }

    /// <summary>What the menu shows about the active company.</summary>
    public sealed class SavedGame
    {
        public string Company = "";
        public decimal Balance;
        /// <summary>Last saved place, null when the company has not driven yet.</summary>
        public string Place;
        /// <summary>Destination of the open delivery, null without one.</summary>
        public string Destination;
        /// <summary>Why the game cannot be continued, null when it can.</summary>
        public string Problem;
    }

    public readonly struct CompanyChoice
    {
        public readonly string Id, Name;
        public readonly decimal Balance;
        public CompanyChoice(string id, string name, decimal balance) { Id = id; Name = name; Balance = balance; }
    }

    /// <summary>
    /// Rules of the main menu without Unity types: which commands exist, which one is first, texts, the new company form
    /// and the way back. The host supplies the actions; the view only draws this model.
    /// </summary>
    public sealed class MainMenuModel
    {
        public const int MaxNameLength = 32;
        public const string DefaultCompany = "Moja firma";
        public static readonly MenuCommand[] Order =
        {
            MenuCommand.Continue, MenuCommand.NewGame, MenuCommand.Companies,
            MenuCommand.Settings, MenuCommand.About, MenuCommand.Quit
        };

        readonly string readError;
        public SavedGame Save { get; }
        public IReadOnlyList<CompanyChoice> Companies { get; }
        public MenuPage Page { get; private set; }
        /// <summary>Set once a game starts, so a second press cannot start it again.</summary>
        public bool Loading { get; private set; }
        public string DraftName;
        public string Error { get; private set; } = "";

        public Action Continue, Settings, About, Quit;
        /// <summary>Creates the company and starts. Returns a message for the player on failure, null on success.</summary>
        public Func<string, string> StartNew;
        /// <summary>Selects a company by id. Returns a message on failure, null on success.</summary>
        public Func<string, string> SelectCompany;

        /// <param name="save">null = no company yet.</param>
        /// <param name="readError">Message when the saved games could not be read.</param>
        public MainMenuModel(SavedGame save = null, IReadOnlyList<CompanyChoice> companies = null, string readError = null)
        {
            Save = save;
            Companies = companies ?? Array.Empty<CompanyChoice>();
            this.readError = readError;
            DraftName = FreeName();
        }

        public bool Shows(MenuCommand command) => command switch
        {
            MenuCommand.Continue => Save != null,
            MenuCommand.Companies => Companies.Count > (Save != null ? 1 : 0),
            _ => true
        };

        public bool Enabled(MenuCommand command) =>
            !Loading && Shows(command) && (command != MenuCommand.Continue || Save.Problem == null);

        /// <summary>The command that has the focus when the menu opens.</summary>
        public MenuCommand First => Enabled(MenuCommand.Continue) ? MenuCommand.Continue : MenuCommand.NewGame;

        public string Detail(MenuCommand command) => command switch
        {
            MenuCommand.Continue when Save?.Destination != null => "W trasie: " + Save.Destination,
            MenuCommand.Continue when Save?.Place != null => "Postój: " + Save.Place,
            MenuCommand.NewGame when Save == null => "Załóż firmę i ruszaj w trasę",
            _ => ""
        };

        /// <summary>One message above the list, "" = none.</summary>
        public string Notice => Loading ? "Wczytywanie…" : Error.Length > 0 && Page == MenuPage.Home ? Error : Save?.Problem ?? readError ?? "";

        public string Balance => Save == null ? "" : ReceiptMoney.Amount(Save.Balance);

        public string NewGameNote => Save == null ? "Tak będzie się nazywać Twoja firma."
            : $"Firma „{Save.Company}” zostaje zapisana. Wrócisz do niej przyciskiem „Zmień firmę”.";

        public void Run(MenuCommand command)
        {
            if (!Enabled(command)) return;
            Error = "";
            switch (command)
            {
                case MenuCommand.Continue: Loading = Continue != null; Continue?.Invoke(); break;
                case MenuCommand.NewGame: Page = MenuPage.NewGame; break;
                case MenuCommand.Companies: Page = MenuPage.Companies; break;
                case MenuCommand.Settings: Settings?.Invoke(); break;
                case MenuCommand.About: About?.Invoke(); break;
                case MenuCommand.Quit: Quit?.Invoke(); break;
            }
        }

        /// <summary>Esc / pad B. False on the first page.</summary>
        public bool Back()
        {
            if (Loading || Page == MenuPage.Home) return false;
            Page = MenuPage.Home;
            Error = "";
            return true;
        }

        public bool ConfirmNewGame()
        {
            if (Loading || StartNew == null) return false;
            string name = Clean(DraftName);
            if (name.Length == 0) Error = "Wpisz nazwę firmy.";
            else if (name.Length > MaxNameLength) Error = $"Nazwa może mieć najwyżej {MaxNameLength} znaki.";
            else if (Taken(name)) Error = "Masz już firmę o tej nazwie.";
            else
            {
                Error = StartNew(name) ?? "";
                Loading = Error.Length == 0;
            }
            return Loading;
        }

        public bool Choose(string companyId)
        {
            if (Loading || SelectCompany == null) return false;
            Error = SelectCompany(companyId) ?? "";
            return Error.Length == 0;
        }

        bool Taken(string name)
        {
            if (Save != null && string.Equals(Save.Company, name, StringComparison.OrdinalIgnoreCase)) return true;
            foreach (var company in Companies)
                if (string.Equals(company.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        string FreeName()
        {
            string name = DefaultCompany;
            for (int i = 2; Taken(name); i++) name = DefaultCompany + " " + i;
            return name;
        }

        static string Clean(string text)
        {
            var clean = new StringBuilder();
            foreach (char c in text ?? "")
                if (!char.IsControl(c)) clean.Append(c);
            return clean.ToString().Trim();
        }
    }
}
