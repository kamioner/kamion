namespace Game.UI.Navigation
{
    /// <summary>
    /// String table of the GPS (map, minimap, guidance). Language: PL (start language); every visible word lives here so a
    /// later localisation table swap touches one file (same convention as <see cref="Game.UI.CabDisplays.CabDisplayText"/>).
    /// </summary>
    public static class NavText
    {
        public const string Attribution = "© OpenStreetMap contributors";
        public const string Back = "Wróć";
        public const string ZoomIn = "+";
        public const string ZoomOut = "−";
        public const string Recenter = "Pojazd";
        public const string North = "N";
        public const string PlanRoute = "Wyznacz trasę";
        public const string ClearRoute = "Wyczyść trasę";
        public const string ClearPin = "Wyczyść";
        public const string Drive = "Jedź";
        public const string TapHint = "Wskaż cel na mapie";
        public const string Destination = "Cel";
        public const string Unnamed = "Droga bez nazwy";
        public const string StraightLine = "w linii prostej";
        public const string About = "ok.";
        public const string Minutes = "min";
        public const string OffRoad = "Wskaż cel bliżej drogi";
        public const string NoPath = "Brak dojazdu do tego miejsca";
        public const string OffReach = "Brak dojazdu w obrębie mapy. Znacznik przeniesiono.";
        public const string StartOffRoad = "Pojazd poza siecią dróg";
        public const string AlreadyThere = "Jesteś już w tym miejscu";
        // The map stays visible even when the rig is stopped and ready to unload.
        public const string DockTarget = "Rampa";
        public const string DockApproach = "Jedź do rampy";
        public const string ConfirmUnload = "Potwierdź rozładunek";
        public const string ReverseTrailer = "Zawróć i cofnij naczepę do rampy.";
        public const string FitTrailer = "Naczepa wystaje poza pole. Ustaw ją w całości w polu.";
        public const string StopRig = "Zatrzymaj ciągnik i naczepę.";
        public const string ApplyBrake = "Włącz hamulec postojowy.";
        public const string AttachCargo = "Podłącz naczepę z ładunkiem tego kursu.";
        public const string PaidStop = "Zapłacono. Zatrzymaj zestaw z podłączoną naczepą.";

        public const string ReverseStart = "Start cofania";
        public const string AlignTractor = "Ustaw ciągnik w żółtym polu";
        public const string BackToDock = "Cofnij do rampy";

        // The place is drawn on the ground (DockManoeuvre), so no clock bearing. While backing up the exact distance stands
        // at the reversing camera, a second number here would only disagree with it.
        public static string DockHint(string gateId, int hour, int metres, string correction, bool setup = false)
        {
            string target = setup ? ReverseStart : gateId == "se-dock-07" ? "Rampa 07" : DockTarget;
            string instruction = correction ?? DockApproach;
            return metres == 0 || (correction != null && !setup) ? $"{target} · {instruction}" :
                $"{target} · {metres} m · {instruction}";
        }

        public const string Arrived = "Cel osiągnięty";
        public const string OffRoute = "Poza trasą";
        public const string PointOfNoReturn = "Punkt bez powrotu";
        public const string Rerouting = "Nowa trasa";
        public const string Then = "potem";
        public const string Exit = "zjazd";
        public const string Paused = "Jazda wstrzymana";
        /// <summary>ADR 0302: destination of the multi-tile trip (button cycles the trips of the corridor).</summary>
        public const string TripButton = "Cel trasy";
        public const string TripNone = "brak";
        public const string TripPlanning = "Wyznaczanie trasy…";
        public const string CargoAbsent = "Brak ofert przewozu w tym wydaniu.";
        public const string CargoWaiting = "Oczekiwanie na pozycję pojazdu.";
        public const string CargoOutside = "Jesteś poza placem odbioru.";
        public const string CargoWrongRig = "Na tym placu potrzebujesz innego zestawu.";
        public const string CargoChanged = "Warunki przewozu się zmieniły. Otwórz mapę ponownie.";
        public const string CargoRouteFailed = "Nie udało się wyznaczyć trasy przewozu.";
        public const string CargoReady = "Dostępna oferta przewozu.";
        public const string CargoOfferSearch = "Sprawdzanie ofert…";
        public const string CargoInterrupted = "Przewóz przerwany";
        public const string CargoOffCorridor = "Zestaw opuścił korytarz przewozu";
        public const string CargoNoLegalRoute = "Brak dozwolonej trasy dla tego zestawu";
        public const string CargoAbandoned = "Kurs porzucony. Brak zapłaty i kary.";
        public const string RestoreCargoRoute = "Wróć do trasy kursu";
        public const string Remaining = "pozostało";
        /// <summary>A leg of the trip only over a road with a truck limit (OSM, e.g. axle load 10 t) - no legal detour in the corridor.</summary>
        public const string TripRelaxed = "odcinek z ograniczeniem dla ciężarówek";
        public const string TimedHgv = "Na trasie są ograniczenia godzinowe dla ciężarówek. Sprawdź oznakowanie.";

        // ADR 0307 (D91): limit of the road below the combination - warning only, the drive is never blocked
        public const string Restriction = "Ograniczenie";
        public const string RestrictionIn = "za";
        public const string RestrictionHere = "na tym odcinku";
        public const string LimitHeight = "wysokość do", LimitWeight = "masa do", LimitAxle = "nacisk osi do", LimitLength = "długość do";
        public const string Metres = "m", Tonnes = "t";

        /// <summary>"wysokość do 3,7 m, masa do 12 t": the limits of <paramref name="r"/> the combination exceeds.
        /// Allocates (full map panel, logs, tests) - the per-frame views draw signs (<see cref="NavDraw.RestrictionSigns"/>).</summary>
        public static string Describe(in Game.Core.Navigation.RouteRestriction r)
        {
            var b = new Game.UI.CabDisplays.TextBuffer(96);
            for (int i = 0; i < 4; i++)
            {
                var k = (Game.Core.Navigation.LimitKind)(1 << i);
                if ((r.Exceeded & k) == 0) continue;
                if (b.Length > 0) b.Append(", ");
                b.Append(k == Game.Core.Navigation.LimitKind.Height ? LimitHeight : k == Game.Core.Navigation.LimitKind.Weight ? LimitWeight
                    : k == Game.Core.Navigation.LimitKind.AxleLoad ? LimitAxle : LimitLength).Append(' ');
                NavDraw.AppendLimit(b, k, NavDraw.LimitValue(r, k), true);
            }
            return b.ToString();
        }

        /// <summary>Every character the map canvases draw (glyph requests).</summary>
        public const string Charset =
            " 0123456789,.:+-–−/°%()©ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzĄĆĘŁŃÓŚŹŻąćęłńóśźż·\u0022\u0027ü„”’";
    }
}
