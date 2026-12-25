using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.UI.Skins.MainMenu
{
    /// <summary>A snapshot taken once on pause. Bindings are read again after visiting settings.</summary>
    public sealed class PauseState
    {
        public readonly string Cargo, Destination, Remaining, Checkpoint;
        public Action Resume, Exit;
        public Func<bool> Save;
        public Func<IEnumerable<(string action, string keyboard, string pad)>> Bindings;

        public PauseState(bool delivery, string label, double? roadMetres, double? directMetres, DateTime? lastSave)
        {
            CourseCard.Split(label, out string cargo, out _, out string destination);
            Cargo = delivery ? cargo ?? "Ładunek" : "Jazda swobodna";
            Destination = destination != null ? "Cel: " + destination : delivery ? "Miejsce dostawy" : "";
            Remaining = Valid(roadMetres) ? "Zostało " + Distance(roadMetres.Value)
                : Valid(directMetres) ? Distance(directMetres.Value) + " w linii prostej"
                : delivery ? "Brak odległości do celu" : "";
            Checkpoint = !delivery ? "Bez zapisu pozycji"
                : lastSave.HasValue ? "Zapisano " + lastSave.Value.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture)
                : "Nie potwierdzono zapisu";
        }

        static bool Valid(double? metres) => metres >= 0 && !double.IsInfinity(metres.Value);

        static string Distance(double metres) => metres < 1000
            ? Math.Round(metres) + " m"
            : (metres / 1000).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " km";
    }
}
