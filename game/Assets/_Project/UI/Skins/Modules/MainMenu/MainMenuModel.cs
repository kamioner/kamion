using System;
using System.Collections.Generic;
using System.Text;

namespace Game.UI.Skins.MainMenu
{
    public enum MenuPage { Home, NewGame, FreeDrive, Companies, Keys }

    public enum MenuCommand { Continue, FirstCourse, NewGame, FreeDrive, Companies, Settings, About, Quit, Resume, Keys, Exit }

    /// <summary>What the menu shows about the active company.</summary>
    public sealed class SavedGame
    {
        public string Company = "";
        public decimal Balance;
        /// <summary>Last saved place, null when the company has not driven yet.</summary>
        public string Place;
        /// <summary>Load and destination of the open delivery, null without one.</summary>
        public string Cargo, Destination;
        /// <summary>Why the game cannot be continued, null when it can.</summary>
        public string Problem;
    }

    /// <summary>A place where a free drive can start.</summary>
    public readonly struct PlaceChoice
    {
        public readonly string Id, Name;
        public PlaceChoice(string id, string name) { Id = id; Name = name; }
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
            MenuCommand.Continue, MenuCommand.FirstCourse, MenuCommand.NewGame, MenuCommand.FreeDrive,
            MenuCommand.Companies, MenuCommand.Resume, MenuCommand.Keys, MenuCommand.Settings, MenuCommand.About, MenuCommand.Quit, MenuCommand.Exit
        };

        readonly string readError;
        string notice = "";
        public PauseState Pause { get; }
        public SavedGame Save { get; }
        public IReadOnlyList<CompanyChoice> Companies { get; }
        public IReadOnlyList<PlaceChoice> Places = Array.Empty<PlaceChoice>();
        /// <summary>Short text of the first course, "" = this build has none.</summary>
        public string FirstCourse = "";
        public MenuPage Page { get; private set; }
        /// <summary>Set once a game starts, so a second press cannot start it again.</summary>
        public bool Loading { get; private set; }
        public string DraftName;
        public string Error { get; private set; } = "";

        public Action Continue, Settings, About, Quit, RetryRead;
        public bool ReadFailed => RetryRead != null && !string.IsNullOrEmpty(readError);
        /// <summary>Creates the company and starts. Returns a message for the player on failure, null on success.</summary>
        public Func<string, string> StartNew;
        /// <summary>Selects a company by id. Returns a message on failure, null on success.</summary>
        public Func<string, string> SelectCompany;

        /// <summary>Starts a free drive at a place id.</summary>
        public Action<string> Drive;

        /// <param name="save">null = nothing to continue yet.</param>
        /// <param name="readError">Message when the saved games could not be read.</param>
        public MainMenuModel(SavedGame save = null, IReadOnlyList<CompanyChoice> companies = null, string readError = null, PauseState pause = null)
        {
            Pause = pause;
            Save = save;
            Companies = companies ?? Array.Empty<CompanyChoice>();
            this.readError = readError;
            DraftName = FreeName();
        }

        public bool Shows(MenuCommand command) => Pause != null
            ? command == MenuCommand.Resume || command == MenuCommand.Keys || command == MenuCommand.Settings || command == MenuCommand.Exit
            : command switch
        {
            MenuCommand.Resume or MenuCommand.Keys or MenuCommand.Exit => false,
            MenuCommand.Continue => Save != null || ReadFailed,
            MenuCommand.FirstCourse => Save == null && !ReadFailed,
            MenuCommand.NewGame => Save != null || ReadFailed,
            MenuCommand.FreeDrive => Places.Count > 0 && !ReadFailed,
            MenuCommand.Companies => Companies.Count > (Save != null ? 1 : 0),
            _ => true
        };

        public bool Enabled(MenuCommand command) =>
            !Loading && Shows(command) && (command != MenuCommand.Continue || Save?.Problem == null) &&
            // An open delivery resumes as soon as a region loads, so a free drive would jump to it.
            (command != MenuCommand.FreeDrive || Save?.Destination == null);

        /// <summary>The command that has the focus when the menu opens.</summary>
        public MenuCommand First => Pause != null ? MenuCommand.Resume : Enabled(MenuCommand.Continue) ? MenuCommand.Continue
            : Save == null ? MenuCommand.FirstCourse : MenuCommand.NewGame;

        public string Detail(MenuCommand command) => command switch
        {
            MenuCommand.Continue when Save?.Destination != null =>
                (Save.Cargo ?? "Ładunek") + "\nDokąd: " + Save.Destination + (Save.Place != null ? "\nPostój: " + Save.Place : ""),
            MenuCommand.Continue when Save?.Place != null => "Postój: " + Save.Place,
            MenuCommand.FirstCourse => FirstCourse,
            MenuCommand.FreeDrive when Save?.Destination != null => "Najpierw dokończ rozpoczęty kurs",
            _ => ""
        };

        /// <summary>One message above the list, "" = none.</summary>
        public string Notice => notice.Length > 0 ? notice : Error.Length > 0 && Page == MenuPage.Home ? Error : Save?.Problem ?? readError ?? "";

        /// <summary>A message from outside, for example why the last start failed. Gone after the next command.</summary>
        public void ShowNotice(string text) => notice = text ?? "";

        public string Balance => Save == null ? "" : ReceiptMoney.Amount(Save.Balance);

        public string NewGameNote => Save == null ? "" : $"Firma „{Save.Company}” zostaje zapisana. Wrócisz do niej przyciskiem „Zmień firmę”.";

        public void Run(MenuCommand command)
        {
            if (!Enabled(command)) return;
            Error = notice = "";
            switch (command)
            {
                case MenuCommand.Continue when ReadFailed: RetryRead(); break;
                case MenuCommand.Resume: Loading = true; Pause.Resume(); break;
                case MenuCommand.Keys: Page = Page == MenuPage.Keys ? MenuPage.Home : MenuPage.Keys; break;
                case MenuCommand.Exit:
                    if (Pause.Save())
                    {
                        Loading = true;
                        Pause.Exit();
                    }
                    else notice = "Nie udało się zapisać. Spróbuj ponownie.";
                    break;
                case MenuCommand.Continue: Loading = Continue != null; Continue?.Invoke(); break;
                case MenuCommand.FirstCourse: Start(Clean(DraftName)); break;
                case MenuCommand.NewGame: Page = MenuPage.NewGame; break;
                case MenuCommand.FreeDrive: Page = MenuPage.FreeDrive; break;
                case MenuCommand.Companies: Page = MenuPage.Companies; break;
                case MenuCommand.Settings: Page = MenuPage.Home; Settings?.Invoke(); break;
                case MenuCommand.About: About?.Invoke(); break;
                case MenuCommand.Quit: Quit?.Invoke(); break;
            }
        }

        /// <summary>Esc / pad B. Resume from pause, stay on the boot screen.</summary>
        public bool Back()
        {
            if (Loading) return false;
            if (Page == MenuPage.Home)
            {
                if (Pause == null) return false;
                Run(MenuCommand.Resume);
                return true;
            }
            Page = MenuPage.Home;
            Error = "";
            return true;
        }

        bool Start(string name)
        {
            if (StartNew == null) return false;
            Error = StartNew(name) ?? "";
            return Loading = Error.Length == 0;
        }

        public void DriveFrom(string place)
        {
            if (Drive == null || !Enabled(MenuCommand.FreeDrive)) return;
            Loading = true;
            Drive(place);
        }

        /// <summary>Checks the company name and starts its first course.</summary>
        public bool ConfirmName()
        {
            if (Loading) return false;
            string name = Clean(DraftName);
            if (name.Length == 0) Error = "Wpisz nazwę firmy.";
            else if (name.Length > MaxNameLength) Error = $"Nazwa może mieć najwyżej {MaxNameLength} znaki.";
            else if (Taken(name)) Error = "Masz już firmę o tej nazwie.";
            else return Start(name);
            return false;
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
